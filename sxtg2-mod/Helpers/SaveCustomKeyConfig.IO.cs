using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using HarmonyLib;
using MelonLoader;
using UnityEngine;

namespace sxtg2.Helpers
{
    public static partial class SaveCustomKeyConfig
    {
        public static void EnsureInitialized()
        {
            if (!_initialized)
                Initialize();
        }

        public static void Initialize()
        {
            _initialized = true;
            LoadFromDisk(isReload: false, reason: null);
            ResetLaneCoverOnStart();
        }

        private static string ConfigFilePath =>
            Path.Combine(Path.GetDirectoryName(Application.dataPath), "SaveCustomKey", "config.txt");

        private static readonly char[] KeyValueSeparators = { '=' };
        private static readonly string[] LaneCoverKeys = { "Sudden", "SuddenPlus", "Hidden", "HiddenPlus", "FadeIn", "FadeOut" };

        private static readonly string[] CustomNotesKeys = { "CustomNotes", "EnableCustomNotes" };

        /// <summary>
        /// 서든/히든과 페이드 인/아웃은 그 판에만 거는 챌린지라 게임을 켤 때마다 꺼진 상태로 시작한다(페이드 위치·길이는 유지).
        /// 설정 파일은 플레이 씬에 들어갈 때마다 다시 읽히므로 메모리 값만 끄면 첫 곡에서 되살아난다.
        /// 그래서 파일의 해당 줄도 0으로 고쳐 쓴다(다른 줄과 주석, 인코딩, 줄바꿈은 그대로).
        /// 게임을 켠 뒤 파일에서 다시 켜면 그 세션 동안은 적용된다.
        /// </summary>
        private static void ResetLaneCoverOnStart()
        {
            if (SuddenPercent <= 0f && HiddenPercent <= 0f && !EnableFadeIn && !EnableFadeOut)
                return;

            string before = $"Sudden {SuddenPercent:0.#}%, Hidden {HiddenPercent:0.#}%, FadeIn {(EnableFadeIn ? 1 : 0)}, FadeOut {(EnableFadeOut ? 1 : 0)}";
            SuddenPercent = 0f;
            HiddenPercent = 0f;
            EnableFadeIn = false;
            EnableFadeOut = false;
            RefreshLaneCoverCache();

            try
            {
                RewriteConfigValues(LaneCoverKeys, "0");
                MelonLogger.Msg($"[SaveCustomKey] 서든/히든·페이드 인/아웃은 게임을 켤 때마다 꺼진 상태로 시작합니다 ({before} → 전부 0, config.txt도 0으로 고침)");
            }
            catch (Exception ex)
            {
                // 파일을 못 고쳐도 이번 세션 메모리 값은 0이다. 다만 첫 곡에서 파일 값이 다시 읽힐 수 있다.
                MelonLogger.Warning($"[SaveCustomKey] 서든/히든·페이드 초기화 중 config.txt를 고치지 못했습니다: {ex.Message}");
            }
        }

        /// <summary>
        /// 게임 인벤토리에서 커스텀 노트 스킨을 고르거나 다른 스킨으로 옮겼을 때 호출된다.
        /// 설정은 플레이 씬에 들어갈 때마다 파일에서 다시 읽히므로 config.txt의 CustomNotes 줄도 같이 고친다.
        /// </summary>
        public static void SetCustomNotesFromInventory(bool enabled)
        {
            if (EnableCustomNotes == enabled)
                return;

            EnableCustomNotes = enabled;
            try
            {
                string value = enabled ? "1" : "0";
                if (!RewriteConfigValues(CustomNotesKeys, value))
                {
                    string filePath = ConfigFilePath;
                    Directory.CreateDirectory(Path.GetDirectoryName(filePath));
                    if (File.Exists(filePath))
                    {
                        string text = ReadConfigTextWithEncoding(File.ReadAllBytes(filePath), out Encoding encoding);
                        string updated = text + Environment.NewLine + "CustomNotes=" + value + Environment.NewLine;
                        AtomicFile.WriteAllText(filePath, updated, encoding);
                    }
                    else
                    {
                        AtomicFile.WriteAllText(filePath, BuildConfigText(), Encoding.UTF8);
                    }
                }
                MelonLogger.Msg($"[SaveCustomKey] 인벤토리에서 노트 스킨 변경 → CustomNotes={value} (config.txt 저장)");
            }
            catch (Exception ex)
            {
                // 메모리 값은 바뀌었지만, 다음 곡에서 파일의 옛 값이 다시 읽힐 수 있다.
                MelonLogger.Warning($"[SaveCustomKey] CustomNotes를 config.txt에 저장하지 못했습니다: {ex.Message}");
            }
        }

