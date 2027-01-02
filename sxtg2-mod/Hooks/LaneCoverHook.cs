using System;
using System.Collections.Generic;
using HarmonyLib;
using RhythmGame;
using RhythmGame.Play;
using UnityEngine;
using UnityEngine.UI;
using sxtg2.Helpers;

namespace sxtg2.Hooks
{
    /// <summary>
    /// 서든(레인 위쪽을 가려 노트가 늦게 보임)·히든(판정선 쪽을 가려 노트가 사라짐).
    /// 노트 루트마다 RectMask2D를 달아 보이는 띠만 남기고 잘라낸다. 알파로 노트를 통째로 숨기면
    /// 홀드 몸통이 가림 경계에 걸쳤을 때 반만 가릴 수 없어서 클리핑을 쓴다.
    /// 판정은 Note.timing만 보므로 정확도 자체에는 영향이 없다.
    ///
    /// 판정선은 프리팹의 앵커 기준점이 아니라 "지금 노트가 그려진 자리 - 아직 남은 낙하 거리"로 잰다.
    /// 앵커 기준점으로 계산하면 판정선이 실제보다 화면 아래쪽(캔버스 y -435, 실제 약 -180)으로 잡혀
    /// 노트가 통째로 안 보였다(2026-10-11 실게임). 경계는 매 프레임 다시 계산하고, 계산에 실패하면 가리지 않는다.
    ///
    /// 페이드 인/아웃(서서히 드러나기/사라지기)은 같은 마스크의 softness로 만든다. UI/Default 셰이더는
    /// 클립 경계에서 안쪽으로 softness/2 거리까지 알파를 0→1로 올리므로, 페이드 구간 길이의 2배를 softness로 준다.
    /// 서든/히든과 페이드 설정을 경계 위치로 합치는 규칙은 LaneCoverBand에 있다.
    /// </summary>
    [HarmonyPatch]
    public static partial class LaneCoverHook
    {
        private sealed class CoverState
        {
            public RectTransform Root;
            public RectTransform ShortNote;
            public RectMask2D Mask;
            public Vector4 LastPadding;
            public int LastSoftness;
        }

        private readonly struct ClipResult
        {
            public readonly Vector4 Padding;
            public readonly int Softness;

            public ClipResult(Vector4 padding, int softness)
            {
                Padding = padding;
                Softness = softness;
            }
        }

        // 가리지 않는 쪽에 주는 패딩. 음수 패딩은 클립 영역을 바깥으로 넓힌다.
        private const float Unbounded = 100000f;
        private static readonly Vector4 NoClip = new Vector4(-Unbounded, -Unbounded, -Unbounded, -Unbounded);

        private static bool _reflectResolved;
        private static AccessTools.FieldRef<RG_NoteObject, RectTransform> _shortNoteRef;
        // RectMask2D가 패딩을 적용하는 캔버스(비공개 프로퍼티). 이 캔버스 좌표계로 계산해야 Unity와 어긋나지 않는다.
        private static Func<RectMask2D, Canvas> _maskCanvas;

        private static bool EnsureReflection()
        {
            if (!_reflectResolved)
            {
                _reflectResolved = true;
                _shortNoteRef = SafeReflect.FieldRef<RG_NoteObject, RectTransform>("shortNote");
                _maskCanvas = SafeReflect.MethodDelegate<Func<RectMask2D, Canvas>>(
                    AccessTools.PropertyGetter(typeof(RectMask2D), "Canvas"));
            }
            return _shortNoteRef != null && _maskCanvas != null;
        }

        private static readonly Dictionary<int, CoverState> States = new Dictionary<int, CoverState>();

        private static float _loggedJudgeY = float.NaN;
        private static int _moveLogCount;
        private static bool _loggedFailure;
        private static bool _dumpedHierarchy;

