using System;
using System.Collections.Generic;
using MelonLoader;

namespace sxtg2.Helpers
{
    public enum ModLogLevel
    {
        ErrorsOnly = 0,
        Normal = 1,
        Verbose = 2
    }

    public static class ModLog
    {
        private const string CategoryId = "sxtg2";
        private static MelonPreferences_Category _category;
        private static MelonPreferences_Entry<int> _logLevelEntry;

        // 형식이 정해진 항목으로 들고 있어야 매 프레임 읽을 때 BoxedValue 박싱·Convert가 생기지 않는다.
        private static MelonPreferences_Entry<bool> _autoPlayEntry;
        private static MelonPreferences_Entry<bool> _allPerfectEntry;
        private static MelonPreferences_Entry<bool> _blockSaveEntry;

        public static void RegisterPreferences()
        {
            if (_category != null)
                return;

            _category = MelonPreferences.CreateCategory(CategoryId, "sxtg2");
            _logLevelEntry = _category.CreateEntry(
                "LogLevel",
                (int)ModLogLevel.Normal,
                "로그 레벨",
                "0=오류만, 1=보통, 2=상세/대량 덤프",
                false);

            _autoPlayEntry = _category.CreateEntry(
                "EnableAutoPlay",
                false,
                "오토 플레이 활성화",
                "플레이 씬 진입 시 오토플레이 자동 작동",
                false);

            _allPerfectEntry = _category.CreateEntry(
                "EnableAllPerfect",
                false,
                "올 퍼펙트 판정 조작 (BLUESTAR)",
                "모든 판정을 BLUESTAR로 강제 변환",
                false);

            _blockSaveEntry = _category.CreateEntry(
                "BlockSaveBestRanking",
                true,
                "랭킹/베스트 스코어 저장 차단",
                "오토플레이 또는 판정 조작 시 스코어 저장을 차단",
                false);
        }

        public static bool EnableAutoPlay => SaveCustomKeyConfig.AutoPlay || (_autoPlayEntry != null && _autoPlayEntry.Value);
        public static bool EnableAllPerfect => SaveCustomKeyConfig.AllPerfect || (_allPerfectEntry != null && _allPerfectEntry.Value);
        public static bool BlockSaveBestRanking => SaveCustomKeyConfig.BlockSave || (_blockSaveEntry != null && _blockSaveEntry.Value);

        public static ModLogLevel Level
        {
            get
            {
                if (_logLevelEntry == null)
                    return ModLogLevel.Normal;
                int v = _logLevelEntry.Value;
                if (v < 0) return ModLogLevel.ErrorsOnly;
                if (v > 2) return ModLogLevel.Verbose;
                return (ModLogLevel)v;
            }
        }

        public static void Msg(string message)
        {
            if (Level == ModLogLevel.ErrorsOnly)
                return;
            MelonLogger.Msg(message);
        }

        public static void Warning(string message)
        {
            if (Level == ModLogLevel.ErrorsOnly)
                return;
            MelonLogger.Warning(message);
        }

        private static readonly object WarningLock = new object();
        private static readonly Dictionary<string, string> LastRepeatedWarnings = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>
        /// 매 프레임 불리는 경로의 경고. 같은 자리(key)에서 같은 문구가 이어지면 처음 한 번만 남긴다.
        /// 그대로 두면 초당 60줄 이상 쌓여 콘솔 출력이 게임을 느리게 하고 정작 원인 로그를 밀어낸다(v1.6.8).
        /// </summary>
        public static void WarningOnChange(string key, string message)
        {
            if (Level == ModLogLevel.ErrorsOnly)
                return;

            lock (WarningLock)
            {
                if (LastRepeatedWarnings.TryGetValue(key, out string last) && last == message)
                    return;
                LastRepeatedWarnings[key] = message;
            }
            Warning(message + " (같은 경고는 이후 생략)");
        }

        public static void WarningOnChange(string key, string message, Exception ex)
        {
            if (ex == null)
            {
                WarningOnChange(key, message);
                return;
            }
            WarningOnChange(key, $"{message}: {ex.GetType().Name}: {ex.Message}");
        }

        public static void Verbose(string message)
        {
            if (Level != ModLogLevel.Verbose)
                return;
            MelonLogger.Msg(message);
        }
    }
}