        /// <summary>
        /// config.txt에서 keys 중 하나로 시작하는 설정 줄의 값만 value로 고쳐 쓴다(다른 줄과 주석, BOM, 줄바꿈은 그대로).
        /// 해당하는 줄이 하나라도 있었으면 true.
        /// </summary>
        private static bool RewriteConfigValues(string[] keys, string value)
        {
            string filePath = ConfigFilePath;
            if (!File.Exists(filePath))
                return false;

            string text = ReadConfigTextWithEncoding(File.ReadAllBytes(filePath), out Encoding encoding);

            var pattern = new Regex(
                @"^([ \t]*(?:" + string.Join("|", Array.ConvertAll(keys, Regex.Escape)) + @")[ \t]*=)[^\r\n]*",
                RegexOptions.Multiline | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
                TimeSpan.FromSeconds(1));
            if (!pattern.IsMatch(text))
                return false;

            string updated = pattern.Replace(text, "${1}" + value.Replace("$", "$$"));
            if (updated != text)
                AtomicFile.WriteAllText(filePath, updated, encoding);
            return true;
        }

        private static string ReadConfigTextWithEncoding(byte[] raw, out Encoding encoding)
        {
            if (raw.Length >= 3 && raw[0] == 0xEF && raw[1] == 0xBB && raw[2] == 0xBF)
            {
                encoding = new UTF8Encoding(true);
                return new UTF8Encoding(false).GetString(raw, 3, raw.Length - 3);
            }
            if (raw.Length >= 4 && raw[0] == 0xFF && raw[1] == 0xFE && raw[2] == 0x00 && raw[3] == 0x00)
            {
                encoding = new UTF32Encoding(false, true);
                return Encoding.UTF32.GetString(raw, 4, raw.Length - 4);
            }
            if (raw.Length >= 4 && raw[0] == 0x00 && raw[1] == 0x00 && raw[2] == 0xFE && raw[3] == 0xFF)
            {
                encoding = new UTF32Encoding(true, true);
                return new UTF32Encoding(true, false).GetString(raw, 4, raw.Length - 4);
            }
            if (raw.Length >= 2 && raw[0] == 0xFF && raw[1] == 0xFE)
            {
                encoding = new UnicodeEncoding(false, true);
                return Encoding.Unicode.GetString(raw, 2, raw.Length - 2);
            }
            if (raw.Length >= 2 && raw[0] == 0xFE && raw[1] == 0xFF)
            {
                encoding = new UnicodeEncoding(true, true);
                return Encoding.BigEndianUnicode.GetString(raw, 2, raw.Length - 2);
            }
            encoding = new UTF8Encoding(false);
            return encoding.GetString(raw);
        }

        /// <summary>
        /// 설정 파일을 디스크에서 다시 읽는다. 플레이 씬으로 넘어가는 순간에만 호출되므로
        /// 한 판이 진행되는 도중에 값이 바뀌는 일은 없다(= 수정한 설정은 다음 플레이부터 적용).
        /// 게임을 재시작하지 않아도 되지만, 플레이 중 노트가 튀거나 굳는 부작용도 없다.
        /// </summary>
        public static void Reload(string reason)
        {
            // 씬 전환 콜백에서 불리므로 여기서 예외가 새어나가면 다른 구독자까지 끊긴다.
            try
            {
                EnsureInitialized();

                var before = Snapshot();
                LoadFromDisk(isReload: true, reason: reason);
                _reloadCount++;
                LogDiff(before, Snapshot(), reason);
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"[SaveCustomKey] 설정 재로드 실패 ({reason}): {ex.Message}");
            }
        }

