using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MelonLoader;
using RhythmGame;
using RhythmGame.MusicSelect;
using RhythmGame.Result;
using UnityEngine;
using UnityEngine.SceneManagement;
using sxtg2.Helpers;
using sxtg2.Models;

namespace sxtg2.Features
{
    /// <summary>
    /// 커스텀 곡 마라톤. 커스텀 곡 하나를 시작하면, 결과창에서 Enter를 누를 때마다 곡 목록을 거치지 않고
    /// 아직 안 친 다음 커스텀 곡을 바로 시작한다. 모든 커스텀 곡을 딱 한 번씩 돌면 목록으로 돌아간다.
    ///
    /// 처음 고른 곡이 1번이고, 나머지 커스텀 곡은 마라톤을 시작할 때마다 무작위로 섞어 겹치지 않게 이어진다.
    /// 리트라이는 같은 곡을 다시 치는 것이라 순번이 넘어가지 않는다. 플레이 중 일시정지에서 목록으로
    /// 나가거나 결과창에서 Esc를 누르면 그 자리에서 마라톤이 끝난다.
    /// </summary>
    public static class CustomMarathon
    {
        private sealed class Run
        {
            public List<CustomTrackData> Tracks;
            public int Current;
            public ELevels Level;
            public EPlayStyle Style;
        }

        private static bool _reflectResolved;
        private static AccessTools.FieldRef<ManagerResult, bool> _backableRef;
        private static Action<ManagerResult> _backToMusicSelect;

        private static void EnsureReflection()
        {
            if (_reflectResolved)
                return;
            _reflectResolved = true;
            _backableRef = SafeReflect.FieldRef<ManagerResult, bool>("backable");
            _backToMusicSelect = SafeReflect.MethodDelegate<Action<ManagerResult>>(
                AccessTools.Method(typeof(ManagerResult), "BackToMusicSelect"));
        }

        private static bool IsBackable(ManagerResult result)
        {
            if (result == null)
                return false;
            EnsureReflection();
            return _backableRef != null && _backableRef(result);
        }

        private static readonly System.Random Shuffler = new System.Random();

        private static Run _run;
        private static ManagerResult _result;
        private static float _resultShownAt;
        // 같은 결과창에서 Enter를 연타하거나 자동 진행과 겹쳐도 한 곡만 넘어가게 한다.
        private static int _advancedFromResult;

        private static GUIStyle _titleStyle;
        private static GUIStyle _bodyStyle;

        internal static bool IsActive => _run != null && SaveCustomKeyConfig.EnableCustomMarathon;

        /// <summary>곡 목록에서 곡을 시작할 때 호출된다. 커스텀 곡이면 그 곡부터 새 마라톤을 준비한다.</summary>
        internal static void Prepare(ManagerMusicSelect musicSelect)
        {
            _run = null;
            _advancedFromResult = 0;
            if (musicSelect == null || musicSelect.trackDatas == null || !(musicSelect.currentSelectedTrack is CustomTrackData selected) || string.IsNullOrEmpty(selected.ID))
                return;

            var rest = new List<CustomTrackData>();
            var seenIds = new HashSet<string>(StringComparer.Ordinal);
            CustomTrackData firstTrack = null;
            foreach (var raw in musicSelect.trackDatas)
            {
                if (!(raw is CustomTrackData track) || string.IsNullOrEmpty(track.ID) || !seenIds.Add(track.ID))
                    continue;
                if (firstTrack == null && string.Equals(track.ID, selected.ID, StringComparison.Ordinal))
                    firstTrack = track;
                else
                    rest.Add(track);
            }

            if (firstTrack == null)
                return;

            // 고른 곡은 1번에 두고 나머지만 섞는다(Fisher–Yates). 한 곡이 두 번 나오는 일은 없다.
            for (int i = rest.Count - 1; i > 0; i--)
            {
                int j = Shuffler.Next(i + 1);
                var swap = rest[i];
                rest[i] = rest[j];
                rest[j] = swap;
            }
            rest.Insert(0, firstTrack);

            _run = new Run
            {
                Tracks = rest,
                Current = 0,
                Level = musicSelect.LevelCursor,
                Style = musicSelect.playStyle
            };

            if (SaveCustomKeyConfig.EnableCustomMarathon)
            {
                ModLog.Msg($"[CustomMarathon] 시작: 커스텀 곡 {_run.Tracks.Count}개를 한 번씩 순회 ({_run.Level}, {_run.Style}) - 1번 \"{selected.DisplayName}\"");
                ModLog.Msg($"[CustomMarathon] 순서(무작위): {string.Join(" → ", _run.Tracks.Select(track => track.DisplayName))}");
            }
        }

