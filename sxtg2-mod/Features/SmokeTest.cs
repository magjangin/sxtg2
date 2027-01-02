using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using HarmonyLib;
using MelonLoader;
using MelonLoader.Utils;
using RhythmGame;
using RhythmGame.MusicSelect;
using RhythmGame.Play;
using sxtg2.Models;
using UnityEngine;

namespace sxtg2.Features
{
    /// <summary>
    /// 무인 점검(config.txt의 SmokeTest=1, 기본 꺼짐). 타이틀 → 곡 선택 → 커스텀 곡 → 결과 화면까지 스스로 넘어가고
    /// 로그에 "[SmokeTest] PASS" 또는 "FAIL" 한 줄을 남긴다.
    /// tools/playtest/run.py가 만든 시험 곡이 있으면 자동 재생이 아니라 게임의 키 입력 함수로 직접 치고, 일부러 앞 절반은
    /// 늦게(+20ms), 뒤 절반은 빠르게(-20ms) 쳐서 판정바까지 확인한다. 없으면 첫 커스텀 곡을 오토 플레이로 돌린다(롱노트는 직접 치지 못함).
    /// 판정된 노트는 UserData\playtest-notes.txt에 "시각(초) 판정" 줄로 남긴다. 소리는 나지 않고, 저장 데이터와 서버에는 아무것도 쓰지 않는다.
    /// 훅은 켰을 때만 붙인다. [HarmonyPatch] 특성을 쓰면 SafePatcher가 꺼져 있을 때도 걸기 때문에 쓰지 않는다.
    /// </summary>
    public static class SmokeTest
    {
        private const string TestSongTitle = "000 playtest";
        private const float Lean = 0.02f, TickSeconds = 0.25f, SettleSeconds = 5f, ResultSeconds = 3f, ScreenTimeoutSeconds = 120f;
        private const int LaneCount = 4;

        private enum Step { Title, MusicSelect, Playing, Done }

        private static readonly List<string> Notes = new List<string>();
        private static readonly float[] ReleaseAt = new float[LaneCount];
        private static AccessTools.FieldRef<RG_PS_Judgement, List<int>> _cursor;
        private static AccessTools.FieldRef<RG_PS_Judgement, SXGTData> _chart;
        private static string _scene = "", _song = "";
        private static float _enteredAt, _nextTick, _middle = -1f;
        private static int _missed;
        private static Step _step;

        public static bool Enabled { get; private set; }

        /// <summary>시험 곡이 없어 오토 플레이로 점검하는지. 설정은 플레이 씬에 들어갈 때 다시 읽히므로 그때 이 값을 쓴다.</summary>
        public static bool UsesAutoPlay { get; private set; }

        public static void Begin(HarmonyLib.Harmony harmony)
        {
            try
            {
                // 저장·서버 전송을 막는 훅이 먼저다. 하나라도 못 걸면 게임을 진행하지 않는다.
                Patch(harmony, AccessTools.Method(typeof(UserAccountModule), nameof(UserAccountModule.SaveRequest)), nameof(SkipSave));
                Patch(harmony, AccessTools.Method(typeof(LyrebirdServer), "PostToServer"), nameof(SkipPost));
                Patch(harmony, AccessTools.Method(typeof(ManagerPlay), "OnApplicationFocus"), nameof(IgnoreFocusLoss));
                Patch(harmony, AccessTools.Method(typeof(RG_PS_Judgement), "JudgeDivergence"), nameof(RecordJudge));
                _cursor = AccessTools.FieldRefAccess<RG_PS_Judgement, List<int>>("noteJudgeCursor");
                _chart = AccessTools.FieldRefAccess<RG_PS_Judgement, SXGTData>("bms");
                Enabled = true;
                MelonLogger.Msg("[SmokeTest] 무인 점검을 시작합니다. 소리 없이 커스텀 곡 하나를 스스로 플레이합니다. 평소처럼 플레이하려면 config.txt에서 SmokeTest=0으로 되돌리세요.");
            }
            catch (Exception ex)
            {
                Finish(false, "준비 실패: " + ex);
            }
        }

        private static void Patch(HarmonyLib.Harmony harmony, System.Reflection.MethodInfo target, string prefix) =>
            harmony.Patch(target ?? throw new MissingMethodException(prefix + "을(를) 걸 게임 함수가 없음"), new HarmonyMethod(typeof(SmokeTest), prefix));

        public static void OnSceneLoaded(string sceneName)
        {
            _scene = sceneName ?? "";
            _enteredAt = Time.realtimeSinceStartup;
        }

        public static void Tick()
        {
            try
            {
                AudioListener.volume = 0f;
                Application.runInBackground = true;
                if (_step == Step.Playing && _scene == "Play" && !UsesAutoPlay)
                    PressDueNotes();

                float now = Time.realtimeSinceStartup;
                if (now < _nextTick || _step == Step.Done)
                    return;
                _nextTick = now + TickSeconds;
                Advance(now - _enteredAt);
            }
            catch (Exception ex)
            {
                Finish(false, $"{_step} 단계에서 예외: {ex}");
            }
        }

