using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using HarmonyLib;
using MelonLoader;
using UnityEngine;

namespace sxtg2.Helpers
{
    /// <summary>게임 설치 폴더와 하위 표준 폴더 경로를 한 곳에서 계산한다.</summary>
    internal static class GamePaths
    {
        public static string GetGameRoot()
        {
            return Path.GetDirectoryName(Application.dataPath);
        }

        public static string GetSubFolder(string folderName)
        {
            string root = GetGameRoot();
            return string.IsNullOrEmpty(root) ? null : Path.Combine(root, folderName);
        }
    }

    internal static class SafeReflect
    {
        public static AccessTools.FieldRef<TInstance, TField> FieldRef<TInstance, TField>(string fieldName)
        {
            if (string.IsNullOrEmpty(fieldName))
                return null;

            try
            {
                var field = AccessTools.Field(typeof(TInstance), fieldName);
                if (field == null)
                {
                    MelonLogger.Warning($"[SafeReflect] 필드를 찾지 못했습니다: {typeof(TInstance).FullName}.{fieldName}");
                    return null;
                }
                if (field.IsLiteral)
                {
                    MelonLogger.Warning($"[SafeReflect] 상수(literal) 필드는 FieldRef로 접근할 수 없습니다: {typeof(TInstance).FullName}.{fieldName}");
                    return null;
                }
                if (typeof(TField).IsValueType ? field.FieldType != typeof(TField) : !typeof(TField).IsAssignableFrom(field.FieldType))
                {
                    MelonLogger.Warning($"[SafeReflect] 필드 형식이 맞지 않습니다: {typeof(TInstance).FullName}.{fieldName} (기대 {typeof(TField).Name}, 실제 {field.FieldType.Name})");
                    return null;
                }
                return AccessTools.FieldRefAccess<TInstance, TField>(field);
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"[SafeReflect] 필드 접근 실패 ({typeof(TInstance).FullName}.{fieldName}): {ex.Message}");
                return null;
            }
        }

        public static TDelegate MethodDelegate<TDelegate>(MethodInfo method) where TDelegate : Delegate
        {
            if (method == null)
                return null;
            if (method.IsGenericMethodDefinition)
            {
                MelonLogger.Warning($"[SafeReflect] 열린 제네릭 메서드는 델리게이트로 만들 수 없습니다 ({method.DeclaringType?.FullName}.{method.Name})");
                return null;
            }
            try
            {
                return AccessTools.MethodDelegate<TDelegate>(method);
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"[SafeReflect] 메서드 델리게이트 생성 실패 ({method.DeclaringType?.FullName}.{method.Name}): {ex.Message}");
                return null;
            }
        }
    }

    public enum ModLogLevel
    {
        ErrorsOnly = 0,
        Normal = 1,
        Verbose = 2
    }

    /// <summary>판정바·키뷰어·레인 커버 디버그·마라톤 표시가 함께 쓰는 1x1 흰 텍스처(색은 <c>GUI.color</c>로 입힌다).</summary>
    internal static class GuiTextures
    {
        private static Texture2D _white;

        /// <summary>메인 스레드(OnGUI)에서만 부른다. 게임이 지웠으면 다시 만든다.</summary>
        public static Texture2D White
        {
            get
            {
                if (_white == null)
                {
                    _white = new Texture2D(1, 1);
                    _white.SetPixel(0, 0, Color.white);
                    _white.Apply();
                }
                return _white;
            }
        }

        /// <summary>사각형을 한 색으로 채우고 GUI 색을 흰색으로 되돌린다.</summary>
        public static void Fill(Rect rect, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(rect, White);
            GUI.color = Color.white;
        }

        /// <summary>PNG/JPG 바이트에서 Sprite와 Texture2D를 만들고 실패 시 텍스처를 즉시 정리한다.</summary>
        public static Sprite LoadSpriteFromBytes(byte[] bytes, out Texture2D texture)
        {
            texture = null;
            if (bytes == null || bytes.Length == 0)
                return null;

            texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!texture.LoadImage(bytes))
            {
                UnityEngine.Object.Destroy(texture);
                texture = null;
                return null;
            }

            try
            {
                return Sprite.Create(
                    texture,
                    new Rect(0, 0, texture.width, texture.height),
                    new Vector2(0.5f, 0.5f));
            }
            catch
            {
                UnityEngine.Object.Destroy(texture);
                texture = null;
                throw;
            }
        }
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