        internal static void Abort(string reason)
        {
            if (_run != null && SaveCustomKeyConfig.EnableCustomMarathon)
                ModLog.Msg($"[CustomMarathon] 종료 ({reason}) - {_run.Current + 1}/{_run.Tracks.Count}곡까지 진행");
            _run = null;
            _result = null;
            _advancedFromResult = 0;
        }

        internal static void OnResultStarted(ManagerResult result)
        {
            _result = result;
            _resultShownAt = Time.unscaledTime;
        }

        /// <summary>결과창 Enter. 다음 곡으로 넘어갔으면 true(= 원래의 목록 이동을 막음).</summary>
        internal static bool TryAdvance(ManagerResult result)
        {
            if (!IsActive || !IsBackable(result))
                return false;

            if (_advancedFromResult == result.GetInstanceID())
                return true;

            int next = _run.Current + 1;
            if (next >= _run.Tracks.Count)
            {
                ModLog.Msg($"[CustomMarathon] 완주! 커스텀 곡 {_run.Tracks.Count}개를 모두 한 번씩 쳤습니다.");
                _run = null;
                return false;
            }

            _advancedFromResult = result.GetInstanceID();
            _run.Current = next;
            StartTrack(_run.Tracks[next], _run.Level, _run.Style, result);
            return true;
        }

        /// <summary>
        /// ManagerMusicSelect.MoveToPlayLoadingScene / OnMoveToPlayScene과 같은 순서로 로딩 씬을 거쳐 플레이 씬을 연다.
        /// 원본이 하는 서버 재생 횟수 증가 요청은 커스텀 곡이라 보내지 않는다.
        /// </summary>
        private static void StartTrack(CustomTrackData track, ELevels level, EPlayStyle style, ManagerResult result)
        {
            _result = null;
            if (track == null || RG_SceneManager.Instance == null)
            {
                MelonLogger.Warning("[CustomMarathon] 대상 트랙 또는 RG_SceneManager.Instance가 없어 마라톤을 종료합니다.");
                Abort(track == null ? "트랙 없음" : "RG_SceneManager 없음");
                return;
            }

            ModLog.Msg($"[CustomMarathon] {_run.Current + 1}/{_run.Tracks.Count} \"{track.DisplayName}\" 시작");

            RG_SceneManager.Instance.MoveScene("PlayLoading", (scene, mode) =>
                ConfigurePlayLoadingScene(scene, track, level, style, result));
        }

        private static void ConfigurePlayLoadingScene(Scene scene, CustomTrackData track, ELevels level, EPlayStyle style, ManagerResult result)
        {
            try
            {
                var loadingObj = RG_SceneManager.Instance?.GetManagerFromScene(scene)?.GetGameObject();
                var loading = loadingObj != null ? loadingObj.GetComponent<PlayLoadingManager>() : null;
                if (loading == null)
                {
                    MelonLogger.Warning("[CustomMarathon] PlayLoadingManager를 찾지 못했습니다.");
                    return;
                }

                loading.specifiedLoadingClip = track.GetLoadingAnimation();
                loading.OnFinishAction = (playScene, playMode) => ConfigurePlayScene(playScene, track, level, style);
                loading.track = track;
                loading.playLevel = level;
                loading.playStyle = style;

                if (result != null)
                    UnityEngine.Object.Destroy(result);
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"[CustomMarathon] 로딩 씬 진입 실패: {ex}");
            }
        }

