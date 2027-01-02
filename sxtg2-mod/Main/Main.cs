using System;
using System.IO;
using HarmonyLib;
using MelonLoader;
using RhythmGame;
using UnityEngine;
using sxtg2.Features;
using sxtg2.Helpers;
using sxtg2.Hooks;
using sxtg2.Hooks.Audio;

[assembly: MelonInfo(typeof(sxtg2.Main), "sxtg2", "1.11.2", "화영왕")]
[assembly: MelonGame("Lyrebird Studio", "Sixtar Gate STARTRAIL")]
[assembly: MelonColor(128, 0, 255, 255)]
// 패치는 SafePatcher가 클래스마다 따로 건다(한 클래스 실패가 나머지를 막지 않도록). 이 줄을 지우면 모든 훅이 두 번 걸린다.
[assembly: HarmonyDontPatchAll]

namespace sxtg2
{
    public class Main : MelonMod
    {
        public override void OnInitializeMelon()
        {
            LogRuntimeVersion();
            InitializeCoreServices();
            ApplyPatches();

            if (SaveCustomKeyConfig.SmokeTest)
                SmokeTest.Begin(HarmonyInstance);

            RegisterSceneTracking();
            MelonLogger.Msg("[Main] sxtg2 모드 초기화 완료");
        }

        private static void InitializeCoreServices()
        {
            try
            {
                ModLog.RegisterPreferences();
                SaveCustomKeyConfig.Initialize();
                string hwaFolder = GamePaths.GetSubFolder("hwa");
                if (!string.IsNullOrEmpty(hwaFolder))
                    Directory.CreateDirectory(hwaFolder);

                NoteSpriteHook.Initialize();
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"[Main] 초기화 실패: {ex}");
            }
        }

