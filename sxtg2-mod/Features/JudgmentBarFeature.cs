using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using MelonLoader;
using RhythmGame;
using RhythmGame.Play;
using UnityEngine;
using sxtg2.Helpers;

namespace sxtg2.Features
{
    public struct HitTick
    {
        public float offsetMs;
        public float timeAdded;
        public Color color;
    }

    public static class JudgmentBar
    {
        private static readonly List<HitTick> HitHistory = new List<HitTick>();
        private static float _lastHitOffsetMs = 0f;
        private static float _lastHitTime = -999f;
        private static Color _lastHitColor = Color.white;
        private static int _lastHitJudge = -1;
        private static string _lastHitText = string.Empty;
        private static OffsetTrend _trend;
        private static SteadyGlow _glow;

        // EJudges 순서: BLUESTAR / WHITESTAR / YELLOWSTAR / REDSTAR
        private static readonly string[] JudgeNames = { "BLUESTAR", "WHITESTAR", "YELLOWSTAR", "REDSTAR" };

        // 게임의 RG_PS_Judgement.JudgeRange(초)를 ms로 캐시. 초기값은 SuperNova/Quasar 기준 폴백.
        private static readonly float[] DefaultRangeMs = { 36f, 85f, 136f, 187f };
        private static readonly float[] RangeMs = { 36f, 85f, 136f, 187f };

        private const int MaxHitHistory = 512;
        private const int MaxTexCacheEntries = 64;
        private const float TickSeconds = 1.5f; // 틱과 ms 글자가 남아 있는 시간
        private const float BarThickness = 24f;
        private const float BarLength = 300f;
        private const float BarEdgeMargin = 60f;
        private const float LabelWidth = 260f;
        private const float LabelHeight = 24f;
        private const float LabelShadowOffset = 1.5f;
        private static GUIStyle _labelStyle;
        private static readonly Dictionary<(int, int), Texture2D> CapsuleTexCache = new Dictionary<(int, int), Texture2D>();
        private static readonly Dictionary<(int, int), Texture2D> TriangleTexCache = new Dictionary<(int, int), Texture2D>();

        public static void Reset()
        {
            HitHistory.Clear();
            _trend.Reset();
            _glow.Reset();
            _lastHitOffsetMs = 0f;
            _lastHitTime = -999f;
            _lastHitColor = Color.white;
            _lastHitJudge = -1;
            _lastHitText = string.Empty;
            Array.Copy(DefaultRangeMs, RangeMs, RangeMs.Length);
        }

        private static void ClearTextureCache(Dictionary<(int, int), Texture2D> cache)
        {
            foreach (var tex in cache.Values)
            {
                if (tex != null)
                    UnityEngine.Object.Destroy(tex);
            }
            cache.Clear();
        }

        /// <summary>난이도별로 다른 실제 판정 범위를 게임에서 읽어온다.</summary>
        public static void RefreshJudgeRange()
        {
            try
            {
                ManagerPlay manager = ManagerPlay.Instance;
                if (manager == null)
                    return;

                RG_PS_Judgement judgeModule = manager.judgeModule;
                if (judgeModule == null)
                    return;

                var ranges = judgeModule.JudgeRange;
                if (ranges == null || ranges.Count < RangeMs.Length)
                    return;

                for (int i = 0; i < RangeMs.Length; i++)
                {
                    float ms = ranges[i] * 1000f;
                    if (ms > 0f && !float.IsInfinity(ms))
                        RangeMs[i] = ms;
                }
            }
            catch (Exception ex)
            {
                ModLog.WarningOnChange("judgmentbar-range", "[JudgmentBar] 판정 범위 조회 실패", ex);
            }
        }

        private static Color JudgeColor(int judgeIndex)
        {
            switch (judgeIndex)
            {
                case 0: return new Color(0.30f, 0.65f, 1f);    // BLUESTAR
                case 1: return new Color(0.95f, 0.95f, 0.95f); // WHITESTAR
                case 2: return new Color(1f, 0.85f, 0.20f);    // YELLOWSTAR
                case 3: return new Color(0.95f, 0.25f, 0.25f); // REDSTAR
                default: return new Color(0.7f, 0.7f, 0.7f);
            }
        }

