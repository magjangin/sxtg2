using System;
using HarmonyLib;
using MelonLoader;
using GameSetting;
using RhythmGame;
using UnityEngine;
using UnityEngine.Video;
using sxtg2.Features;
using sxtg2.Helpers.Track;
using sxtg2.Hooks.Audio;
using sxtg2.Loaders;
using sxtg2.Models;
using sxtg2.Processors;

namespace sxtg2.Hooks
{
    [HarmonyPatch(typeof(ManagerPlay))]
    public static class ManagerPlayHook
    {
        [HarmonyPatch("FetchBMSToModules")]
        [HarmonyPrefix]
        private static void FetchBMSToModulesPrefix(
            ManagerPlay __instance,
            SXGTData _bms,
            TrackData ___playTrack,
            VideoPlayer ___bgaPlayer,
            GameObject ___defaultBGAcanvas)
        {
            CustomPlayState.IsCustomTrackPlay = ___playTrack is CustomTrackData;
            if (!(___playTrack is CustomTrackData customTrack))
                return;

            TryInjectCustomChart(_bms, customTrack);
            TryReplaceCustomMedia(__instance, customTrack, ___bgaPlayer, ___defaultBGAcanvas);
        }

        private static void TryInjectCustomChart(SXGTData bms, CustomTrackData customTrack)
        {
            try
            {
                var chart = BmsParser.ParseBmsFileWithStatistics(customTrack.BmsPath);
                if (chart?.Notes == null || chart.Notes.Count == 0)
                {
                    MelonLogger.Warning(
                        $"[ManagerPlayHook] 차트를 읽지 못해 원본 패턴을 유지합니다: {customTrack.BmsPath}");
                }
                else
                {
                    CustomChartInjector.SetParsedChart(chart);
                    CustomChartInjector.InjectBmsNotesToLaneData(bms);
                }
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"[ManagerPlayHook] 커스텀 차트 주입 실패: {ex}");
            }
        }

        private static void TryReplaceCustomMedia(
            ManagerPlay manager,
            CustomTrackData customTrack,
            VideoPlayer bgaPlayer,
            GameObject defaultBgaCanvas)
        {
            try
            {
                BGMPlayerHook.ResetReplacementFlag();
                if (manager != null)
                    BGMPlayerHook.ReplacePlaySceneBGM(manager.bgm, customTrack.AlbumFolder);

                BGAPlayerHook.ResetReplacementFlag();
                var userData = UserAccountModule.Instance != null ? UserAccountModule.Instance.userData : null;
                if (userData != null &&
                    userData.bgaMode == BGAMode.ON &&
                    BGAPlayerHook.ReplacePlaySceneBGA(bgaPlayer, customTrack.AlbumFolder))
                {
                    if (bgaPlayer != null && bgaPlayer.gameObject != null)
                        bgaPlayer.gameObject.SetActive(true);
                    if (defaultBgaCanvas != null)
                        defaultBgaCanvas.SetActive(false);
                }
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"[ManagerPlayHook] 커스텀 미디어 교체 실패: {ex}");
            }
        }

        [HarmonyPatch("FetchBMSToModules")]
        [HarmonyPostfix]
        private static void FetchBMSToModulesPostfix()
        {
            JudgmentBar.RefreshJudgeRange();
        }

        [HarmonyPatch("CheckBGMStart")]
        [HarmonyPrefix]
        private static bool CheckBGMStartPrefix(TrackData ___playTrack)
        {
            return !(___playTrack is CustomTrackData) || !BGMPlayerHook.IsLoading();
        }
    }

    [HarmonyPatch(typeof(TrackData))]
    public static class TrackDataMediaHook
    {
        [HarmonyPatch(nameof(TrackData.GetJacketSprite), new Type[] { })]
        [HarmonyPrefix]
        private static bool GetJacketSpritePrefix(TrackData __instance, ref Sprite __result)
        {
            return TryUseCustomJacket(__instance, ref __result);
        }

        [HarmonyPatch(nameof(TrackData.GetThumbSprite))]
        [HarmonyPrefix]
        private static bool GetThumbSpritePrefix(TrackData __instance, ref Sprite __result)
        {
            return TryUseCustomJacket(__instance, ref __result);
        }

        [HarmonyPatch(nameof(TrackData.GetAudioClip), new Type[] { })]
        [HarmonyPrefix]
        private static bool GetAudioClipPrefix(TrackData __instance, ref AudioClip __result)
        {
            if (!(__instance is CustomTrackData customTrack) || customTrack.ResourceDonor == null)
                return true;

            __result = customTrack.ResourceDonor.GetAudioClip();
            return false;
        }

        [HarmonyPatch(nameof(TrackData.GetLoadingAnimation))]
        [HarmonyPrefix]
        private static bool GetLoadingAnimationPrefix(TrackData __instance, ref VideoClip __result)
        {
            if (!(__instance is CustomTrackData customTrack) || customTrack.ResourceDonor == null)
                return true;

            __result = customTrack.ResourceDonor.GetLoadingAnimation();
            return false;
        }

        [HarmonyPatch(nameof(TrackData.GetSixtarPatternDirectory), new[] { typeof(ELevels), typeof(EPlayStyle), typeof(bool) })]
        [HarmonyPrefix]
        private static bool GetPatternDirectoryPrefix(
            TrackData __instance,
            ELevels lv,
            EPlayStyle ps,
            bool willUseSXGT,
            ref string __result)
        {
            if (!(__instance is CustomTrackData customTrack) || customTrack.ResourceDonor == null)
                return true;

            __result = customTrack.ResourceDonor.GetSixtarPatternDirectory(lv, ps, willUseSXGT);
            return false;
        }

        [HarmonyPatch(nameof(TrackData.GetSixtarPatternDirectory), new[] { typeof(string), typeof(bool) })]
        [HarmonyPrefix]
        private static bool GetPatternDirectoryByLevelPrefix(
            TrackData __instance,
            string lv,
            bool willUseSXGT,
            ref string __result)
        {
            if (!(__instance is CustomTrackData customTrack) || customTrack.ResourceDonor == null)
                return true;

            __result = customTrack.ResourceDonor.GetSixtarPatternDirectory(lv, willUseSXGT);
            return false;
        }

        private static bool TryUseCustomJacket(TrackData track, ref Sprite result)
        {
            if (!(track is CustomTrackData customTrack))
                return true;

            // 곡 선택 화면은 커서가 움직일 때마다 자켓을 다시 묻는다. 없는 자켓을 매번 디스크에서 찾고
            // 경고를 찍지 않도록, 한 번 찾아본 결과(없음 포함)를 트랙에 기억한다.
            // 단, 찾아 둔 자켓이 캐시 정리로 파괴됐으면(참조는 남고 Unity 객체만 사라짐) 기본 자켓으로 굳지 않게 다시 읽는다.
            bool destroyed = !ReferenceEquals(customTrack.CustomJacket, null) && customTrack.CustomJacket == null;
            if (destroyed || (customTrack.CustomJacket == null && !customTrack.JacketLookupDone))
            {
                customTrack.JacketLookupDone = true;
                customTrack.CustomJacket = ThumbnailLoader.LoadThumbnail(
                    customTrack.ID,
                    customTrack.AlbumFolder);

                if (customTrack.CustomJacket == null)
                {
                    MelonLogger.Warning(
                        $"[TrackDataMediaHook] 커스텀 자켓을 찾지 못해 기본 자켓을 사용합니다: {customTrack.DisplayName}");
                }
            }

            if (customTrack.CustomJacket == null)
                return true;

            result = customTrack.CustomJacket;
            return false;
        }
    }
}
