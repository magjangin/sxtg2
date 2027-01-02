using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using MelonLoader;
using RhythmGame;
using RhythmGame.Play;
using sxtg2.Helpers;
using sxtg2.Models;

namespace sxtg2.Hooks
{
    [HarmonyPatch]
    public static class AutoPlayHook
    {
        public static float CurrentTimeSeconds = -1f;
        public static bool IsPlayScene = false;

        private static bool _cachesResolved;
        private static Action<RG_PS_Judgement, float, int> _autoPlayJudge;
        private static AccessTools.FieldRef<RG_PS_Judgement, List<int>> _noteJudgeCursorRef;
        private static AccessTools.FieldRef<RG_PS_Judgement, int> _numLanesRef;
        private static int _cachedInstanceId;
        private static int _cachedLaneCount;

        [HarmonyPatch(typeof(ManagerPlay), "CheckGameFinished", new[] { typeof(float) })]
        [HarmonyPrefix]
        private static void CheckGameFinished_Prefix(float __0)
        {
            CurrentTimeSeconds = __0;
        }

        [HarmonyPatch(typeof(RG_PS_Judgement), "Update")]
        [HarmonyPostfix]
        private static void RG_PS_Judgement_Update_Postfix(RG_PS_Judgement __instance)
        {
            if (!ModLog.EnableAutoPlay || !IsPlayScene)
                return;

            // RG_PS_Judgement.Update 앞부분의 조기 반환 조건(일시정지·초기화 전)과 일치시켜
            // 일시정지 중이나 시작 전 오토 판정이 불리지 않게 한다.
            var manager = ManagerPlay.Instance;
            if (__instance == null || !__instance.judgeInputEnabled || manager == null || !manager.initialized)
                return;

            float curTime = CurrentTimeSeconds;
            if (curTime < 0f)
                return;

            try
            {
                EnsureCaches();
                if (_autoPlayJudge == null)
                    return;

                int laneCount = GetLaneCount(__instance);
                for (int lane = 0; lane < laneCount; lane++)
                {
                    _autoPlayJudge(__instance, curTime, lane);
                }
            }
            catch (Exception ex)
            {
                ModLog.WarningOnChange("autoplay-update", "[AutoPlay] 업데이트 후처리 오류", ex);
            }
        }

        private static void EnsureCaches()
        {
            if (_cachesResolved)
                return;
            _cachesResolved = true;

            var m = AccessTools.Method(typeof(RG_PS_Judgement), "AutoPlayJudge", new[] { typeof(float), typeof(int) });
            _autoPlayJudge = SafeReflect.MethodDelegate<Action<RG_PS_Judgement, float, int>>(m);
            _noteJudgeCursorRef = SafeReflect.FieldRef<RG_PS_Judgement, List<int>>("noteJudgeCursor");
            _numLanesRef = SafeReflect.FieldRef<RG_PS_Judgement, int>("numLanes");
        }

        private static int GetLaneCount(RG_PS_Judgement instance)
        {
            if (instance == null)
                return 10;

            int instanceId = instance.GetInstanceID();
            if (instanceId == _cachedInstanceId && _cachedLaneCount > 0)
                return _cachedLaneCount;

            try
            {
                if (_noteJudgeCursorRef != null)
                {
                    var list = _noteJudgeCursorRef(instance);
                    if (list != null && list.Count > 0)
                    {
                        _cachedInstanceId = instanceId;
                        _cachedLaneCount = list.Count;
                        return _cachedLaneCount;
                    }
                }

                if (_numLanesRef != null)
                {
                    int n = _numLanesRef(instance);
                    if (n > 0 && n <= 10)
                    {
                        _cachedInstanceId = instanceId;
                        _cachedLaneCount = n;
                        return _cachedLaneCount;
                    }
                }
            }
            catch (Exception ex)
            {
                ModLog.WarningOnChange("autoplay-lanecount", "[AutoPlay] 레인 수 조회 실패", ex);
            }

            return 10;
        }
    }

    [HarmonyPatch]
    public static class AllPerfectJudgeHook
    {
        private static Type _eJudgesType;
        private static object _bluestarValue;

