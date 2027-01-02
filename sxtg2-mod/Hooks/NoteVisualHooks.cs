using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using MelonLoader;
using RhythmGame;
using RhythmGame.Play;
using UnityEngine;
using UnityEngine.UI;
using sxtg2.Helpers;
using sxtg2.Helpers.UI;
using sxtg2.Loaders;

namespace sxtg2.Hooks
{
    [HarmonyPatch(typeof(NoteGenerator))]
    public static class NoteSpriteHook
    {
        private static bool _isInitialized = false;
        private static bool _fieldsResolved;
        private static AccessTools.FieldRef<RG_NoteObject, RectTransform> _shortNoteRef;
        private static AccessTools.FieldRef<RG_NoteObject, RectTransform> _tailNoteRef;
        private static AccessTools.FieldRef<RG_NoteObject, RectTransform> _holdTextureRef;

        private static void EnsureFields()
        {
            if (_fieldsResolved)
                return;
            _fieldsResolved = true;
            _shortNoteRef = SafeReflect.FieldRef<RG_NoteObject, RectTransform>("shortNote");
            _tailNoteRef = SafeReflect.FieldRef<RG_NoteObject, RectTransform>("tailNote");
            _holdTextureRef = SafeReflect.FieldRef<RG_NoteObject, RectTransform>("holdTexture");
        }

        public static void Initialize()
        {
            if (_isInitialized)
            {
                return;
            }

            CustomNoteSpriteLoader.Initialize();
            MelonLogger.Msg("[NoteSpriteHook] Initialize() - SafePatcher 수동 패치 대상");
            _isInitialized = true;
        }

        [HarmonyPatch("Generate")]
        [HarmonyPostfix]
        private static void GeneratePostfix(RG_NoteObject __result)
        {
            try
            {
                // 꺼져 있으면 렌더러 복구(SetNativeSize)까지 건너뛰어 원본과 완전히 같게 둔다.
                if (__result == null || !SaveCustomKeyConfig.EnableCustomNotes)
                    return;

                ApplyCustomSkin(__result);
            }
            catch (Exception ex)
            {
                // 노트마다 불리는 경로라, 게임 업데이트로 필드가 바뀌면 같은 경고가 노트 수만큼 쌓인다. 한 번만 남긴다.
                ModLog.WarningOnChange("notesprite-generate", "[NoteSpriteHook] Generate 후처리 오류", ex);
            }
        }

        /// <summary>노트 하나에 CustomNotes 스프라이트를 입힌다. 플레이 노트와 인벤토리 미리보기 노트가 같이 쓴다.</summary>
        internal static void ApplyCustomSkin(RG_NoteObject note)
        {
            var noteObject = note.gameObject;
            if (noteObject == null)
                return;

            ApplyCustomSprites(note, noteObject);
            NoteRendererRecovery.RecoverNoteRenderer(noteObject);
        }

        private static void ApplyCustomSprites(RG_NoteObject noteInstance, GameObject noteObject)
        {
            EnsureFields();
            string noteType = CustomNoteSpriteLoader.ExtractNoteType(noteObject.name);
            if (ModLog.Level == ModLogLevel.Verbose)
                ModLog.Verbose($"[NoteSpriteHook] 노트 생성: name={noteObject.name}, 추출된 타입={(string.IsNullOrEmpty(noteType) ? "(없음)" : noteType)}");

            if (_shortNoteRef != null)
                ApplyToTarget(_shortNoteRef(noteInstance), CustomNoteSpriteLoader.GetCustomSpriteForNote(noteType));
            if (_tailNoteRef != null)
                ApplyToTarget(_tailNoteRef(noteInstance), CustomNoteSpriteLoader.GetTailNoteSprite(noteType));
            if (_holdTextureRef != null)
                ApplyToTarget(_holdTextureRef(noteInstance), CustomNoteSpriteLoader.GetHoldTextureSprite(noteType));
        }

