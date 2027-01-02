using System;
using System.Collections.Generic;
using UnityEngine;
using sxtg2.Helpers;

namespace sxtg2.Features
{
    public static partial class JudgmentBar
    {
        private static readonly Dictionary<(int, int), Texture2D> CapsuleTexCache = new Dictionary<(int, int), Texture2D>();
        private static readonly Dictionary<(int, int), Texture2D> TriangleTexCache = new Dictionary<(int, int), Texture2D>();

        private static void ClearTextureCache(Dictionary<(int, int), Texture2D> cache)
        {
            foreach (var tex in cache.Values)
            {
                if (tex != null)
                    UnityEngine.Object.Destroy(tex);
            }
            cache.Clear();
        }

        private static void DrawShadowedLabel(float x, float y, float width, float height, string text, GUIStyle style, Color textColor, Color shadowColor)
        {
            style.normal.textColor = shadowColor;
            GUI.Label(new Rect(x - LabelShadowOffset, y - LabelShadowOffset, width, height), text, style);
            GUI.Label(new Rect(x + LabelShadowOffset, y - LabelShadowOffset, width, height), text, style);
            GUI.Label(new Rect(x - LabelShadowOffset, y + LabelShadowOffset, width, height), text, style);
            GUI.Label(new Rect(x + LabelShadowOffset, y + LabelShadowOffset, width, height), text, style);

            style.normal.textColor = textColor;
            GUI.Label(new Rect(x, y, width, height), text, style);
        }

        /// <summary>등급 색에 pop(1 → 0)만큼 흰빛을 섞는다.</summary>
        private static Color Highlight(Color color, float alpha, float pop)
        {
            return new Color(HudMotion.Whiten(color.r, pop), HudMotion.Whiten(color.g, pop), HudMotion.Whiten(color.b, pop), alpha);
        }

        /// <summary>shapeType(0=사각, 1=알약 캡슐, 2=삼각/다이아몬드)에 따라 판정 바를 그린다.</summary>
        private static void DrawBarShape(int shapeType, Rect rect, Color color)
        {
            int w = Mathf.RoundToInt(rect.width);
            int h = Mathf.RoundToInt(rect.height);
            if (w < 2 || h < 2 || shapeType == 0)
            {
                GuiTextures.Fill(rect, color);
                return;
            }

            Texture2D tex = null;
            if (shapeType == 1)
                tex = GetCapsuleTexture(w, h);
            else if (shapeType == 2)
                tex = GetTriangleTexture(w, h);

            if (tex == null)
            {
                GuiTextures.Fill(rect, color);
                return;
            }

            GUI.color = color;
            GUI.DrawTexture(rect, tex);
            GUI.color = Color.white;
        }

        private static Texture2D GetOrCreateMaskTexture(
            Dictionary<(int, int), Texture2D> cache,
            int w,
            int h,
            Action<Color32[], int, int> fillPixels)
        {
            var key = (w, h);
            if (cache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            // 판정 범위가 자잘하게 바뀔 때마다 캐시가 무한정 쌓이는 걸 막는 안전장치
            if (cache.Count > MaxTexCacheEntries)
                ClearTextureCache(cache);

            var tex = new Texture2D(w, h, TextureFormat.ARGB32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            try
            {
                var pixels = new Color32[w * h];
                fillPixels(pixels, w, h);
                tex.SetPixels32(pixels);
                tex.Apply();
                cache[key] = tex;
                return tex;
            }
            catch
            {
                UnityEngine.Object.Destroy(tex);
                throw;
            }
        }

        /// <summary>양끝이 반원인 알약(스타디움) 모양의 알파 마스크 텍스처를 생성/캐시한다.</summary>
        private static Texture2D GetCapsuleTexture(int w, int h)
        {
            return GetOrCreateMaskTexture(CapsuleTexCache, w, h, (pixels, width, height) =>
            {
                float radius = Mathf.Min(width, height) / 2f;
                float ax, ay, bx, by;
                if (width >= height)
                {
                    ax = radius; ay = height / 2f;
                    bx = width - radius; by = height / 2f;
                }
                else
                {
                    ax = width / 2f; ay = radius;
                    bx = width / 2f; by = height - radius;
                }

                for (int y = 0; y < height; y++)
                {
                    float py = y + 0.5f;
                    int row = y * width;
                    for (int x = 0; x < width; x++)
                    {
                        float px = x + 0.5f;
                        float signedDist = DistanceToSegment(px, py, ax, ay, bx, by) - radius;
                        float alpha = Mathf.Clamp01(0.5f - signedDist);
                        pixels[row + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                    }
                }
            });
        }

        /// <summary>중앙이 가장 넓고 양끝이 뾰족해지는 삼각/다이아몬드 모양의 알파 마스크 텍스처를 생성/캐시한다.</summary>
        private static Texture2D GetTriangleTexture(int w, int h)
        {
            return GetOrCreateMaskTexture(TriangleTexCache, w, h, (pixels, width, height) =>
            {
                float halfW = width / 2f;
                float halfH = height / 2f;
                float hyp = Mathf.Sqrt(halfW * halfW + halfH * halfH);

                for (int y = 0; y < height; y++)
                {
                    float dy = Mathf.Abs((y + 0.5f) - halfH);
                    int row = y * width;
                    for (int x = 0; x < width; x++)
                    {
                        float dx = Mathf.Abs((x + 0.5f) - halfW);
                        // 다이아몬드/삼각 빗면 직선방정식 기반 부호있는 거리 계산 (halfH * dx + halfW * dy - halfW * halfH = 0)
                        float signedDist = (halfH * dx + halfW * dy - halfW * halfH) / hyp;
                        float alpha = Mathf.Clamp01(0.5f - signedDist);
                        pixels[row + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                    }
                }
            });
        }

        private static float DistanceToSegment(float px, float py, float ax, float ay, float bx, float by)
        {
            float dx = bx - ax, dy = by - ay;
            float lenSq = dx * dx + dy * dy;
            float t = lenSq > 0.0001f ? Mathf.Clamp01(((px - ax) * dx + (py - ay) * dy) / lenSq) : 0f;
            float cx = ax + t * dx, cy = ay + t * dy;
            float ddx = px - cx, ddy = py - cy;
            return Mathf.Sqrt(ddx * ddx + ddy * ddy);
        }
    }
}