        private static void InitializeEJudges()
        {
            if (_eJudgesType != null) return;
            try
            {
                _eJudgesType = AccessTools.TypeByName("EJudges");
                if (_eJudgesType != null && _eJudgesType.IsEnum)
                {
                    // 순서(0번)가 아니라 이름으로 찾는다. 게임이 판정 등급을 앞에 추가해도 엉뚱한 등급으로 바뀌지 않게.
                    if (Enum.IsDefined(_eJudgesType, "BLUESTAR"))
                    {
                        _bluestarValue = Enum.Parse(_eJudgesType, "BLUESTAR");
                    }
                    else
                    {
                        var values = Enum.GetValues(_eJudgesType);
                        if (values.Length > 0)
                            _bluestarValue = values.GetValue(0);
                    }
                }
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"[AllPerfectJudge] EJudges 해석 실패: {ex.Message}");
            }
        }

        private static IEnumerable<MethodBase> TargetMethods()
        {
            InitializeEJudges();
            if (_eJudgesType == null)
                yield break;

            // FastSlowMeter는 제외한다. AllPerfect=1에서도 원래 판정 등급을 받아야
            // 게임 기본 Fast/Slow(ms) 위젯(judge > BLUESTAR 조건)과 모드 JudgmentBar가 실제 오차를 표시한다.
            string[] targetTypes = {
                "RhythmGame.Play.RG_PS_Judgement",
                "JudgeCounter",
                "JudgeTextViewer",
                "RedStarCounter"
            };

            string[] targetMethods = {
                "JudgeAction",
                "JudgeDivergence",
                "TryJudgeShortNote",
                "AddJudge",
                "OnGetJudge"
            };

            // 상속받은 PlayWidget.OnGetJudge가 하위 타입마다 다시 잡히므로 같은 메서드는 한 번만 돌려준다.
            var seen = new HashSet<MethodBase>();
            foreach (var typeName in targetTypes)
            {
                var type = AccessTools.TypeByName(typeName);
                if (type == null) continue;

                foreach (var m in CollectMatchingMethods(type, targetMethods, seen))
                    yield return m;
            }
        }

        private static IEnumerable<MethodBase> CollectMatchingMethods(
            Type type,
            string[] targetMethods,
            HashSet<MethodBase> seen)
        {
            var methods = type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            foreach (var methodName in targetMethods)
            {
                foreach (var m in methods)
                {
                    if (m == null || m.Name != methodName) continue;
                    var paramsInfo = m.GetParameters();
                    if (paramsInfo.Length >= 1 && paramsInfo[0].ParameterType == _eJudgesType && seen.Add(m))
                        yield return m;
                }
            }
        }