        public static void RegisterHit(float gapInSeconds, int judgeIndex)
        {
            try
            {
                if (float.IsNaN(gapInSeconds) || float.IsInfinity(gapInSeconds))
                    return;
                float offsetMs = gapInSeconds * 1000f;
                if (float.IsNaN(offsetMs) || float.IsInfinity(offsetMs))
                    return;
                Color tickColor = JudgeColor(judgeIndex);

                _lastHitOffsetMs = offsetMs;
                _lastHitTime = Time.time;
                _lastHitColor = tickColor;
                _lastHitJudge = judgeIndex;
                _lastHitText = JudgmentLabel.Format(offsetMs, (judgeIndex >= 0 && judgeIndex < JudgeNames.Length) ? JudgeNames[judgeIndex] : "?");

                double hitAt = HudMotion.Now();
                _trend.Add(offsetMs, hitAt);
                _glow.Add(judgeIndex == 0, hitAt);

                if (HitHistory.Count >= MaxHitHistory)
                    HitHistory.RemoveRange(0, HitHistory.Count - (MaxHitHistory - 1));

                HitHistory.Add(new HitTick
                {
                    offsetMs = offsetMs,
                    timeAdded = Time.time,
                    color = tickColor
                });
            }
            catch (Exception ex)
            {
                ModLog.WarningOnChange("judgmentbar-hit", "[JudgmentBar] 히트 데이터 등록 중 에러", ex);
            }
        }

        public static void DrawJudgmentBar()
        {
            if (!SaveCustomKeyConfig.EnableJudgmentBar)
                return;

            try
            {
                float now = Time.time;
                RemoveExpiredHits(now);

                BarLayout bar = GetLayout();
                DrawTrackAndRanges(bar);
                DrawCenterLine(bar);
                foreach (var tick in HitHistory)
                    DrawHitTick(bar, tick, now);
                DrawTrendMark(bar);
                DrawLastHitText(bar, now - _lastHitTime);
            }
            catch (Exception ex)
            {
                ModLog.WarningOnChange("judgmentbar-draw", "[JudgmentBar] OnGUI 드로우 에러", ex);
            }
        }

        private static void RemoveExpiredHits(float now)
        {
            int expiredCount = 0;
            while (expiredCount < HitHistory.Count && now - HitHistory[expiredCount].timeAdded > TickSeconds)
                expiredCount++;
            if (expiredCount > 0)
                HitHistory.RemoveRange(0, expiredCount);
        }

        /// <summary>설정과 화면 크기로 정한 막대의 자리. 막대 방향(along)은 ms, 막대를 가로지르는 방향(across)은 굵기다.</summary>
        private struct BarLayout
        {
            public bool Vertical;
            public bool RightSide;
            public float CenterX, CenterY, Width, Height;
            public float MaxMs; // 눈금 범위(REDSTAR 경계)
            public float Scale; // 1ms당 픽셀

            /// <summary>ms 위치의 화면 좌표. 세로는 위쪽, 가로는 오른쪽이 +ms(FAST)다.</summary>
            public float PositionOf(float ms)
            {
                float offset = Mathf.Clamp(ms, -MaxMs, MaxMs) * Scale;
                return Vertical ? CenterY - offset : CenterX + offset;
            }

            /// <summary>막대를 가로지르는 선. position은 막대 방향의 중심, extend는 막대 밖으로 나오는 길이.</summary>
            public Rect CrossLine(float position, float thickness, float extend)
            {
                return Vertical
                    ? new Rect(CenterX - Width / 2f - extend, position - thickness / 2f, Width + extend * 2f, thickness)
                    : new Rect(position - thickness / 2f, CenterY - Height / 2f - extend, thickness, Height + extend * 2f);
            }
        }

        private static BarLayout GetLayout()
        {
            bool vertical = SaveCustomKeyConfig.JudgmentBarVertical;
            string side = SaveCustomKeyConfig.JudgmentBarSide ?? string.Empty;
            bool left = side.Equals("Left", StringComparison.OrdinalIgnoreCase);
            bool right = side.Equals("Right", StringComparison.OrdinalIgnoreCase);
            var bar = new BarLayout
            {
                Vertical = vertical,
                RightSide = right,
                Width = vertical ? BarThickness : BarLength,
                Height = vertical ? BarLength : BarThickness,
                CenterY = (float)Screen.height / 2f,
                // 눈금 범위는 게임의 최대 판정 폭(REDSTAR 경계)에 맞춘다.
                MaxMs = RangeMs[3] > 0f ? RangeMs[3] : DefaultRangeMs[3]
            };
            bar.Scale = (vertical ? bar.Height : bar.Width) / 2f / bar.MaxMs;

            float inset = vertical ? BarEdgeMargin : BarEdgeMargin + bar.Width / 2f;
            if (right)
                bar.CenterX = Screen.width - inset;
            else if (left || vertical) // Center(기본값): 세로는 왼쪽 고정, 가로는 화면 정중앙
                bar.CenterX = inset;
            else
                bar.CenterX = Screen.width / 2f;
            return bar;
        }