        private static void LoadFromDisk(bool isReload, string reason)
        {
            string stage = isReload ? "재로드" : "초기화";

            try
            {
                string configFilePath = ConfigFilePath;
                Directory.CreateDirectory(Path.GetDirectoryName(configFilePath));

                if (!File.Exists(configFilePath))
                {
                    AtomicFile.WriteAllText(configFilePath, BuildConfigText(), Encoding.UTF8);
                    MelonLogger.Msg($"[SaveCustomKey] 기본 설정 파일 생성 완료: {configFilePath}");
                }

                if (isReload && ModLog.Level == ModLogLevel.Verbose)
                    ModLog.Verbose($"[SaveCustomKey] 설정 재로드 시도 #{_reloadCount + 1} ({reason}) - {configFilePath}");

                LoadConfigFile(configFilePath, isReload);
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"[SaveCustomKey] 설정 파일 {stage} 중 오류: {ex.Message}");
            }
        }

        /// <summary>표의 구역 순서대로, 지금 값을 넣은 설정 파일 전체 내용.</summary>
        private static string BuildConfigText()
        {
            var sb = new StringBuilder();
            sb.AppendLine("# sxtg2 모드 설정 파일 (SaveCustomKey/config.txt)");
            sb.AppendLine("# 저장하면 다음 곡(플레이 씬에 들어갈 때)부터 적용됩니다. 게임을 다시 켤 필요는 없습니다.");
            sb.AppendLine("# 켜기/끄기 값: 1/0, true/false, 켜짐/꺼짐, on/off 모두 됩니다. # 또는 // 로 시작하는 줄은 주석입니다.");

            foreach (var section in Sections)
            {
                sb.AppendLine();
                sb.AppendLine($"{SectionMarker}{section.Title}] =====");
                foreach (var line in section.Comments)
                    sb.AppendLine("# " + line);

                foreach (var setting in section.Settings)
                {
                    if (setting.Legacy)
                        continue;

                    sb.AppendLine();
                    foreach (var line in setting.Comments)
                        sb.AppendLine("# " + line);
                    sb.AppendLine($"{setting.Key}={setting.Format()}");
                }
            }

            return sb.ToString();
        }

        private static void LoadConfigFile(string filePath, bool isReload)
        {
            string[] lines;
            try
            {
                lines = File.ReadAllLines(filePath, Encoding.UTF8);
            }
            catch (Exception ex)
            {
                // 에디터가 저장하는 중이면 파일이 잠겨 있을 수 있다. 여기서 값을 기본값으로 밀어버리면
                // 멀쩡히 쓰던 설정이 통째로 날아가므로, 손대지 않고 물러난다(다음 플레이 때 다시 시도).
                MelonLogger.Error($"[SaveCustomKey] 설정 파일 읽기 실패 - 기존 값을 유지합니다: {ex.Message}");
                return;
            }

            try
            {
                // 반드시 읽기에 성공한 뒤에 리셋한다. 지워진 줄이 이전 값으로 남는 걸 막는 용도라
                // 읽기 실패 시점에 먼저 리셋해버리면 설정이 날아간다.
                if (isReload)
                    ResetToDefaults();

                var seenKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var unknownKeys = new List<string>();
                foreach (var line in lines)
                {
                    var trimmed = line.Trim();
                    if (string.IsNullOrEmpty(trimmed) || trimmed.StartsWith("#", StringComparison.Ordinal) || trimmed.StartsWith("//", StringComparison.Ordinal))
                        continue;

                    var parts = trimmed.Split(KeyValueSeparators, 2);
                    if (parts.Length != 2)
                        continue;

                    var key = parts[0].Trim();
                    if (!SettingsByName.TryGetValue(key, out var setting))
                    {
                        unknownKeys.Add(key);
                        continue;
                    }

                    setting.Parse(parts[1].Trim());
                    seenKeys.Add(setting.Key);
                }

                if (unknownKeys.Count > 0)
                {
                    string message = $"[SaveCustomKey] 모르는 설정 이름이라 무시했습니다: {string.Join(", ", unknownKeys)}";
                    if (isReload)
                        ModLog.Verbose(message);
                    else
                        MelonLogger.Warning(message);
                }

                Validate();

                // 파일 전체를 다시 쓰는 건 게임을 켤 때만 한다. 곡마다 하는 재로드 중에 하면, 마침 에디터가 저장하던
                // 파일을 반쯤 읽고 "빠진 항목이 있다"며 덮어써 버릴 수 있다.
                if (!isReload)
                    RewriteIfOutdated(filePath, lines, seenKeys);

                // 최초 로드는 전체를 남기고, 재로드는 바뀐 항목만 LogDiff가 남긴다.
                // 플레이할 때마다 이 긴 줄이 찍히면 로그가 못 쓰게 되므로 재로드 시엔 상세 레벨로 내린다.
                if (isReload)
                {
                    if (ModLog.Level == ModLogLevel.Verbose)
                        ModLog.Verbose($"[SaveCustomKey] 재로드 후 전체 설정 - {Summary()}");
                }
                else
                    MelonLogger.Msg($"[SaveCustomKey] 설정 로드 완료 - {Summary()}");
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"[SaveCustomKey] 설정 파싱 실패: {ex.Message}");
            }
        }

        /// <summary>서로 얽힌 값들을 맞춘다. 각 값의 범위 검사는 읽을 때 이미 끝났다.</summary>
        private static void Validate()
        {
            if (NoteSpeedChaosMin > NoteSpeedChaosMax)
            {
                MelonLogger.Warning($"[SaveCustomKey] NoteSpeedChaosMin({NoteSpeedChaosMin:0.##})이 Max({NoteSpeedChaosMax:0.##})보다 큽니다 → 두 값을 맞바꿉니다.");
                float swap = NoteSpeedChaosMin;
                NoteSpeedChaosMin = NoteSpeedChaosMax;
                NoteSpeedChaosMax = swap;
            }

            if (SuddenPercent + HiddenPercent > 90f)
            {
                float reduced = 90f - SuddenPercent;
                MelonLogger.Warning($"[SaveCustomKey] Sudden({SuddenPercent:0.#}%) + Hidden({HiddenPercent:0.#}%)이 90%를 넘어 노트가 안 보이게 됩니다 → Hidden을 {reduced:0.#}%로 줄입니다.");
                HiddenPercent = reduced;
            }

            RefreshLaneCoverCache();
            if (!EnableFadeIn && !EnableFadeOut)
                return;

            var band = LaneCover;
            if (band.VisibleSpan < 10f)
            {
                // 서든+히든만으로는 항상 10% 이상 남으므로, 페이드를 끄면 다시 보인다.
                MelonLogger.Warning($"[SaveCustomKey] 페이드 인/아웃까지 합치면 보이는 구간이 {Math.Max(0f, band.VisibleSpan):0.#}%뿐이라 노트가 거의 안 보입니다 " +
                    $"(FadeIn 시작 {FadeInStart:0.#}%, FadeOut 끝 {Math.Max(0f, FadeOutStart - FadeOutLength):0.#}%) → 페이드 인/아웃을 끕니다.");
                EnableFadeIn = false;
                EnableFadeOut = false;
                RefreshLaneCoverCache();
            }
            else if (band.FarOpaque < band.NearOpaque)
            {
                MelonLogger.Warning($"[SaveCustomKey] 페이드 인이 끝나기({band.FarOpaque:0.#}%) 전에 페이드 아웃이 시작돼({band.NearOpaque:0.#}%) 노트가 끝까지 완전히 진해지지 않습니다.");
            }
        }

        /// <summary>
        /// 파일이 구역 형식이 아니거나(이전 버전) 빠진 항목이 있으면, 지금 값으로 파일 전체를 구역 형식으로 다시 쓴다.
        /// 값은 그대로 옮겨지고(별칭은 대표 이름으로), 원래 파일은 config.txt.bak으로 남긴다. 직접 단 주석은 백업에만 남는다.
        /// </summary>
        private static void RewriteIfOutdated(string filePath, string[] lines, HashSet<string> seenKeys)
        {
            bool sectioned = Array.Exists(lines, line => line.TrimStart().StartsWith(SectionMarker, StringComparison.Ordinal));
            var missing = new List<string>();
            foreach (var section in Sections)
            {
                foreach (var setting in section.Settings)
                {
                    if (!setting.Legacy && !seenKeys.Contains(setting.Key))
                        missing.Add(setting.Key);
                }
            }

            if (sectioned && missing.Count == 0)
                return;

            try
            {
                File.Copy(filePath, filePath + ".bak", overwrite: true);
                AtomicFile.WriteAllText(filePath, BuildConfigText(), Encoding.UTF8);
                MelonLogger.Msg(sectioned
                    ? $"[SaveCustomKey] 설정 파일에 없던 항목({string.Join(", ", missing)})을 넣어 다시 정리했습니다. 원본은 config.txt.bak"
                    : "[SaveCustomKey] 설정 파일을 카테고리 구역 형식으로 다시 정리했습니다. 값은 그대로이고, 원본은 config.txt.bak");
            }
            catch (Exception ex)
            {
                // 못 고쳐도 읽은 값은 그대로 쓴다. 다음 로드 때 다시 시도한다.
                MelonLogger.Warning($"[SaveCustomKey] 설정 파일을 구역 형식으로 정리하지 못했습니다: {ex.Message}");
            }
        }
    }
}