        // 디버그 오버레이용: 마지막으로 계산한 판정선/경계의 월드 좌표와 그 캔버스.
        private static bool _hasDebug;
        private static Vector3 _debugJudge, _debugAnchorJudge, _debugNear, _debugFar, _debugNearFade, _debugFarFade;
        private static bool _debugHasNear, _debugHasFar, _debugHasNearFade, _debugHasFarFade;
        private static Canvas _debugCanvas;

        // softness 상한(캔버스 단위). 소실점 근처에서 서서히 구간이 터무니없이 길게 잡혀도 int로 안전하게 넣기 위함.
        private const float MaxSoftness = 20000f;

        public static void Reset()
        {
            States.Clear();
            LaneCache.Clear();
            _loggedJudgeY = float.NaN;
            _moveLogCount = 0;
            _loggedFailure = false;
            _dumpedHierarchy = false;
            _hasDebug = false;
            _debugCanvas = null;
        }

        private static bool Enabled => SaveCustomKeyConfig.LaneCover.Enabled;

        [HarmonyPatch(typeof(NoteGenerator), "Generate")]
        [HarmonyPostfix]
        private static void GeneratePostfix(RG_NoteObject __result)
        {
            if (__result == null || !Enabled)
                return;

            try
            {
                if (!EnsureReflection())
                {
                    LogFailureOnce("노트 내부 필드 또는 RectMask2D.Canvas를 찾지 못해 가림을 적용하지 않습니다.");
                    return;
                }

                var root = __result.transform as RectTransform;
                var shortNote = _shortNoteRef(__result);
                if (root == null || shortNote == null)
                    return;

                if (!_dumpedHierarchy && SaveCustomKeyConfig.LaneCoverDebug)
                {
                    _dumpedHierarchy = true;
                    DumpHierarchy(root, shortNote);
                }

                AttachCoverState(__result, root, shortNote);
            }
            catch (Exception ex)
            {
                LogFailureOnce($"가림 준비 오류: {ex.GetType().Name}: {ex.Message}");
            }
        }

        private static void AttachCoverState(RG_NoteObject note, RectTransform root, RectTransform shortNote)
        {
            // 마스크를 달기 전에 루트 사각형부터 늘린다. 못 늘리면 마스크를 달지 않는다
            // (작은 사각형에 마스크를 달면 Unity가 노트를 통째로 컬링해서 안 보이게 된다).
            if (!TryExpandRootRect(root, out string reason))
            {
                LogFailureOnce($"노트 구조가 예상과 달라 가림을 적용하지 않습니다: {reason}");
                return;
            }

            var mask = note.GetComponent<RectMask2D>();
            if (mask == null)
                mask = note.gameObject.AddComponent<RectMask2D>();

            var state = new CoverState { Root = root, ShortNote = shortNote, Mask = mask, LastPadding = new Vector4(float.NaN, 0f, 0f, 0f), LastSoftness = -1 };
            States[note.GetInstanceID()] = state;
            Apply(state);
        }

        // 노트 위치가 갱신될 때마다 경계도 다시 맞춘다.
        [HarmonyPatch(typeof(RG_NoteObject), "CalculatePosition")]
        [HarmonyPostfix]
        private static void CalculatePositionPostfix(RG_NoteObject __instance)
        {
            if (__instance == null || !Enabled || !States.TryGetValue(__instance.GetInstanceID(), out var state))
                return;

            try
            {
                Apply(state);
            }
            catch (Exception ex)
            {
                LogFailureOnce($"가림 갱신 오류: {ex.GetType().Name}: {ex.Message}");
            }
        }