        private static void ConfigurePlayScene(Scene playScene, CustomTrackData track, ELevels level, EPlayStyle style)
        {
            try
            {
                var playObj = RG_SceneManager.Instance?.GetManagerFromScene(playScene)?.GetGameObject();
                var play = playObj != null ? playObj.GetComponent<ManagerPlay>() : null;
                if (play == null)
                {
                    MelonLogger.Warning("[CustomMarathon] ManagerPlay를 찾지 못했습니다.");
                    return;
                }

                play.playSceneMode = PlaySceneMode.Defualt;
                play.debugMode = false;
                play.Set(track, level, style);
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"[CustomMarathon] 플레이 씬 진입 실패: {ex}");
            }
        }

        internal static void ExitToMusicSelect(ManagerResult result)
        {
            if (!IsActive || !IsBackable(result))
                return;

            Abort("결과창에서 Esc");
            _backToMusicSelect?.Invoke(result);
        }

        public static void Update()
        {
            float delay = SaveCustomKeyConfig.CustomMarathonAutoNext;
            if (delay <= 0f || !IsActive || _result == null)
                return;

            // 마지막 곡의 결과창은 완주 화면이므로 저절로 목록으로 넘기지 않는다.
            if (_run.Current + 1 >= _run.Tracks.Count)
                return;

            if (Time.unscaledTime - _resultShownAt < delay)
                return;

            // 매 프레임 불리는 OnUpdate 경로라, 확인하거나 넘어가다 실패하면 같은 예외가 프레임마다 반복된다. 한 번 남기고 마라톤을 접는다.
            try
            {
                if (!IsBackable(_result))
                    return;
                if (_backToMusicSelect == null)
                {
                    MelonLogger.Warning("[CustomMarathon] ManagerResult.BackToMusicSelect를 찾지 못해 자동 진행을 중단합니다.");
                    Abort("BackToMusicSelect 없음");
                    return;
                }
                _backToMusicSelect(_result);
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"[CustomMarathon] 자동 진행 실패 - 마라톤을 끝냅니다: {ex}");
                Abort("자동 진행 오류");
            }
        }

        public static void Draw()
        {
            if (!IsActive)
                return;

            try
            {
                EnsureStyles();

                if (_result == null)
                {
                    DrawLoadingBanner();
                    return;
                }

                int done = _run.Current + 1;
                int total = _run.Tracks.Count;
                bool isLast = done >= total;
                BuildResultOverlayText(done, total, isLast, out string title, out string body);

                const float width = 680f;
                float height = isLast ? 70f : 94f;
                var box = new Rect((Screen.width - width) / 2f, 18f, width, height);
                Color accent = isLast ? new Color(1f, 0.82f, 0.3f, 1f) : new Color(0.45f, 0.8f, 1f, 1f);
                DrawBannerBox(box, accent);

                GUI.Label(new Rect(box.x, box.y + 8f, box.width, 30f), title, _titleStyle);
                GUI.Label(new Rect(box.x, box.y + 38f, box.width, height - 42f), body, _bodyStyle);
            }
            catch (Exception ex)
            {
                ModLog.WarningOnChange("marathon-draw", "[CustomMarathon] OnGUI 드로우 에러", ex);
            }
        }

        private static void BuildResultOverlayText(int done, int total, bool isLast, out string title, out string body)
        {
            title = isLast
                ? $"커스텀 마라톤 완주!  {done} / {total}"
                : $"커스텀 마라톤  {done} / {total}";

            if (isLast)
            {
                body = "Enter: 곡 목록으로";
                return;
            }

            var nextTrack = _run.Tracks[done];
            body = $"다음 곡: {(nextTrack != null ? nextTrack.DisplayName : "(없음)")}{UpcomingAfter(done)}\nEnter: 다음 곡    Esc: 그만하기";
            float delay = SaveCustomKeyConfig.CustomMarathonAutoNext;
            if (delay > 0f)
            {
                float left = Mathf.Max(0f, delay - (Time.unscaledTime - _resultShownAt));
                body += $"    ({left:0}초 뒤 자동 진행)";
            }
        }

        private static void DrawBannerBox(Rect box, Color accentColor)
        {
            GuiTextures.Fill(box, new Color(0.04f, 0.04f, 0.08f, 0.82f));
            GuiTextures.Fill(new Rect(box.x, box.y, box.width, 3f), accentColor);
        }

        // "다음 곡" 뒤에 이어질 곡을 두 개까지 붙여 순서가 보이게 한다. 예: " → press start → rise …"
        private static string UpcomingAfter(int index)
        {
            int first = index + 1;
            if (first >= _run.Tracks.Count)
                return "  (마지막 곡)";

            int second = index + 2;
            if (second >= _run.Tracks.Count)
                return " → " + _run.Tracks[first].DisplayName;

            string tail = " → " + _run.Tracks[first].DisplayName + " → " + _run.Tracks[second].DisplayName;
            return index + 3 < _run.Tracks.Count ? tail + " …" : tail;
        }

        // 결과창에서 넘어온 직후 로딩 화면 위쪽에 지금 시작하는 곡을 띄운다.
        private static void DrawLoadingBanner()
        {
            if (!string.Equals(SceneManager.GetActiveScene().name, "PlayLoading", StringComparison.Ordinal))
                return;

            if (_run.Current < 0 || _run.Current >= _run.Tracks.Count)
                return;

            var track = _run.Tracks[_run.Current];
            if (track == null)
                return;
            string text = $"커스텀 마라톤  {_run.Current + 1} / {_run.Tracks.Count}  ·  {track.DisplayName}";

            const float width = 520f;
            var box = new Rect((Screen.width - width) / 2f, 18f, width, 40f);
            DrawBannerBox(box, new Color(0.45f, 0.8f, 1f, 1f));
            GUI.Label(new Rect(box.x, box.y + 4f, box.width, 36f), text, _titleStyle);
        }

        private static void EnsureStyles()
        {
            if (_titleStyle == null)
            {
                _titleStyle = new GUIStyle(GUI.skin.label)
                {
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 20
                };
                _titleStyle.normal.textColor = Color.white;
            }

            if (_bodyStyle == null)
            {
                _bodyStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.UpperCenter,
                    fontSize = 15
                };
                _bodyStyle.normal.textColor = new Color(1f, 1f, 1f, 0.85f);
            }
        }
    }

    [HarmonyPatch(typeof(ManagerMusicSelect))]
    public static class CustomMarathonMusicSelectHook
    {
        // 곡 목록으로 돌아왔다는 건 마라톤이 끝났거나(완주/중단) 아직 시작 전이라는 뜻이다.
        [HarmonyPatch("Awake")]
        [HarmonyPostfix]
        private static void AwakePostfix(ManagerMusicSelect __instance)
        {
            if (__instance == null || (ManagerMusicSelect.Instance != null && ManagerMusicSelect.Instance != __instance))
                return;
            CustomMarathon.Abort("곡 목록으로 돌아옴");
        }

        [HarmonyPatch("MoveToPlayLoadingScene")]
        [HarmonyPrefix]
        private static void MoveToPlayLoadingScenePrefix(ManagerMusicSelect __instance)
        {
            try
            {
                CustomMarathon.Prepare(__instance);
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"[CustomMarathon] 준비 실패: {ex.Message}");
            }
        }
    }

    [HarmonyPatch(typeof(ManagerResult))]
    public static class CustomMarathonResultHook
    {
        [HarmonyPatch("Start")]
        [HarmonyPostfix]
        private static void StartPostfix(ManagerResult __instance)
        {
            if (__instance == null)
                return;
            CustomMarathon.OnResultStarted(__instance);
        }

        [HarmonyPatch("BackToMusicSelect")]
        [HarmonyPrefix]
        private static bool BackToMusicSelectPrefix(ManagerResult __instance)
        {
            try
            {
                return !CustomMarathon.TryAdvance(__instance);
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"[CustomMarathon] 다음 곡으로 넘어가지 못해 곡 목록으로 돌아갑니다: {ex}");
                CustomMarathon.Abort("오류");
                return true;
            }
        }

        // 원본 결과창은 Enter(A)만 쓰므로 비어 있는 Esc(B)에 "마라톤 그만하기"를 붙인다.
        [HarmonyPatch("GetKeyMap")]
        [HarmonyPostfix]
        private static void GetKeyMapPostfix(ManagerResult __instance, Dictionary<SixtarInput, Dictionary<KeyState, Action>> __result)
        {
            if (__result == null || !CustomMarathon.IsActive || __result.ContainsKey(SixtarInput.B))
                return;

            __result[SixtarInput.B] = new Dictionary<KeyState, Action>
            {
                { KeyState.DOWN, () => CustomMarathon.ExitToMusicSelect(__instance) }
            };
        }
    }
}