        [HarmonyPrefix]
        private static bool Prefix(ref object __0)
        {
            if (!ModLog.EnableAllPerfect) return true;

            InitializeEJudges();
            if (_eJudgesType != null && _bluestarValue != null && __0 != null && __0.GetType() == _eJudgesType)
            {
                __0 = _bluestarValue;
            }

            return true;
        }
    }

    [HarmonyPatch]
    public static class ResultSaveBlockHook
    {
        private static AccessTools.FieldRef<RhythmGame.Result.ManagerResult, TrackData> _trackDataRef;
        private static bool _trackDataResolved;

        private static IEnumerable<MethodBase> TargetMethods()
        {
            var type = AccessTools.TypeByName("RhythmGame.Result.ManagerResult");
            if (type == null) yield break;

            var m1 = AccessTools.Method(type, "PostRequestPlayResult");
            if (m1 != null) yield return m1;

            var m2 = AccessTools.Method(type, "ComparePlayResultHighScore");
            if (m2 != null) yield return m2;
        }

        private static bool IsResultCustomTrack(object instance)
        {
            if (!(instance is RhythmGame.Result.ManagerResult result))
                return false;

            try
            {
                if (!_trackDataResolved)
                {
                    _trackDataResolved = true;
                    _trackDataRef = SafeReflect.FieldRef<RhythmGame.Result.ManagerResult, TrackData>("trackData");
                }

                return _trackDataRef != null && _trackDataRef(result) is CustomTrackData;
            }
            catch (Exception ex)
            {
                ModLog.WarningOnChange("result-save-block-track", "[ResultSaveBlock] trackData 확인 실패", ex);
                return false;
            }
        }

        [HarmonyPrefix]
        private static bool Prefix(object __instance, MethodBase __originalMethod)
        {
            bool customTrack = CustomPlayState.IsCustomTrackPlay || IsResultCustomTrack(__instance);
            bool shouldBlock = customTrack || ModLog.BlockSaveBestRanking || ModLog.EnableAutoPlay || ModLog.EnableAllPerfect;

            if (shouldBlock)
            {
                string reason = customTrack ? "커스텀 곡" : "설정";
                ModLog.Msg($"[차단] 하이스코어 및 랭킹 저장 차단({reason}): {__originalMethod?.DeclaringType?.Name}.{__originalMethod?.Name}");
                return false;
            }

            return true;
        }
    }

    /// <summary>
    /// RG_PS_Judgement의 점수 계산에 리터럴로 박혀 있는 만점 상수(1000000f)를
    /// SaveCustomKey/config.txt의 MaxScore 값으로 바꾼다.
    /// 필드(SXGTData.maxScore)가 아니라 메서드 IL에 직접 박힌 값이라 Transpiler로만 교체 가능.
    /// </summary>
    [HarmonyPatch]
    public static class JudgeScoreMaxHook
    {
        /// <summary>Transpiler가 원본 IL에서 찾아 교체할 상수.</summary>
        private const float OriginalMaxScore = 1000000f;

        /// <summary>교체된 IL이 매 프레임 호출한다. 상수를 직접 굽지 않아 설정 로드 순서에 영향받지 않는다.</summary>
        public static float GetMaxScore()
        {
            return SaveCustomKeyConfig.MaxScore;
        }

        /// <summary>
        /// 항상 패치한다. 예전에는 시작 시점에 MaxScore가 기본값이면 패치를 건너뛰었는데,
        /// 그러면 설정을 재로드해 MaxScore를 바꿔도 훅 자체가 없어서 영영 반영되지 않는다.
        /// GetMaxScore()가 실시간으로 읽으므로 기본값일 때 동작은 원본과 완전히 동일하다.
        /// </summary>
        private static bool Prepare()
        {
            SaveCustomKeyConfig.EnsureInitialized();

            MelonLogger.Msg(
                $"[JudgeScoreMax] 점수 상한 훅 적용 (현재 {SaveCustomKeyConfig.MaxScore:0.###}" +
                $"{(SaveCustomKeyConfig.IsMaxScoreCustom ? " - 커스텀" : " - 기본값, 원본과 동일 동작")}, " +
                $"원본 상수 {OriginalMaxScore:0.###}).");
            return true;
        }

        private static IEnumerable<MethodBase> TargetMethods()
        {
            var type = AccessTools.TypeByName("RhythmGame.Play.RG_PS_Judgement");
            if (type == null)
            {
                MelonLogger.Warning("[JudgeScoreMax] RG_PS_Judgement 타입을 찾지 못해 점수 상한을 적용하지 못했습니다.");
                yield break;
            }

            var update = AccessTools.Method(type, "Update");
            if (update != null) yield return update;

            var calculate = AccessTools.Method(type, "CalculateJudgeScore", new[] { typeof(float) });
            if (calculate != null) yield return calculate;
        }

        [HarmonyTranspiler]
        private static IEnumerable<CodeInstruction> Transpiler(
            IEnumerable<CodeInstruction> instructions,
            MethodBase __originalMethod)
        {
            var codes = new List<CodeInstruction>(instructions);
            var getter = AccessTools.Method(typeof(JudgeScoreMaxHook), nameof(GetMaxScore));
            int replaced = 0;

            for (int i = 0; i < codes.Count; i++)
            {
                var code = codes[i];
                if (code.opcode != OpCodes.Ldc_R4 || !(code.operand is float value))
                    continue;

                if (Math.Abs(value - OriginalMaxScore) > 0.001f)
                    continue;

                // opcode/operand만 갈아끼워 라벨과 예외 블록을 그대로 보존한다.
                code.opcode = OpCodes.Call;
                code.operand = getter;
                replaced++;
            }

            if (replaced == 0)
            {
                MelonLogger.Warning($"[JudgeScoreMax] {__originalMethod?.Name}에서 만점 상수({OriginalMaxScore:0.###})를 찾지 못했습니다. 게임 업데이트로 코드가 바뀌었을 수 있습니다.");
            }
            else
            {
                ModLog.Msg($"[JudgeScoreMax] {__originalMethod?.Name}: 만점 상수 {replaced}곳 교체 완료");
            }

            return codes;
        }
    }
}