        private static void Apply(CoverState state)
        {
            if (state == null || state.Root == null || state.ShortNote == null || state.Mask == null)
                return;

            Vector4 padding;
            int softness;
            if (TryComputeClip(state, out var clip))
            {
                padding = clip.Padding;
                softness = clip.Softness;
            }
            else
            {
                padding = NoClip;
                softness = Mathf.RoundToInt(SaveCustomKeyConfig.LaneCoverSoftness);
            }

            // padding을 넣을 때마다 자식들의 클리핑이 다시 계산되므로 실제로 바뀐 경우에만 넣는다.
            if (float.IsNaN(state.LastPadding.x) || (padding - state.LastPadding).sqrMagnitude > 0.25f)
            {
                state.Mask.padding = padding;
                state.LastPadding = padding;
            }

            if (softness != state.LastSoftness)
            {
                state.Mask.softness = new Vector2Int(0, softness);
                state.LastSoftness = softness;
            }
        }

        /// <summary>보이는 띠에 해당하는 RectMask2D 패딩과 흐림 폭. 계산할 수 없으면 false(= 가리지 않음).</summary>
        private static bool TryComputeClip(CoverState state, out ClipResult clip)
        {
            clip = default;
            if (_maskCanvas == null)
                return false;

            RectTransform shortNote = state.ShortNote;
            var space = shortNote.parent as RectTransform;
            Canvas maskCanvas = _maskCanvas(state.Mask);
            if (space == null || maskCanvas == null)
                return false;

            Transform canvasSpace = maskCanvas.transform;
            Canvas rootCanvas = maskCanvas.rootCanvas;
            if (rootCanvas == null)
                return false;
            Camera cam = rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : rootCanvas.worldCamera;

            // CalculatePosition은 shortNote.anchoredPosition.y = (Timing - curTime) * 속도로 둔다.
            // 그러니 "지금 노트 그림의 중심 - 아직 남은 낙하 거리"가 노트가 맞는 자리(판정선)다.
            Vector3 upWorld = space.TransformVector(Vector3.up);
            Vector3 headWorld = shortNote.TransformPoint(shortNote.rect.center);
            Vector3 judgeWorld = headWorld - upWorld * shortNote.anchoredPosition.y;

            var band = SaveCustomKeyConfig.LaneCover;
            if (!TryGetLaneDistances(state.Root, cam, judgeWorld, upWorld, band, out var lane))
                return false;

            return TryBuildClipResult(state.Mask, maskCanvas, canvasSpace, cam, space, shortNote, judgeWorld, upWorld, headWorld, band, lane, out clip);
        }

        private static bool TryBuildClipResult(
            RectMask2D mask,
            Canvas maskCanvas,
            Transform canvasSpace,
            Camera cam,
            RectTransform space,
            RectTransform shortNote,
            Vector3 judgeWorld,
            Vector3 upWorld,
            Vector3 headWorld,
            LaneCoverBand band,
            LaneDistances lane,
            out ClipResult clip)
        {
            clip = default;

            // 여기부터는 RectMask2D가 실제로 쓰는 캔버스·사각형 기준(Clipping.FindCullAndClipWorldRect와 같은 계산).
            // 경계마다 흐림 폭: 페이드 구간이 있으면 그 길이의 2배(셰이더는 softness/2 안쪽에서 알파 1), 없으면 LaneCoverSoftness.
            var hidden = new CoverEdge(canvasSpace, band.HasNear, band.NearFades, judgeWorld + upWorld * lane.Near, judgeWorld + upWorld * lane.NearOpaque);
            var sudden = new CoverEdge(canvasSpace, band.HasFar, band.FarFades, judgeWorld + upWorld * lane.Far, judgeWorld + upWorld * lane.FarOpaque);
            bool upward = canvasSpace.InverseTransformVector(upWorld).y > 0f;
            CoverEdge lower = upward ? hidden : sudden;
            CoverEdge upper = upward ? sudden : hidden;
            Rect maskRect = mask.canvasRect;

            // RectMask2D는 클립 띠가 자기 사각형과 겹치지 않으면 자식을 전부 컬링한다. 그럴 바엔 가리지 않는다.
            float clipBottom = lower.Present ? lower.Y : maskRect.yMin - Unbounded;
            float clipTop = upper.Present ? upper.Y : maskRect.yMax + Unbounded;
            if (clipTop <= maskRect.yMin || clipBottom >= maskRect.yMax || clipTop <= clipBottom)
            {
                LogFailureOnce($"보이는 띠({clipBottom:0.#} ~ {clipTop:0.#})가 노트 사각형({maskRect.yMin:0.#} ~ {maskRect.yMax:0.#})과 겹치지 않아 가리지 않습니다.");
                return false;
            }

            RecordDebug(maskCanvas, judgeWorld, space, shortNote, hidden, sudden);
            LogJudgeLine(cam, lane.JudgeScreenY, band, hidden, sudden, shortNote);

            float softness = ComputeSoftness(canvasSpace, headWorld, hidden, sudden);
            clip = new ClipResult(
                new Vector4(
                    -Unbounded,
                    lower.Present ? lower.Y - maskRect.yMin : -Unbounded,
                    -Unbounded,
                    upper.Present ? maskRect.yMax - upper.Y : -Unbounded),
                Mathf.RoundToInt(Mathf.Clamp(softness, 0f, MaxSoftness)));
            return true;
        }