        private static void DrawTrackAndRanges(BarLayout bar)
        {
            int trackShape = SaveCustomKeyConfig.JudgmentBarShape;
            int rangeShape = SaveCustomKeyConfig.JudgmentBarRangeShape == -1 ? trackShape : SaveCustomKeyConfig.JudgmentBarRangeShape;

            // 전체 배경 트랙 (±REDSTAR 범위)
            DrawBarShape(trackShape, new Rect(bar.CenterX - bar.Width / 2f, bar.CenterY - bar.Height / 2f, bar.Width, bar.Height), new Color(0.08f, 0.08f, 0.08f, 0.65f));

            // 실제 판정 범위 박스 (넓은 등급부터 겹쳐 그림)
            DrawRangeBox(bar, RangeMs[2], new Color(0.65f, 0.55f, 0.12f, 0.18f), rangeShape); // YELLOWSTAR
            DrawRangeBox(bar, RangeMs[1], new Color(0.75f, 0.75f, 0.75f, 0.20f), rangeShape); // WHITESTAR
            DrawRangeBox(bar, RangeMs[0], new Color(0.20f, 0.50f, 0.85f, 0.32f), rangeShape); // BLUESTAR
        }

        private static void DrawRangeBox(BarLayout bar, float rangeMs, Color color, int shapeType)
        {
            float middle = bar.Vertical ? bar.CenterY : bar.CenterX;
            DrawBarShape(shapeType, bar.CrossLine(middle, rangeMs * 2f * bar.Scale, -1f), color);
        }

        private static void DrawCenterLine(BarLayout bar)
        {
            float middle = bar.Vertical ? bar.CenterY : bar.CenterX;

            // 정확한 판정이 이어지면 기준선 뒤가 은은하게 밝아진다
            float glowAlpha = _glow.Step(HudMotion.Now());
            if (glowAlpha > 0f)
                GuiTextures.Fill(bar.CrossLine(middle, SteadyGlow.Width, 0f), Highlight(JudgeColor(0), glowAlpha, 0.5f));

            GuiTextures.Fill(bar.CrossLine(middle, 2f, 2f), Color.white);
        }

        private static void DrawHitTick(BarLayout bar, HitTick tick, float now)
        {
            float elapsed = now - tick.timeAdded;
            float alpha = Mathf.Clamp01(1f - (elapsed / TickSeconds));
            // 방금 난 판정은 잠깐 밝고 길게 보인다. 위치(오차)는 그대로다.
            float pop = HudMotion.Pop(elapsed);
            GuiTextures.Fill(bar.CrossLine(bar.PositionOf(tick.offsetMs), 2f, 1f + HudMotion.PopLength * pop), Highlight(tick.color, alpha * 0.9f, pop));
        }

        /// <summary>최근 판정 평균: 라벨 반대쪽 가장자리에서 부드럽게 따라간다.</summary>
        private static void DrawTrendMark(BarLayout bar)
        {
            float trendAlpha = _trend.Step(HudMotion.Now(), out float trendMs);
            if (trendAlpha <= 0f)
                return;

            float start = bar.PositionOf(trendMs) - OffsetTrend.MarkWidth / 2f;
            Rect mark;
            if (!bar.Vertical)
                mark = new Rect(start, bar.CenterY + bar.Height / 2f + OffsetTrend.MarkGap, OffsetTrend.MarkWidth, OffsetTrend.MarkLength);
            else if (bar.RightSide)
                mark = new Rect(bar.CenterX + bar.Width / 2f + OffsetTrend.MarkGap, start, OffsetTrend.MarkLength, OffsetTrend.MarkWidth);
            else
                mark = new Rect(bar.CenterX - bar.Width / 2f - OffsetTrend.MarkGap - OffsetTrend.MarkLength, start, OffsetTrend.MarkLength, OffsetTrend.MarkWidth);

            const float edge = OffsetTrend.MarkEdge;
            GuiTextures.Fill(new Rect(mark.x - edge, mark.y - edge, mark.width + 2f * edge, mark.height + 2f * edge), new Color(0f, 0f, 0f, trendAlpha * 0.6f));
            GuiTextures.Fill(mark, new Color(1f, 1f, 1f, trendAlpha * (0.72f + 0.28f * _trend.Tightness)));
        }