namespace sxtg2.Helpers.Track
{
    public static class ThumbnailLoader
    {
        private const int MaxCacheEntries = 64;

        private struct CachedJacket
        {
            public long Ticks;
            public long Length;
            public Sprite Sprite;
            public Texture2D Texture;
        }

        private static readonly Dictionary<string, CachedJacket> Cache =
            new Dictionary<string, CachedJacket>(StringComparer.OrdinalIgnoreCase);

        private static readonly string[] DefaultNames =
        {
            "thumb.png",
            "thumbnail.png",
            "jacket.png",
            "cover.png",
            "image.png"
        };

        public static Sprite LoadThumbnail(string trackId, string albumFolder)
        {
            if (string.IsNullOrEmpty(albumFolder) || !Directory.Exists(albumFolder))
                return null;

            try
            {
                foreach (string fileName in GetCandidateNames(trackId))
                {
                    string path = Path.Combine(albumFolder, fileName);
                    if (File.Exists(path))
                        return LoadSpriteCached(path);
                }
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"[ThumbnailLoader] 썸네일 로드 실패: {ex.Message}");
            }

            return null;
        }

        private static IEnumerable<string> GetCandidateNames(string trackId)
        {
            foreach (string name in DefaultNames)
                yield return name;

            if (string.IsNullOrEmpty(trackId))
                yield break;

            yield return trackId + "_thumb.png";
            yield return trackId + "_thumbnail.png";
            yield return trackId + "_jacket.png";
            yield return trackId + ".png";
        }

        private static Sprite LoadSpriteCached(string path)
        {
            string fullPath = Path.GetFullPath(path);
            var info = new FileInfo(fullPath);
            if (!info.Exists)
                return null;

            long ticks = info.LastWriteTimeUtc.Ticks;
            long length = info.Length;
            if (Cache.TryGetValue(fullPath, out var cached))
            {
                if (cached.Sprite != null && cached.Ticks == ticks && cached.Length == length)
                    return cached.Sprite;

                DestroyCached(cached);
                Cache.Remove(fullPath);
            }

            Sprite loaded = LoadSprite(fullPath, out Texture2D texture);
            if (loaded == null)
                return null;

            // 곡 선택 화면 재진입마다 새 Texture2D/Sprite가 누적(VRAM 누수)되지 않도록 경로 기준으로 재사용한다.
            // 여기서 한도를 넘겼다고 비우면 안 된다. 지금 목록에 보이는 자켓까지 파괴돼 기본 자켓으로 바뀐다(v1.10.1). 정리는 TrimCache가 한다.
            Cache[fullPath] = new CachedJacket
            {
                Ticks = ticks,
                Length = length,
                Sprite = loaded,
                Texture = texture
            };
            return loaded;
        }

        /// <summary>곡 선택 화면에 새로 들어올 때(목록이 아직 자켓을 쓰지 않을 때)만 부른다. 한도를 넘게 쌓였으면 비운다.</summary>
        internal static void TrimCache()
        {
            if (Cache.Count <= MaxCacheEntries)
                return;

            foreach (var entry in Cache.Values)
                DestroyCached(entry);
            Cache.Clear();
        }

        private static void DestroyCached(CachedJacket entry)
        {
            if (entry.Sprite != null)
                UnityEngine.Object.Destroy(entry.Sprite);
            if (entry.Texture != null)
                UnityEngine.Object.Destroy(entry.Texture);
        }

        private static Sprite LoadSprite(string path, out Texture2D texture)
        {
            byte[] bytes = SharedFile.ReadAllBytes(path);
            Sprite sprite = GuiTextures.LoadSpriteFromBytes(bytes, out texture);
            if (sprite != null && texture != null)
            {
                MelonLogger.Msg(
                    $"[ThumbnailLoader] 자켓 로드: {Path.GetFileName(path)} " +
                    $"({texture.width}x{texture.height})");
            }
            return sprite;
        }
    }
}