        private static void Advance(float stayed)
        {
            if (_step == Step.Title && _scene.Contains("Title") && stayed > SettleSeconds)
            {
                if (RG_SceneManager.Instance == null)
                {
                    Finish(false, "RG_SceneManager.Instance를 찾지 못함");
                    return;
                }
                _step = Step.MusicSelect;
                RG_SceneManager.Instance.MoveScene("MusicSelect");
            }
            else if (_step == Step.MusicSelect && _scene == "MusicSelect" && stayed > SettleSeconds)
            {
                var select = UnityEngine.Object.FindObjectOfType<ManagerMusicSelect>();
                if (select != null && select.trackDatas != null)
                    StartSong(select.trackDatas);
            }
            else if (_step == Step.Playing && _scene == "Result" && stayed > ResultSeconds)
            {
                File.WriteAllLines(Path.Combine(MelonEnvironment.UserDataDirectory, "playtest-notes.txt"), Notes.ToArray());
                Finish(Notes.Count > 0 && _missed == 0,
                    $"'{_song}'을(를) {(UsesAutoPlay ? "오토 플레이로" : "직접 쳐서")} 결과 화면까지 감, 판정된 노트 {Notes.Count}개, 놓친 노트 {_missed}개");
            }
            else if (stayed > ScreenTimeoutSeconds && _scene != "Play")
            {
                Finish(false, $"{_step} 단계에서 '{_scene}' 화면을 벗어나지 못함");
            }
        }

        private static void StartSong(IEnumerable<TrackData> tracks)
        {
            var custom = tracks.OfType<CustomTrackData>().ToList();
            var track = custom.Find(t => t.DisplayName == TestSongTitle);
            UsesAutoPlay = track == null;
            track = track ?? custom.FirstOrDefault();
            if (track == null)
            {
                Finish(false, "곡 목록에 커스텀 곡이 없음(hwa 폴더에 곡을 넣어 주세요)");
                return;
            }

            if (RG_SceneManager.Instance == null)
            {
                Finish(false, "RG_SceneManager.Instance를 찾지 못함");
                return;
            }

            _step = Step.Playing;
            _song = track.DisplayName;
            RG_SceneManager.Instance.MoveScene("Play", (scene, mode) =>
            {
                var managerObj = RG_SceneManager.Instance?.GetManagerFromScene(scene)?.GetGameObject();
                var play = managerObj != null ? managerObj.GetComponent<ManagerPlay>() : null;
                if (play == null)
                {
                    Finish(false, "Play 씬에서 ManagerPlay를 찾지 못함");
                    return;
                }
                play.playSceneMode = PlaySceneMode.Defualt;
                play.debugMode = false;
                play.Set(track, ELevels.Nova, EPlayStyle.STANDARD);
            });
        }

        private static void PressDueNotes()
        {
            var play = ManagerPlay.Instance;
            var judge = play == null || !play.initialized ? null : play.judgeModule;
            var chart = judge == null ? null : _chart(judge);
            var cursor = judge == null ? null : _cursor(judge);
            if (chart == null || chart.laneData == null || chart.laneData.Count < LaneCount || cursor == null || cursor.Count < LaneCount)
                return;

            if (_middle < 0f)
            {
                float maxTiming = 0f;
                for (int l = 0; l < LaneCount; l++)
                {
                    if (!chart.laneData.TryGetValue(l, out var laneNotes) || laneNotes == null || laneNotes.Count == 0)
                        continue;
                    float last = laneNotes[laneNotes.Count - 1].timing;
                    if (last > maxTiming)
                        maxTiming = last;
                }
                _middle = maxTiming / 2f;
            }
            float now = play.CurTime;
            for (int lane = 0; lane < LaneCount; lane++)
            {
                if (ReleaseAt[lane] > 0f && now >= ReleaseAt[lane])
                {
                    ReleaseAt[lane] = 0f;
                    play.OnLaneKeyUp((LaneIndex)lane);
                }

                if (!chart.laneData.TryGetValue(lane, out var notes) || notes == null || cursor[lane] >= notes.Count)
                    continue;
                float at = notes[cursor[lane]].timing;
                if (now < at + (at < _middle ? Lean : -Lean))
                    continue;
                play.OnLaneKeyDown((LaneIndex)lane);
                ReleaseAt[lane] = now + 0.04f;
            }
        }

        private static void Finish(bool ok, string detail)
        {
            _step = Step.Done;
            string line = $"[SmokeTest] {(ok ? "PASS" : "FAIL")} — {detail}";
            if (ok)
                MelonLogger.Msg(line);
            else
                MelonLogger.Error(line);
        }

        // 20ms쯤 빗나가게 치므로 BLUESTAR·WHITESTAR까지는 정상이다.
        private static void RecordJudge(EJudges __0, Note __1)
        {
            if (__1 == null)
                return;
            if (__0 > EJudges.WHITESTAR)
                _missed++;
            Notes.Add(string.Format(CultureInfo.InvariantCulture, "{0:R} {1}", __1.timing, (int)__0));
        }

        /// <summary>저장은 Steam 클라우드(정식판과 같은 자리)로 간다.</summary>
        private static bool SkipSave(SavableData __0, ref SavableData __result)
        {
            __result = __0;
            return false;
        }

        private static bool SkipPost(ref IEnumerator __result)
        {
            __result = new object[0].GetEnumerator();
            return false;
        }

        /// <summary>연주 중에 창이 뒤로 가면 게임이 일시정지해 점검이 끝나지 않는다. 다른 창을 써도 끝까지 돌도록 이 신호를 무시한다.</summary>
        private static bool IgnoreFocusLoss(bool __0) => __0;
    }
}