        private static void DrawLastHitText(BarLayout bar, float elapsed)
        {
            if (elapsed >= TickSeconds || string.IsNullOrEmpty(_lastHitText))
                return;

            if (_labelStyle == null)
                _labelStyle = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, fontSize = 16 };

            // 세로 바가 화면 오른쪽에 있으면 라벨이 화면 밖으로 나가므로 바 왼쪽에 붙인다.
            bool leftOfBar = bar.Vertical && bar.RightSide;
            _labelStyle.alignment = leftOfBar ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
            float x, y = bar.CenterY - 12f;
            if (leftOfBar)
                x = bar.CenterX - bar.Width / 2f - 10f - LabelWidth;
            else if (bar.Vertical)
                x = bar.CenterX + bar.Width / 2f + 10f;
            else
            {
                x = bar.CenterX - 90f;
                y = bar.CenterY - bar.Height / 2f - 28f;
            }

            float alpha = Mathf.Clamp01(1f - (elapsed / TickSeconds));
            DrawShadowedLabel(
                x, y, LabelWidth, LabelHeight, _lastHitText, _labelStyle,
                Highlight(_lastHitColor, alpha, HudMotion.Pop(elapsed)),
                new Color(0f, 0f, 0f, alpha * 0.8f));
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

            var pixels = new Color32[w * h];
            fillPixels(pixels, w, h);
            tex.SetPixels32(pixels);
            tex.Apply();
            cache[key] = tex;
            return tex;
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

    // FastSlowMeter 위젯이 꺼져 있거나 장착되지 않아도 판정바가 움직이도록
    // RG_PS_Judgement.TryJudgeShortNote를 직접 훅한다.
    [HarmonyPatch(typeof(RG_PS_Judgement), "TryJudgeShortNote", new[] { typeof(float), typeof(Note) })]
    public static class JudgmentBar_TryJudgeShortNote_Patch
    {
        // 원본은 첫 줄에서 인자 자체를 바꾼다(judgeTime -= adjustSync / 1000f). Harmony Postfix는 그 바뀐 값을 받으므로
        // Postfix의 judgeTime에서 보정값을 또 빼면 싱크 보정(adjustSync)이 0이 아닐 때 판정바가 그만큼 밀렸다(v1.6.6).
        // Prefix에서 바뀌기 전 값을 __state로 넘겨 게임과 같은 식(_note.timing - (원래 judgeTime - 보정))으로 계산한다.
        [HarmonyPrefix]
        private static void Prefix(float judgeTime, out float __state)
        {
            __state = judgeTime;
        }

        [HarmonyPostfix]
        private static void Postfix(RG_PS_Judgement __instance, Note _note, bool __result, float __state)
        {
            try
            {
                if (!__result || __instance == null || _note == null || float.IsNaN(__state) || float.IsInfinity(__state))
                    return;

                float adjustSyncSec = 0f;
                var userData = UserAccountModule.Instance != null ? UserAccountModule.Instance.userData : null;
                if (userData != null)
                    adjustSyncSec = (float)userData.adjustSync / 1000f;

                float deltaTime = _note.timing - (__state - adjustSyncSec);
                float absDelta = Mathf.Abs(deltaTime);

                int judgeIndex = -1;
                var ranges = __instance.JudgeRange;
                if (ranges != null)
                {
                    int limit = Math.Min(ranges.Count, 4);
                    for (int i = 0; i < limit; i++)
                    {
                        if (absDelta <= ranges[i])
                        {
                            judgeIndex = i;
                            break;
                        }
                    }
                }

                JudgmentBar.RegisterHit(deltaTime, judgeIndex);
                if (ModLog.Level == ModLogLevel.Verbose)
                    ModLog.Verbose($"[JudgmentBar] 히트 감지: judge={judgeIndex}, deltaTime={deltaTime:F4}s ({deltaTime * 1000f:F1}ms)");
            }
            catch (Exception ex)
            {
                ModLog.WarningOnChange("judgmentbar-hook", "[JudgmentBar.Hook] TryJudgeShortNote Postfix 에러", ex);
            }
        }
    }
}
