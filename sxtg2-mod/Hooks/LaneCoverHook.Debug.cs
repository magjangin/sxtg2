using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using MelonLoader;
using GameSetting;
using RhythmGame;
using RhythmGame.Play;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using sxtg2.Features;
using sxtg2.Helpers;
using sxtg2.Helpers.Track;
using sxtg2.Helpers.UI;
using sxtg2.Hooks.Audio;
using sxtg2.Loaders;
using sxtg2.Models;
using sxtg2.Processors;

namespace sxtg2.Hooks
{
    public static partial class LaneCoverHook
    {
        private static void RecordDebug(Canvas canvas, Vector3 judgeWorld, RectTransform space, RectTransform shortNote,
            Vector3 nearWorld, Vector3 farWorld, Vector3 nearFadeWorld, Vector3 farFadeWorld,
            bool hasNear, bool hasFar, bool hasNearFade, bool hasFarFade)
        {
            if (!SaveCustomKeyConfig.LaneCoverDebug)
                return;

            Rect spaceRect = space.rect;
            float anchorY = spaceRect.yMin + spaceRect.height * Mathf.Lerp(shortNote.anchorMin.y, shortNote.anchorMax.y, shortNote.pivot.y);
            _debugCanvas = canvas;
            _debugJudge = judgeWorld;
            _debugAnchorJudge = space.TransformPoint(new Vector3(0f, anchorY, 0f));
            _debugNear = nearWorld;
            _debugFar = farWorld;
            _debugNearFade = nearFadeWorld;
            _debugFarFade = farFadeWorld;
            _debugHasNear = hasNear;
            _debugHasFar = hasFar;
            _debugHasNearFade = hasNearFade;
            _debugHasFarFade = hasFarFade;
            _hasDebug = true;
        }

        /// <summary>
        /// LaneCoverDebug=1이면 계산한 판정선(빨강)·옛 앵커 기준 판정선(노랑)·가림 경계(하늘색)·서서히 구간 끝(연두)을
        /// 화면에 가로선으로 그린다. 스크린샷 한 장으로 계산이 실제 판정선과 맞는지 확인하기 위한 것.
        /// </summary>
        public static void DrawDebug()
        {
            if (!SaveCustomKeyConfig.LaneCoverDebug || !_hasDebug || _debugCanvas == null)
                return;

            try
            {
                if (_whiteTex == null)
                {
                    _whiteTex = new Texture2D(1, 1);
                    _whiteTex.SetPixel(0, 0, Color.white);
                    _whiteTex.Apply();
                }

                Canvas root = _debugCanvas.rootCanvas;
                if (root == null)
                    return;

                Camera cam = root.renderMode == RenderMode.ScreenSpaceOverlay ? null : root.worldCamera;
                DrawLine(cam, _debugJudge, new Color(1f, 0.15f, 0.15f, 0.95f), "판정선(계산)");
                DrawLine(cam, _debugAnchorJudge, new Color(1f, 0.9f, 0.1f, 0.95f), "판정선(앵커, 옛 계산)");
                var edgeColor = new Color(0.2f, 0.9f, 1f, 0.95f);
                var fadeColor = new Color(0.55f, 1f, 0.35f, 0.95f);
                if (_debugHasNear)
                    DrawLine(cam, _debugNear, edgeColor, "아래 가림 경계(히든 / 페이드 아웃 끝)");
                if (_debugHasFar)
                    DrawLine(cam, _debugFar, edgeColor, "위 가림 경계(서든 / 페이드 인 시작)");
                if (_debugHasNearFade)
                    DrawLine(cam, _debugNearFade, fadeColor, "페이드 아웃 시작");
                if (_debugHasFarFade)
                    DrawLine(cam, _debugFarFade, fadeColor, "페이드 인 끝");
            }
            catch (Exception ex)
            {
                ModLog.WarningOnChange("lanecover-debug-draw", $"[LaneCover] 디버그 선 그리기 오류: {ex.Message}");
            }
        }

        private static void DrawLine(Camera cam, Vector3 world, Color color, string label)
        {
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(cam, world);
            float y = Screen.height - screen.y;
            GUI.color = color;
            GUI.DrawTexture(new Rect(0f, y - 1f, Screen.width, 3f), _whiteTex);
            GUI.Label(new Rect(8f, y - 20f, 400f, 20f), $"{label}  (화면 y {y:0})");
            GUI.color = Color.white;
        }