        private static float ComputeSoftness(Transform canvasSpace, Vector3 headWorld, in CoverEdge hidden, in CoverEdge sudden)
        {
            // softness는 위아래 경계에 똑같이 걸려서 경계마다 따로 줄 수 없다. 마스크는 노트마다 따로 있으니
            // 노트 머리가 가까운 쪽 경계의 폭을 쓴다. 머리는 한 번에 한 경계 근처에만 있으므로 머리가 드러나고 사라지는 건
            // 정확하다. 두 경계에 동시에 걸칠 만큼 긴 홀드 몸통만 먼 쪽 경계의 흐림 폭이 달라질 수 있다.
            if (!sudden.Present)
                return hidden.Softness(canvasSpace);
            if (!hidden.Present)
                return sudden.Softness(canvasSpace);

            float headY = canvasSpace.InverseTransformPoint(headWorld).y;
            return (Mathf.Abs(headY - hidden.Y) <= Mathf.Abs(headY - sudden.Y) ? hidden : sudden).Softness(canvasSpace);
        }

        /// <summary>보이는 띠의 한쪽 경계(판정선 쪽 = 히든·페이드 아웃, 화면 끝 쪽 = 서든·페이드 인).</summary>
        private readonly struct CoverEdge
        {
            public readonly bool Present;       // 이쪽을 가리는가
            public readonly bool Fades;         // 서서히 가리는가
            public readonly Vector3 World;      // 완전히 안 보이기 시작하는 곳
            public readonly Vector3 FadeWorld;  // 완전히 보이기 시작하는 곳(Fades일 때만 뜻이 있다)
            public readonly float Y;            // World의 캔버스 y

            public CoverEdge(Transform canvasSpace, bool present, bool fades, Vector3 world, Vector3 fadeWorld)
            {
                Present = present;
                Fades = fades;
                World = world;
                FadeWorld = fadeWorld;
                Y = canvasSpace.InverseTransformPoint(world).y;
            }

            public float Softness(Transform canvasSpace) => Fades
                ? 2f * Mathf.Abs(canvasSpace.InverseTransformPoint(FadeWorld).y - Y)
                : SaveCustomKeyConfig.LaneCoverSoftness;
        }

        private readonly struct LaneDistances
        {
            public readonly int Frame;
            public readonly float Near;        // 판정선 쪽 경계(히든 / 페이드 아웃 끝)
            public readonly float Far;         // 화면 끝 쪽 경계(서든 / 페이드 인 시작)
            public readonly float NearOpaque;  // 페이드 아웃이 시작되는 곳(여기부터 위로는 완전히 보임)
            public readonly float FarOpaque;   // 페이드 인이 끝나는 곳(여기부터 아래로는 완전히 보임)
            public readonly float JudgeScreenY;

            public LaneDistances(int frame, float near, float far, float nearOpaque, float farOpaque, float judgeScreenY)
            {
                Frame = frame;
                Near = near;
                Far = far;
                NearOpaque = nearOpaque;
                FarOpaque = farOpaque;
                JudgeScreenY = judgeScreenY;
            }
        }