        // 설정을 먼저 읽은 뒤 패치한다(JudgeScoreMaxHook.Prepare가 설정 값을 로그에 남김).
        // 위 초기화가 실패해도 패치는 건다. 예전에는 MelonLoader가 초기화와 상관없이 자동으로 걸었다.
        private void ApplyPatches()
        {
            try
            {
                SafePatcher.PatchAll(HarmonyInstance);
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"[Main] 패치 적용 실패: {ex}");
            }
        }

        private static void RegisterSceneTracking()
        {
            try
            {
                UnityEngine.SceneManagement.SceneManager.activeSceneChanged += OnActiveSceneChanged;
                // 방금 Initialize()로 읽었으므로 여기서는 다시 읽지 않는다.
                UpdatePlaySceneState(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name, allowConfigReload: false);
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"[Main] 씬 감지 이벤트 등록 실패: {ex.Message}");
            }
        }

        // 이 모드가 맞춰진 레거시 Mono 빌드의 Unity 버전. 2026-11-06 이후 정식판은 IL2CPP라 이 DLL이 맞지 않는다.
        private const string ExpectedUnityVersion = "2020.3.9f1";

        /// <summary>
        /// 게임·Unity 버전을 시작 로그에 남기고, 기대한 레거시 빌드가 아니면 경고한다(막지는 않는다).
        /// 훅 실패 원인을 로그 한 장으로 가려내기 위한 버전 가드.
        /// </summary>
        private static void LogRuntimeVersion()
        {
            try
            {
                string unityVersion = Application.unityVersion;
                var modVersion = typeof(Main).Assembly.GetName().Version;
                MelonLogger.Msg($"[Main] sxtg2 v{modVersion}, 게임 버전 {Application.version}, Unity {unityVersion}");
                if (!string.Equals(unityVersion, ExpectedUnityVersion, StringComparison.Ordinal))
                {
                    MelonLogger.Warning(
                        $"[Main] 이 모드는 Unity {ExpectedUnityVersion} 레거시 Mono 빌드용입니다(현재 {unityVersion}). " +
                        "일부 훅이 실패할 수 있습니다. IL2CPP 정식판은 후속 저장소 magjangin/sxtg2-update를 쓰세요.");
                }
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"[Main] 버전 확인 실패: {ex.Message}");
            }
        }

        private static void OnActiveSceneChanged(UnityEngine.SceneManagement.Scene prev, UnityEngine.SceneManagement.Scene next)
        {
            UpdatePlaySceneState(next.name);
        }

        private static AccessTools.FieldRef<ManagerPlay, bool> _isOnPauseRef;
        private static bool _isOnPauseResolved;

        private static bool IsPlayPaused()
        {
            try
            {
                var manager = ManagerPlay.Instance;
                if (manager == null)
                    return false;

                if (!_isOnPauseResolved)
                {
                    _isOnPauseResolved = true;
                    _isOnPauseRef = SafeReflect.FieldRef<ManagerPlay, bool>("isOnPause");
                }

                return _isOnPauseRef != null && _isOnPauseRef(manager);
            }
            catch (Exception ex)
            {
                ModLog.WarningOnChange("main-ispaused", "[Main] 일시정지 상태 조회 실패", ex);
                return false;
            }
        }

        private static void UpdatePlaySceneState(string sceneName, bool allowConfigReload = true)
        {
            if (string.IsNullOrEmpty(sceneName)) return;

            try
            {
                AutoPlayHook.IsPlayScene = ConfigValueParser.IsPlaySceneName(sceneName);

                // 플레이 씬으로 넘어가는 이 순간이 "다음 플레이"의 시작점이다. 여기서 설정 파일을 다시 읽으면
                // 게임을 재시작하지 않아도 수정이 반영되면서, 한 판이 도는 동안에는 값이 절대 바뀌지 않는다.
                // 전환마다 무조건 읽는 이유: 리트라이는 ManagerPlay.RestartGame()이 Play 씬을 다시 로드하는데
                // 씬 이름이 그대로라, 이전 상태와 비교하는(rising edge) 방식으로는 리트라이를 놓친다.
                // activeSceneChanged는 플레이 도중에는 발생하지 않으므로 이걸로 충분하다.
                if (allowConfigReload && AutoPlayHook.IsPlayScene)
                {
                    SaveCustomKeyConfig.Reload($"플레이 씬 진입: {sceneName}");
                }

                if (!AutoPlayHook.IsPlayScene)
                {
                    AutoPlayHook.CurrentTimeSeconds = -1f;
                    BGAPlayerHook.ResetReplacementFlag();
                    BGMPlayerHook.ResetReplacementFlag();
                }
                JudgmentBar.Reset();
                if (AutoPlayHook.IsPlayScene)
                {
                    JudgmentBar.RefreshJudgeRange();
                }
                KeyViewer.Reset();
                NoteSwayHook.Reset();
                NoteSpeedChaosHook.Reset();
                LaneCoverHook.Reset();
            }
            catch (Exception ex)
            {
                // activeSceneChanged 콜백 예외가 다른 구독자를 끊지 않도록 여기서 삼킨다.
                MelonLogger.Warning($"[Main] 씬 상태 갱신 실패 ({sceneName}): {ex.Message}");
            }
        }

        public override void OnSceneWasLoaded(int buildIndex, string sceneName)
        {
            if (SmokeTest.Enabled)
                SmokeTest.OnSceneLoaded(sceneName);
        }

        public override void OnUpdate()
        {
            if (SmokeTest.Enabled)
                SmokeTest.Tick();

            BGABGMSyncHook.CheckAndSync();
            CustomMarathon.Update();

            if (AutoPlayHook.IsPlayScene && !IsPlayPaused())
            {
                KeyViewer.Poll();
            }
        }

        public override void OnGUI()
        {
            if (Event.current == null || Event.current.type != EventType.Repaint)
                return;

            CustomMarathon.Draw();

            if (AutoPlayHook.IsPlayScene && !IsPlayPaused())
            {
                JudgmentBar.DrawJudgmentBar();
                KeyViewer.Draw();
                LaneCoverHook.DrawDebug();
            }
        }

        public override void OnApplicationQuit()
        {
            MelonLogger.Msg("[Main] sxtg2 모드 종료됨");
        }
    }
}