        // 처음 적용할 때와, 판정선이 눈에 띄게 움직였을 때만 남긴다(씬마다 움직임 로그는 4줄까지). 좌표는 화면 위에서부터의 픽셀.
        private static void LogJudgeLine(Camera cam, float judgeScreenY, LaneCoverBand cover, Vector3 nearWorld, Vector3 farWorld,
            Vector3 nearFadeWorld, Vector3 farFadeWorld, RectTransform shortNote)
        {
            if (!float.IsNaN(_loggedJudgeY) && (Mathf.Abs(judgeScreenY - _loggedJudgeY) < 20f || _moveLogCount >= 4))
                return;

            float ScreenTopY(Vector3 world) => Screen.height - RectTransformUtility.WorldToScreenPoint(cam, world).y;
            string band = $"아래 경계 y {ScreenTopY(nearWorld):0}, 위 경계 y {ScreenTopY(farWorld):0}";
            if (cover.NearFades)
                band += $", 페이드 아웃 시작 y {ScreenTopY(nearFadeWorld):0}";
            if (cover.FarFades)
                band += $", 페이드 인 끝 y {ScreenTopY(farFadeWorld):0}";
            if (float.IsNaN(_loggedJudgeY))
            {
                ModLog.Msg($"[LaneCover] 서든 {SaveCustomKeyConfig.SuddenPercent:0.#}% / 히든 {SaveCustomKeyConfig.HiddenPercent:0.#}% / " +
                    $"페이드 인 {(SaveCustomKeyConfig.EnableFadeIn ? "켜짐" : "꺼짐")} / 페이드 아웃 {(SaveCustomKeyConfig.EnableFadeOut ? "켜짐" : "꺼짐")} 적용: {cover} " +
                    $"(화면 {Screen.width}x{Screen.height}, 판정선 y {judgeScreenY:0}, {band}, " +
                    $"노트 셰이더 {shortNote.GetComponent<Image>()?.materialForRendering?.shader?.name ?? "(없음)"})");
            }
            else
            {
                _moveLogCount++;
                ModLog.Msg($"[LaneCover] 판정선이 움직임: 화면 y {_loggedJudgeY:0} → {judgeScreenY:0} ({band})");
            }
            _loggedJudgeY = judgeScreenY;
        }

        // 첫 노트의 shortNote부터 루트 캔버스까지 배치 정보를 한 번 남긴다(좌표 문제 진단용).
        private static void DumpHierarchy(RectTransform root, RectTransform shortNote)
        {
            try
            {
                ModLog.Msg($"[LaneCover] 진단: 화면 {Screen.width}x{Screen.height}, shortNote.anchoredPosition {shortNote.anchoredPosition}, shortNote 그림 중심(로컬) {shortNote.rect.center}");
                foreach (Transform child in root)
                {
                    if (child is RectTransform c)
                        ModLog.Msg($"[LaneCover]   루트 자식 {c.name}: anchor {c.anchorMin}~{c.anchorMax}, pivot {c.pivot}, rect {c.rect}, active {c.gameObject.activeSelf}");
                }

                Transform t = shortNote;
                for (int depth = 0; t != null && depth < 14; depth++, t = t.parent)
                {
                    string info = $"{new string(' ', depth * 2)}- {t.name}: localPos {t.localPosition}, scale {t.localScale}";
                    if (t is RectTransform rt)
                        info += $", rect {rt.rect}, anchor {rt.anchorMin}~{rt.anchorMax}, pivot {rt.pivot}";
                    var canvas = t.GetComponent<Canvas>();
                    if (canvas != null)
                    {
                        info += $", [Canvas {canvas.renderMode}, scaleFactor {canvas.scaleFactor}, camera {(canvas.worldCamera != null ? canvas.worldCamera.name : "없음")}" +
                            $"{(canvas.worldCamera != null && canvas.worldCamera.targetTexture != null ? " → RenderTexture" : "")}]";
                    }
                    if (t.GetComponent<RectMask2D>() != null)
                        info += ", [RectMask2D]";
                    if (t.GetComponent<Mask>() != null)
                        info += ", [Mask]";
                    ModLog.Msg($"[LaneCover]   {info}");
                    if (canvas != null && canvas.isRootCanvas)
                        break;
                }
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"[LaneCover] 진단 로그 실패: {ex.Message}");
            }
        }

        private static void LogFailureOnce(string message)
        {
            if (_loggedFailure)
                return;
            _loggedFailure = true;
            MelonLogger.Warning($"[LaneCover] {message}");
        }
    }
}