        private static void ApplyToTarget(RectTransform target, Sprite sprite)
        {
            if (sprite == null || target == null)
                return;

            var image = target.GetComponent<Image>();
            if (image != null)
            {
                image.sprite = sprite;
            }
        }
    }

    /// <summary>
    /// 노트가 눈송이처럼 좌우로 흔들리며 내려오게 하는 순수 시각 효과.
    /// 판정은 노트의 화면 위치가 아니라 시간(Note.timing)만 보므로 정확도에는 영향이 없다.
    /// </summary>
    [HarmonyPatch(typeof(RG_NoteObject))]
    public static class NoteSwayHook
    {
        private sealed class SwayState
        {
            public RectTransform Root;
            public float BaseX;
            public float Phase;
        }

        private static readonly Dictionary<int, SwayState> States = new Dictionary<int, SwayState>();

        public static void Reset()
        {
            States.Clear();
        }

        /// <summary>
        /// CalculatePosition은 자식(shortNote/holdMask/tailNote)의 y만 세팅하고 루트는 건드리지 않는다.
        /// 그래서 루트를 통째로 밀면 헤드·몸통·꼬리가 한 덩어리로 움직이고, 홀드 몸통과
        /// holdTexture의 상대 위치도 그대로 유지된다(마스크만 옮기면 무늬가 반대로 밀려 보인다).
        /// </summary>
        [HarmonyPatch("CalculatePosition")]
        [HarmonyPostfix]
        private static void CalculatePositionPostfix(RG_NoteObject __instance, float __0)
        {
            if (__instance == null || !SaveCustomKeyConfig.EnableNoteSway || float.IsNaN(__0) || float.IsInfinity(__0))
                return;

            try
            {
                var state = GetOrCreateState(__instance);
                if (state == null || state.Root == null)
                    return;

                float amplitude = SaveCustomKeyConfig.NoteSwayAmplitude;
                if (SaveCustomKeyConfig.NoteSwayDamping && SaveCustomKeyConfig.NoteSwayDampingTime > 0.0001f)
                {
                    // 판정선에 가까워질수록 진폭을 0으로 수렴시켜 칠 때는 제자리에 있게 한다.
                    float remaining = __instance.Timing - __0;
                    amplitude *= Mathf.Clamp01(remaining / SaveCustomKeyConfig.NoteSwayDampingTime);
                }

                if (amplitude <= 0f)
                {
                    var current = state.Root.anchoredPosition;
                    if (current.x != state.BaseX)
                        state.Root.anchoredPosition = new Vector2(state.BaseX, current.y);
                    return;
                }

                float angle = __0 * SaveCustomKeyConfig.NoteSwaySpeed * 2f * Mathf.PI + state.Phase;
                float offset = amplitude * Mathf.Sin(angle);
                if (float.IsNaN(offset) || float.IsInfinity(offset))
                    return;

                var pos = state.Root.anchoredPosition;
                state.Root.anchoredPosition = new Vector2(state.BaseX + offset, pos.y);
            }
            catch (Exception ex)
            {
                ModLog.WarningOnChange("note-sway", "[NoteSway] 흔들림 계산 오류", ex);
            }
        }

        private static SwayState GetOrCreateState(RG_NoteObject note)
        {
            int id = note.GetInstanceID();
            if (States.TryGetValue(id, out var state))
                return state;

            var root = note.GetComponent<RectTransform>();
            if (root == null)
                return null;

            state = new SwayState
            {
                Root = root,
                BaseX = root.anchoredPosition.x,
                // Timing을 시드로 삼아 노트마다 위상을 흩뿌린다. 결정론적이라 리트라이해도 궤적이 같다.
                Phase = Mathf.Repeat(note.Timing * 12.9898f, 2f * Mathf.PI)
            };
            States[id] = state;
            return state;
        }
    }