        // 레인을 따라 이만큼(로컬 단위) 가도 화면 끝에 안 닿으면 소실점에 수렴하는 것으로 본다.
        private const float MaxLaneDistance = 100000f;
        private static readonly Dictionary<int, LaneDistances> LaneCache = new Dictionary<int, LaneDistances>();

        /// <summary>
        /// 판정선에서 레인을 따라 몇 로컬 단위를 가야 화면에서 band의 각 위치(경계·페이드 끝)가 되는지.
        /// 기어가 원근 카메라 앞 깊숙이(Gear Layer z = 1256) 그려지므로 캔버스 좌표가 아니라 카메라로 투영한
        /// 실제 화면 픽셀로 비율을 잰다. 판정선 ~ 화면 끝(노트가 오는 쪽)이 100%다.
        /// 같은 레인의 노트는 판정선을 공유하므로 레인(노트 루트의 부모)마다 프레임당 한 번만 계산한다.
        /// </summary>
        private static bool TryGetLaneDistances(RectTransform root, Camera cam, Vector3 judgeWorld, Vector3 upWorld,
            LaneCoverBand band, out LaneDistances lane)
        {
            int key = root.parent != null ? root.parent.GetInstanceID() : root.GetInstanceID();
            if (LaneCache.TryGetValue(key, out lane) && lane.Frame == Time.frameCount)
                return true;

            Vector2 judge = RectTransformUtility.WorldToScreenPoint(cam, judgeWorld);
            Vector2 probe = RectTransformUtility.WorldToScreenPoint(cam, judgeWorld + upWorld * 10f) - judge;
            if (float.IsNaN(judge.y) || float.IsInfinity(judge.y) || float.IsNaN(probe.y) || float.IsInfinity(probe.y) ||
                Mathf.Abs(probe.y) <= Mathf.Abs(probe.x) || judge.y < 0f || judge.y > Screen.height)
            {
                LogFailureOnce($"판정선을 화면에서 찾지 못해 가리지 않습니다 (판정선 화면 {judge}, 진행 방향 {probe}).");
                return false;
            }

            float sign = Mathf.Sign(probe.y);
            float edge = sign > 0f ? Screen.height : 0f;
            float farthest = ScreenY(cam, judgeWorld, upWorld, MaxLaneDistance);
            if ((farthest - edge) * sign < 0f)
                edge = farthest;
            float span = edge - judge.y;
            if (Mathf.Abs(span) < 1f || float.IsNaN(span) || float.IsInfinity(span))
                return false;

            lane = new LaneDistances(
                Time.frameCount,
                FindDistance(cam, judgeWorld, upWorld, judge.y + span * (band.NearEdge / 100f), sign),
                FindDistance(cam, judgeWorld, upWorld, judge.y + span * (band.FarEdge / 100f), sign),
                band.NearFades ? FindDistance(cam, judgeWorld, upWorld, judge.y + span * (band.NearOpaque / 100f), sign) : 0f,
                band.FarFades ? FindDistance(cam, judgeWorld, upWorld, judge.y + span * (band.FarOpaque / 100f), sign) : 0f,
                Screen.height - judge.y);
            LaneCache[key] = lane;
            return true;
        }

        private static float ScreenY(Camera cam, Vector3 origin, Vector3 direction, float distance)
        {
            return RectTransformUtility.WorldToScreenPoint(cam, origin + direction * distance).y;
        }

