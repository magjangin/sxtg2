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
        private static readonly float[] RangeMs = { 36f, 85f, 136f, 187f };

        private static Texture2D _whiteTex;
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
            RangeMs[0] = 36f;
            RangeMs[1] = 85f;
            RangeMs[2] = 136f;
            RangeMs[3] = 187f;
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
            catch
            {
                // 판정 모듈이 아직 준비되지 않은 프레임은 폴백 값 유지
            }
        }

        /// <summary>EJudges 값 이름("BLUESTAR" 등)의 JudgeNames 위치. 없으면 -1.</summary>
        internal static int JudgeIndexOf(string judgeName)
        {
            return Array.IndexOf(JudgeNames, judgeName);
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

                if (HitHistory.Count >= 512)
                    HitHistory.RemoveRange(0, HitHistory.Count - 511);

                HitHistory.Add(new HitTick
                {
                    offsetMs = offsetMs,
                    timeAdded = Time.time,
                    color = tickColor
                });
            }
            catch (Exception ex)
            {
                ModLog.Warning($"[JudgmentBar] 히트 데이터 등록 중 에러: {ex.Message}");
            }
        }

        public static void DrawJudgmentBar()
        {
            if (!SaveCustomKeyConfig.EnableJudgmentBar)
                return;

            try
            {
                float duration = 1.5f;
                float now = Time.time;
                int expiredCount = 0;
                while (expiredCount < HitHistory.Count && now - HitHistory[expiredCount].timeAdded > duration)
                {
                    expiredCount++;
                }
                if (expiredCount > 0)
                {
                    HitHistory.RemoveRange(0, expiredCount);
                }

                if (_whiteTex == null)
                {
                    _whiteTex = new Texture2D(1, 1);
                    _whiteTex.SetPixel(0, 0, Color.white);
                    _whiteTex.Apply();
                }

                float screenWidth = Screen.width;
                float screenHeight = Screen.height;

                bool isVertical = SaveCustomKeyConfig.JudgmentBarVertical;
                int trackShape = SaveCustomKeyConfig.JudgmentBarShape;
                int rangeShape = SaveCustomKeyConfig.JudgmentBarRangeShape == -1 ? trackShape : SaveCustomKeyConfig.JudgmentBarRangeShape;
                string side = SaveCustomKeyConfig.JudgmentBarSide;
                bool isLeft = side.Equals("Left", StringComparison.OrdinalIgnoreCase);
                bool isRight = side.Equals("Right", StringComparison.OrdinalIgnoreCase);
                float barW = isVertical ? 24f : 300f;
                float barH = isVertical ? 300f : 24f;

                const float edgeMargin = 60f;
                float centerX;
                if (isLeft)
                    centerX = isVertical ? edgeMargin : edgeMargin + barW / 2f;
                else if (isRight)
                    centerX = isVertical ? (screenWidth - edgeMargin) : (screenWidth - edgeMargin - barW / 2f);
                else // Center(기본값): 세로는 왼쪽 고정, 가로는 화면 정중앙 - 기존 동작 그대로
                    centerX = isVertical ? edgeMargin : screenWidth / 2f;

                float centerY = screenHeight / 2f;

                // 눈금 범위는 게임의 최대 판정 폭(REDSTAR 경계)에 맞춘다.
                float maxMsRange = RangeMs[3] > 0f ? RangeMs[3] : 187f;
                float scale = (isVertical ? (barH / 2f) : (barW / 2f)) / maxMsRange;

                // 1. 전체 배경 트랙 (±REDSTAR 범위)
                DrawBarShape(trackShape, new Rect(centerX - barW / 2f, centerY - barH / 2f, barW, barH), new Color(0.08f, 0.08f, 0.08f, 0.65f));

                // 2~4. 실제 판정 범위 박스 (넓은 등급부터 겹쳐 그림)
                DrawRangeBox(centerX, centerY, barW, barH, isVertical, RangeMs[2] * 2f * scale, new Color(0.65f, 0.55f, 0.12f, 0.18f), rangeShape); // YELLOWSTAR
                DrawRangeBox(centerX, centerY, barW, barH, isVertical, RangeMs[1] * 2f * scale, new Color(0.75f, 0.75f, 0.75f, 0.20f), rangeShape); // WHITESTAR
                DrawRangeBox(centerX, centerY, barW, barH, isVertical, RangeMs[0] * 2f * scale, new Color(0.20f, 0.50f, 0.85f, 0.32f), rangeShape); // BLUESTAR

                // 정확한 판정이 이어지면 기준선 뒤가 은은하게 밝아진다
                float glowAlpha = _glow.Step(HudMotion.Now());
                if (glowAlpha > 0f)
                    DrawColorRect(isVertical
                        ? new Rect(centerX - barW / 2f, centerY - SteadyGlow.Width / 2f, barW, SteadyGlow.Width)
                        : new Rect(centerX - SteadyGlow.Width / 2f, centerY - barH / 2f, SteadyGlow.Width, barH), Highlight(JudgeColor(0), glowAlpha, 0.5f));

                // 4. Center Line (0ms)
                if (isVertical)
                    DrawColorRect(new Rect(centerX - barW / 2f - 2f, centerY - 1f, barW + 4f, 2f), Color.white);
                else
                    DrawColorRect(new Rect(centerX - 1f, centerY - barH / 2f - 2f, 2f, barH + 4f), Color.white);

                // 5. 히트 잔상 틱 렌더링
                foreach (var tick in HitHistory)
                {
                    float ms = Mathf.Clamp(tick.offsetMs, -maxMsRange, maxMsRange);
                    float elapsed = now - tick.timeAdded;
                    float alpha = Mathf.Clamp01(1f - (elapsed / duration));
                    // 방금 난 판정은 잠깐 밝고 길게 보인다. 위치(오차)는 그대로다.
                    float pop = HudMotion.Pop(elapsed);
                    float extend = 1f + HudMotion.PopLength * pop;
                    Color finalColor = Highlight(tick.color, alpha * 0.9f, pop);

                    if (isVertical)
                    {
                        // 세로 바: 위쪽 = +ms (FAST), 아래쪽 = -ms (SLOW)
                        float tickY = centerY - (ms * scale);
                        DrawColorRect(new Rect(centerX - barW / 2f - extend, tickY - 1f, barW + extend * 2f, 2f), finalColor);
                    }
                    else
                    {
                        // 가로 바: 오른쪽 = +ms (FAST), 왼쪽 = -ms (SLOW)
                        float tickX = centerX + (ms * scale);
                        DrawColorRect(new Rect(tickX - 1f, centerY - barH / 2f - extend, 2f, barH + extend * 2f), finalColor);
                    }
                }

                // 6. 최근 판정 평균: 라벨 반대쪽 가장자리에서 부드럽게 따라간다
                float trendAlpha = _trend.Step(HudMotion.Now(), out float trendMs);
                if (trendAlpha > 0f)
                {
                    float along = Mathf.Clamp(trendMs, -maxMsRange, maxMsRange) * scale;
                    float outer = OffsetTrend.MarkGap + OffsetTrend.MarkLength;
                    Rect mark = isVertical
                        ? new Rect(isRight ? centerX + barW / 2f + OffsetTrend.MarkGap : centerX - barW / 2f - outer, centerY - along - OffsetTrend.MarkWidth / 2f, OffsetTrend.MarkLength, OffsetTrend.MarkWidth)
                        : new Rect(centerX + along - OffsetTrend.MarkWidth / 2f, centerY + barH / 2f + OffsetTrend.MarkGap, OffsetTrend.MarkWidth, OffsetTrend.MarkLength);
                    float markAlpha = trendAlpha * (0.72f + 0.28f * _trend.Tightness);
                    DrawColorRect(new Rect(mark.x - OffsetTrend.MarkEdge, mark.y - OffsetTrend.MarkEdge, mark.width + 2f * OffsetTrend.MarkEdge, mark.height + 2f * OffsetTrend.MarkEdge), new Color(0f, 0f, 0f, trendAlpha * 0.6f));
                    DrawColorRect(mark, new Color(1f, 1f, 1f, markAlpha));
                }

                // 7. 실시간 ms 오차 텍스트 출력
                float textElapsed = now - _lastHitTime;
                if (textElapsed < duration && !string.IsNullOrEmpty(_lastHitText))
                {
                    string msText = _lastHitText;

                    float alpha = Mathf.Clamp01(1f - (textElapsed / duration));

                    if (_labelStyle == null)
                    {
                        _labelStyle = new GUIStyle(GUI.skin.label)
                        {
                            fontStyle = FontStyle.Bold,
                            alignment = TextAnchor.MiddleLeft
                        };
                    }
                    _labelStyle.fontSize = 16;

                    // 세로 바가 화면 오른쪽에 있으면 라벨이 화면 밖으로 나가므로 바 왼쪽에 붙인다.
                    bool labelOnLeftOfBar = isVertical && isRight;
                    _labelStyle.alignment = labelOnLeftOfBar ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;

                    const float labelWidth = 260f;
                    Rect labelRect = isVertical
                        ? (labelOnLeftOfBar
                            ? new Rect(centerX - barW / 2f - 10f - labelWidth, centerY - 12f, labelWidth, 24f)
                            : new Rect(centerX + barW / 2f + 10f, centerY - 12f, labelWidth, 24f))
                        : new Rect(centerX - 90f, centerY - barH / 2f - 28f, labelWidth, 24f);

                    // 그림자
                    _labelStyle.normal.textColor = new Color(0f, 0f, 0f, alpha * 0.8f);
                    float offset = 1.5f;
                    GUI.Label(new Rect(labelRect.x - offset, labelRect.y - offset, labelRect.width, labelRect.height), msText, _labelStyle);
                    GUI.Label(new Rect(labelRect.x + offset, labelRect.y - offset, labelRect.width, labelRect.height), msText, _labelStyle);
                    GUI.Label(new Rect(labelRect.x - offset, labelRect.y + offset, labelRect.width, labelRect.height), msText, _labelStyle);
                    GUI.Label(new Rect(labelRect.x + offset, labelRect.y + offset, labelRect.width, labelRect.height), msText, _labelStyle);

                    // 메인 텍스트
                    _labelStyle.normal.textColor = Highlight(_lastHitColor, alpha, HudMotion.Pop(textElapsed));
                    GUI.Label(labelRect, msText, _labelStyle);
                }
            }
            catch (Exception ex)
            {
                ModLog.WarningOnChange("judgmentbar-draw", $"[JudgmentBar] OnGUI 드로우 에러: {ex.Message}");
            }
        }

        private static void DrawRangeBox(float centerX, float centerY, float barW, float barH, bool isVertical, float size, Color color, int shapeType)
        {
            Rect rect = isVertical
                ? new Rect(centerX - barW / 2f + 1f, centerY - size / 2f, barW - 2f, size)
                : new Rect(centerX - size / 2f, centerY - barH / 2f + 1f, size, barH - 2f);

            DrawBarShape(shapeType, rect, color);
        }

        /// <summary>등급 색에 pop(1 → 0)만큼 흰빛을 섞는다.</summary>
        private static Color Highlight(Color color, float alpha, float pop)
        {
            return new Color(HudMotion.Whiten(color.r, pop), HudMotion.Whiten(color.g, pop), HudMotion.Whiten(color.b, pop), alpha);
        }

        private static void DrawColorRect(Rect rect, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(rect, _whiteTex);
            GUI.color = Color.white;
        }

        /// <summary>shapeType(0=사각, 1=알약 캡슐, 2=삼각/다이아몬드)에 따라 판정 바를 그린다.</summary>
        private static void DrawBarShape(int shapeType, Rect rect, Color color)
        {
            int w = Mathf.RoundToInt(rect.width);
            int h = Mathf.RoundToInt(rect.height);
            if (w < 2 || h < 2 || shapeType == 0)
            {
                DrawColorRect(rect, color);
                return;
            }

            Texture2D tex = null;
            if (shapeType == 1)
                tex = GetCapsuleTexture(w, h);
            else if (shapeType == 2)
                tex = GetTriangleTexture(w, h);

            if (tex == null)
            {
                DrawColorRect(rect, color);
                return;
            }

            GUI.color = color;
            GUI.DrawTexture(rect, tex);
            GUI.color = Color.white;
        }

        /// <summary>양끝이 반원인 알약(스타디움) 모양의 알파 마스크 텍스처를 생성/캐시한다.</summary>
        private static Texture2D GetCapsuleTexture(int w, int h)
        {
            var key = (w, h);
            if (CapsuleTexCache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            // 판정 범위가 자잘하게 바뀔 때마다 캐시가 무한정 쌓이는 걸 막는 안전장치
            if (CapsuleTexCache.Count > 64)
                ClearTextureCache(CapsuleTexCache);

            var tex = new Texture2D(w, h, TextureFormat.ARGB32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            float radius = Mathf.Min(w, h) / 2f;
            float ax, ay, bx, by;
            if (w >= h)
            {
                ax = radius; ay = h / 2f;
                bx = w - radius; by = h / 2f;
            }
            else
            {
                ax = w / 2f; ay = radius;
                bx = w / 2f; by = h - radius;
            }

            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float py = y + 0.5f;
                for (int x = 0; x < w; x++)
                {
                    float px = x + 0.5f;
                    float signedDist = DistanceToSegment(px, py, ax, ay, bx, by) - radius;
                    float alpha = Mathf.Clamp01(0.5f - signedDist);
                    pixels[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            CapsuleTexCache[key] = tex;
            return tex;
        }

        /// <summary>중앙이 가장 넓고 양끝이 뾰족해지는 삼각/다이아몬드 모양의 알파 마스크 텍스처를 생성/캐시한다.</summary>
        private static Texture2D GetTriangleTexture(int w, int h)
        {
            var key = (w, h);
            if (TriangleTexCache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            if (TriangleTexCache.Count > 64)
                ClearTextureCache(TriangleTexCache);

            var tex = new Texture2D(w, h, TextureFormat.ARGB32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            float cx = w / 2f;
            float cy = h / 2f;
            float halfW = w / 2f;
            float halfH = h / 2f;
            float hyp = Mathf.Sqrt(halfW * halfW + halfH * halfH);

            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float py = y + 0.5f;
                float dy = Mathf.Abs(py - cy);
                for (int x = 0; x < w; x++)
                {
                    float px = x + 0.5f;
                    float dx = Mathf.Abs(px - cx);

                    // 다이아몬드/삼각 빗면 직선방정식 기반 부호있는 거리 계산 (halfH * dx + halfW * dy - halfW * halfH = 0)
                    float signedDist = (halfH * dx + halfW * dy - halfW * halfH) / hyp;
                    float alpha = Mathf.Clamp01(0.5f - signedDist);
                    pixels[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            TriangleTexCache[key] = tex;
            return tex;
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
                if (!__result || __instance == null || _note == null)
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
                ModLog.Warning($"[JudgmentBar.Hook] TryJudgeShortNote Postfix 에러: {ex.Message}");
            }
        }
    }
}
