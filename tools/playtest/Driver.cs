using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using HarmonyLib;
using MelonLoader;
using RhythmGame;
using RhythmGame.MusicSelect;
using RhythmGame.Play;
using UnityEngine;

[assembly: MelonInfo(typeof(Playtest.Driver), "playtest", "1.0", "화영왕")]
[assembly: MelonGame]

namespace Playtest
{
    /// <summary>
    /// 타이틀 → 곡 선택 → 시험 곡 → 결과 화면까지 스스로 넘어간다. 노트는 자동 재생이 아니라 게임의 키 입력 함수로 직접 치고,
    /// 일부러 앞 절반은 늦게(+20ms), 뒤 절반은 빠르게(-20ms) 쳐서 판정바까지 확인한다.
    /// 판정된 노트는 UserData\playtest-notes.txt 에 "시각(초) 판정" 줄로 남긴다. 저장 데이터와 서버에는 아무것도 쓰지 않는다.
    /// </summary>
    public class Driver : MelonMod
    {
        private const string Title = "000 playtest";
        private const float Lean = 0.02f;
        private static readonly List<string> Notes = new List<string>();
        private static readonly AccessTools.FieldRef<RG_PS_Judgement, List<int>> Cursor = AccessTools.FieldRefAccess<RG_PS_Judgement, List<int>>("noteJudgeCursor");
        private static readonly AccessTools.FieldRef<RG_PS_Judgement, SXGTData> Chart = AccessTools.FieldRefAccess<RG_PS_Judgement, SXGTData>("bms");
        private static readonly float[] ReleaseAt = new float[4];
        private static string _scene = "";
        private static float _enteredAt, _nextTick, _middle = -1f;
        private static int _step;

        public override void OnSceneWasLoaded(int buildIndex, string sceneName)
        {
            _scene = sceneName ?? "";
            _enteredAt = Time.realtimeSinceStartup;
            LoggerInstance.Msg("SCENE " + _scene);
        }

        public override void OnUpdate()
        {
            try
            {
                AudioListener.volume = 0f;
                Application.runInBackground = true;
                if (_step == 2 && _scene == "Play") Press();
                float now = Time.realtimeSinceStartup;
                if (now < _nextTick) return;
                _nextTick = now + 0.25f;
                float stayed = now - _enteredAt;
                if (_step == 0 && _scene.Contains("Title") && stayed > 5f)
                {
                    _step = 1;
                    RG_SceneManager.Instance.MoveScene("MusicSelect");
                }
                else if (_step == 1 && _scene == "MusicSelect" && stayed > 5f)
                {
                    var track = UnityEngine.Object.FindObjectOfType<ManagerMusicSelect>()?.trackDatas.FirstOrDefault(t => t.DisplayName == Title);
                    if (track == null)
                    {
                        _step = 9;
                        LoggerInstance.Error($"FAIL 시험 곡 '{Title}'이 곡 목록에 없음");
                        return;
                    }
                    _step = 2;
                    RG_SceneManager.Instance.MoveScene("Play", (scene, mode) =>
                    {
                        var play = RG_SceneManager.Instance.GetManagerFromScene(scene).GetGameObject().GetComponent<ManagerPlay>();
                        play.playSceneMode = PlaySceneMode.Defualt;
                        play.debugMode = false;
                        play.Set(track, ELevels.Nova, EPlayStyle.STANDARD);
                    });
                }
                else if (_step == 2 && _scene == "Result" && stayed > 3f)
                {
                    _step = 3;
                    File.WriteAllLines(Path.Combine(MelonLoader.Utils.MelonEnvironment.UserDataDirectory, "playtest-notes.txt"), Notes.ToArray());
                    LoggerInstance.Msg($"DONE {Notes.Count}");
                }
            }
            catch (Exception ex)
            {
                _nextTick = Time.realtimeSinceStartup + 2f;
                LoggerInstance.Error($"FAIL step{_step}: {ex}");
            }
        }

        private static void Press()
        {
            var play = ManagerPlay.Instance;
            var judge = play == null || !play.initialized ? null : play.judgeModule;
            var chart = judge == null ? null : Chart(judge);
            var cursor = judge == null ? null : Cursor(judge);
            if (chart == null || cursor == null || cursor.Count < 4) return;
            if (_middle < 0f)
                _middle = Enumerable.Range(0, 4).Select(l => chart.laneData[l]).Where(l => l.Count > 0).Max(l => l[l.Count - 1].timing) / 2f;
            float now = play.CurTime;
            for (int lane = 0; lane < 4; lane++)
            {
                if (ReleaseAt[lane] > 0f && now >= ReleaseAt[lane])
                {
                    ReleaseAt[lane] = 0f;
                    play.OnLaneKeyUp((LaneIndex)lane);
                }
                var notes = chart.laneData[lane];
                if (cursor[lane] >= notes.Count) continue;
                float at = notes[cursor[lane]].timing;
                if (now < at + (at < _middle ? Lean : -Lean)) continue;
                play.OnLaneKeyDown((LaneIndex)lane);
                ReleaseAt[lane] = now + 0.04f;
            }
        }

        [HarmonyPatch(typeof(RG_PS_Judgement), "JudgeDivergence")]
        private static class Record
        {
            private static void Prefix(EJudges __0, Note __1) => Notes.Add(string.Format(CultureInfo.InvariantCulture, "{0:R} {1}", __1.timing, (int)__0));
        }

        /// <summary>저장은 Steam 클라우드(정식판과 같은 자리)로, 기록은 게임 서버로 간다. 점검 중에는 둘 다 막는다.</summary>
        [HarmonyPatch(typeof(UserAccountModule), nameof(UserAccountModule.SaveRequest))]
        private static class NoSave
        {
            private static bool Prefix(SavableData __0, ref SavableData __result) { __result = __0; return false; }
        }

        [HarmonyPatch(typeof(LyrebirdServer), "PostToServer")]
        private static class NoServer
        {
            private static bool Prefix(ref IEnumerator __result) { __result = new object[0].GetEnumerator(); return false; }
        }

        /// <summary>연주 중에 창이 뒤로 가면 게임이 일시정지해 점검이 끝나지 않는다. 다른 창을 써도 끝까지 돌도록 이 신호를 무시한다.</summary>
        [HarmonyPatch(typeof(RhythmGame.ManagerPlay), "OnApplicationFocus")]
        private static class IgnoreFocusLoss
        {
            private static bool Prefix(bool __0)
            {
                if (!__0) MelonLogger.Msg("[playtest] 창이 뒤로 감: 게임의 일시정지를 막음");
                return __0;
            }
        }
    }
}