        // 화면 y가 target이 되는 레인 위 거리. 레인을 따라가면 화면 y가 한 방향으로만 변하므로 이분 탐색한다.
        private static float FindDistance(Camera cam, Vector3 origin, Vector3 direction, float target, float sign)
        {
            float lo = 0f;
            float hi = 1f;
            while ((ScreenY(cam, origin, direction, hi) - target) * sign < 0f && hi < MaxLaneDistance)
                hi *= 2f;

            for (int i = 0; i < 30; i++)
            {
                float mid = (lo + hi) * 0.5f;
                if ((ScreenY(cam, origin, direction, mid) - target) * sign < 0f)
                    lo = mid;
                else
                    hi = mid;
            }
            return (lo + hi) * 0.5f;
        }

        // 노트 루트 사각형의 세로 길이(로컬 단위). 레인 전체보다 충분히 길면 된다.
        private const float ExpandedHeight = 20000f;

        /// <summary>
        /// RectMask2D.PerformClipping은 클립 띠가 마스크 오브젝트 자신의 사각형과 겹치지 않으면 자식을 전부 컬링한다.
        /// 노트 루트의 사각형은 레인 바닥의 작은 점이라 그대로 두면 노트가 통째로 사라진다(2026-10-11 "블라인드").
        /// 그래서 루트 사각형을 세로로 크게 늘리되, 피벗을 함께 옮겨 자식들의 앵커 기준점(= 높이 × (앵커 - 피벗))이
        /// 그대로 유지되게 한다. 자식 위치·크기와 루트 자신의 위치는 변하지 않는다.
        /// </summary>
        private static bool TryExpandRootRect(RectTransform root, out string reason)
        {
            reason = null;
            if (root == null)
            {
                reason = "노트 루트 RectTransform이 없음";
                return false;
            }
            if (Mathf.Abs(root.anchorMin.y - root.anchorMax.y) > 0.0001f)
            {
                // 세로로 늘어나는 앵커면 피벗을 옮길 때 루트 자체가 움직인다.
                reason = $"노트 루트 앵커가 세로로 늘어남 ({root.anchorMin.y}~{root.anchorMax.y})";
                return false;
            }

            var graphic = root.GetComponent<Graphic>();
            if (graphic != null && graphic.enabled)
            {
                // 루트 자신이 그림을 그리면 사각형을 늘리는 순간 그 그림도 커진다.
                reason = $"노트 루트에 그림 컴포넌트가 있음 ({graphic.GetType().Name})";
                return false;
            }

            if (!TryFindUniformChildAnchorY(root, out float anchorY, out reason))
                return false;

            float oldHeight = root.rect.height;
            if (oldHeight >= ExpandedHeight)
                return true;

            float newPivotY = anchorY - oldHeight / ExpandedHeight * (anchorY - root.pivot.y);
            root.pivot = new Vector2(root.pivot.x, newPivotY);
            root.sizeDelta = new Vector2(root.sizeDelta.x, root.sizeDelta.y + (ExpandedHeight - oldHeight));
            return true;
        }

        private static bool TryFindUniformChildAnchorY(RectTransform root, out float anchorY, out string reason)
        {
            anchorY = float.NaN;
            reason = null;
            foreach (Transform child in root)
            {
                if (!(child is RectTransform rt))
                    continue;
                if (Mathf.Abs(rt.anchorMin.y - rt.anchorMax.y) > 0.0001f)
                {
                    reason = $"{rt.name}의 앵커가 세로로 늘어남";
                    return false;
                }
                if (float.IsNaN(anchorY))
                    anchorY = rt.anchorMin.y;
                else if (Mathf.Abs(anchorY - rt.anchorMin.y) > 0.0001f)
                {
                    reason = $"자식마다 세로 앵커가 다름 ({anchorY} / {rt.name} {rt.anchorMin.y})";
                    return false;
                }
            }

            if (float.IsNaN(anchorY))
            {
                reason = "노트 루트에 자식이 없음";
                return false;
            }
            return true;
        }
    }
}
