using System;
using System.Collections.Generic;
using System.IO;
using MelonLoader;
using UnityEngine;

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