    /// <summary>
    /// [챌린지] 노트마다 낙하 속도 배율을 다르게 준다.
    /// 원본은 모든 노트가 같은 noteSpeed를 쓰므로 순서가 절대 뒤집히지 않지만, 배율을 노트별로
    /// 흩뿌리면 노트끼리 서로 추월한다. 읽기 난이도를 올리는 것이 목적인 기능이다.
    /// 판정은 Note.timing만 보므로 정확도 자체에는 영향이 없다.
    /// </summary>
    [HarmonyPatch]
    public static class NoteSpeedChaosHook
    {
        private static bool _fieldsResolved;
        private static bool _notePreGenerateTimeResolved;
        private static FieldInfo _notePreGenerateTimeField;
        private static AccessTools.FieldRef<RG_NoteObject, RectTransform> _shortNoteRef;
        private static AccessTools.FieldRef<RG_NoteObject, RectTransform> _holdMaskRef;
        private static AccessTools.FieldRef<RG_NoteObject, RectTransform> _holdTextureRef;
        private static AccessTools.FieldRef<RG_NoteObject, RectTransform> _tailNoteRef;
        private static AccessTools.FieldRef<RG_NoteObject, float> _holdTextureYOffsetRef;

        private static readonly Dictionary<int, float> Multipliers = new Dictionary<int, float>();

        private static bool EnsureFields()
        {
            if (!_fieldsResolved)
            {
                _fieldsResolved = true;
                _shortNoteRef = SafeReflect.FieldRef<RG_NoteObject, RectTransform>("shortNote");
                _holdMaskRef = SafeReflect.FieldRef<RG_NoteObject, RectTransform>("holdMask");
                _holdTextureRef = SafeReflect.FieldRef<RG_NoteObject, RectTransform>("holdTexture");
                _tailNoteRef = SafeReflect.FieldRef<RG_NoteObject, RectTransform>("tailNote");
                _holdTextureYOffsetRef = SafeReflect.FieldRef<RG_NoteObject, float>("holdTextureYOffset");
            }
            return _shortNoteRef != null;
        }

        public static void Reset()
        {
            Multipliers.Clear();
        }

        /// <summary>
        /// 원본이 계산해 둔 y를 배율만큼 늘린다. 홀드는 헤드·길이에 같은 배율을 걸어야
        /// 몸통이 늘어난 만큼 꼬리도 따라간다.
        /// </summary>
        [HarmonyPatch(typeof(RG_NoteObject), "CalculatePosition")]
        [HarmonyPostfix]
        private static void CalculatePositionPostfix(RG_NoteObject __instance)
        {
            if (__instance == null || !SaveCustomKeyConfig.EnableNoteSpeedChaos)
                return;

            try
            {
                if (!EnsureFields())
                    return;

                float multiplier = GetMultiplier(__instance);
                if (float.IsNaN(multiplier) || float.IsInfinity(multiplier) || Mathf.Approximately(multiplier, 1f))
                    return;

                var head = _shortNoteRef(__instance);
                if (head == null)
                    return;

                float headY = head.anchoredPosition.y * multiplier;
                if (float.IsNaN(headY) || float.IsInfinity(headY))
                    return;
                head.anchoredPosition = new Vector2(head.anchoredPosition.x, headY);

                if (__instance.Duration != 0f)
                    ApplyHoldMultiplier(__instance, headY, multiplier);
            }
            catch (Exception ex)
            {
                ModLog.WarningOnChange("note-speed-chaos", "[NoteSpeedChaos] 속도 배율 계산 오류", ex);
            }
        }

        private static void ApplyHoldMultiplier(RG_NoteObject note, float headY, float multiplier)
        {
            if (_holdMaskRef == null)
                return;

            var mask = _holdMaskRef(note);
            if (mask == null)
                return;

            // 원본이 방금 세팅한 sizeDelta.y가 (꼬리y - 헤드y)라서 길이만 배율을 걸면 된다.
            float length = mask.sizeDelta.y * multiplier;
            float maskCenterY = headY + length / 2f;
            float tailY = headY + length;
            if (float.IsNaN(length) || float.IsInfinity(length) ||
                float.IsNaN(maskCenterY) || float.IsInfinity(maskCenterY) ||
                float.IsNaN(tailY) || float.IsInfinity(tailY))
                return;
            mask.sizeDelta = new Vector2(mask.sizeDelta.x, length);
            mask.anchoredPosition = new Vector2(mask.anchoredPosition.x, maskCenterY);

            var texture = _holdTextureRef != null ? _holdTextureRef(note) : null;
            if (texture != null && _holdTextureYOffsetRef != null)
            {
                // 마스크를 옮겼으면 무늬가 반대로 밀리지 않도록 원본과 같은 상쇄를 다시 건다.
                texture.anchoredPosition = new Vector2(
                    texture.anchoredPosition.x,
                    mask.anchoredPosition.y * -1f + _holdTextureYOffsetRef(note));
            }

            var tail = _tailNoteRef != null ? _tailNoteRef(note) : null;
            if (tail != null)
                tail.anchoredPosition = new Vector2(tail.anchoredPosition.x, tailY);
        }

        /// <summary>
        /// 느린 노트는 생성 시점에 이미 화면 안쪽에 있어야 해서 그대로 두면 허공에서 튀어나온다.
        /// NoteGenerator는 속도와 무관하게 고정 3초 전에 노트를 만들므로, 가장 느린 배율만큼
        /// 선행 생성 시간을 늘려준다.
        /// </summary>
        [HarmonyPatch(typeof(NoteGenerator), "Start")]
        [HarmonyPostfix]
        private static void NoteGeneratorStartPostfix(NoteGenerator __instance)
        {
            if (__instance == null || !SaveCustomKeyConfig.EnableNoteSpeedChaos)
                return;

            float slowest = SaveCustomKeyConfig.NoteSpeedChaosMin;
            if (slowest <= 0f || slowest >= 1f)
                return;

            try
            {
                if (!_notePreGenerateTimeResolved)
                {
                    _notePreGenerateTimeResolved = true;
                    _notePreGenerateTimeField = AccessTools.Field(typeof(NoteGenerator), "notePreGenerateTime");
                }

                var field = _notePreGenerateTimeField;
                if (field == null || field.FieldType != typeof(float) || field.IsLiteral || field.IsInitOnly)
                {
                    // 게임 업데이트로 이름·형식이 바뀌면 (float) 캐스트나 SetValue가 터지므로 미리 거른다.
                    MelonLogger.Warning("[NoteSpeedChaos] NoteGenerator.notePreGenerateTime(float)을 찾지 못했거나 수정할 수 없어 선행 생성 시간을 늘리지 않습니다.");
                    return;
                }

                float current = (float)field.GetValue(__instance);
                if (current <= 0f || float.IsNaN(current) || float.IsInfinity(current))
                    return;
                float extended = current / slowest;
                field.SetValue(__instance, extended);
                ModLog.Msg($"[NoteSpeedChaos] 노트 선행 생성 시간을 {current:0.##}초 → {extended:0.##}초로 늘렸습니다 (최저 배율 {slowest:0.##}).");
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"[NoteSpeedChaos] 선행 생성 시간 조정 실패: {ex.Message}");
            }
        }

        private static float GetMultiplier(RG_NoteObject note)
        {
            int id = note.GetInstanceID();
            if (Multipliers.TryGetValue(id, out float cached))
                return cached;

            // 레인별 모드에서는 같은 레인(같은 NoteGroup 부모)의 노트가 같은 배율을 받는다.
            float seed;
            if (SaveCustomKeyConfig.NoteSpeedChaosPerLane)
                seed = note.transform != null && note.transform.parent != null ? note.transform.parent.GetInstanceID() % 1000 : 0f;
            else
                seed = note.Timing;

            float random = Mathf.Abs(Mathf.Sin(seed * 12.9898f) * 43758.5453f);
            random -= Mathf.Floor(random);

            float multiplier = Mathf.Lerp(
                SaveCustomKeyConfig.NoteSpeedChaosMin,
                SaveCustomKeyConfig.NoteSpeedChaosMax,
                random);

            Multipliers[id] = multiplier;
            return multiplier;
        }
    }
}
