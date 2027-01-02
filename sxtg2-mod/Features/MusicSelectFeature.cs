using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using MelonLoader;
using RhythmGame.MusicSelect;
using UnityEngine;
using UnityEngine.Networking;
using sxtg2.Helpers;
using sxtg2.Helpers.Track;
using sxtg2.Hooks.Audio;
using sxtg2.Loaders;
using sxtg2.Models;

namespace sxtg2.Features
{
    public static class TrackDataAnalyzer
    {
        private const string LogPrefix = "[TrackDataAnalyzer]";
        private static readonly string[] BmsPatterns = { "*.bms", "*.bme", "*.bml" };

        public static void InjectCustomTracks(List<TrackData> trackDatas)
        {
            if (trackDatas == null || trackDatas.Count == 0)
            {
                MelonLogger.Warning($"{LogPrefix} 복제할 원본 TrackData가 없습니다.");
                return;
            }

            if (trackDatas.Any(track => track is CustomTrackData))
            {
                return;
            }

            string hwaFolder = ResolveHwaFolder();
            if (hwaFolder == null)
                return;

            TrackData donor = trackDatas.FirstOrDefault(track => track != null);
            if (donor == null)
            {
                MelonLogger.Warning($"{LogPrefix} 복제할 유효한 원본 TrackData가 없습니다.");
                return;
            }

            int addedCount = 0;
            foreach (string albumFolder in EnumerateAlbumFolders(hwaFolder))
            {
                if (TryAddAlbumTrack(donor, albumFolder, trackDatas))
                    addedCount++;
            }

            MelonLogger.Msg($"{LogPrefix} 커스텀 트랙 {addedCount}개 추가 완료");
        }

        private static string ResolveHwaFolder()
        {
            string hwaFolder = GamePaths.GetSubFolder("hwa");
            return !string.IsNullOrEmpty(hwaFolder) && Directory.Exists(hwaFolder) ? hwaFolder : null;
        }

        private static bool TryAddAlbumTrack(TrackData donor, string albumFolder, List<TrackData> trackDatas)
        {
            // 폴더 하나가 접근 거부·경로 오류로 실패해도 나머지 앨범은 계속 추가한다.
            try
            {
                string bmsPath = FindFirstBms(albumFolder);
                if (string.IsNullOrEmpty(bmsPath))
                    return false;

                var trackInfo = TrackInfoParser.ParseTrackInfo(
                    albumFolder,
                    Path.GetFileNameWithoutExtension(bmsPath));

                trackDatas.Add(CreateCustomTrack(donor, trackInfo, albumFolder, bmsPath));
                return true;
            }
            catch (Exception ex)
            {
                MelonLogger.Warning(
                    $"{LogPrefix} 앨범 추가 실패 ({Path.GetFileName(albumFolder)}): {ex.Message}");
                return false;
            }
        }

        private static bool IsIgnoredAlbumDirectory(string path)
        {
            return CustomTrackRules.IsIgnoredAlbumDirectoryName(Path.GetFileName(path));
        }

        private static IEnumerable<string> EnumerateAlbumFolders(string hwaFolder)
        {
            var folders = new List<string>();
            if (FindFirstBms(hwaFolder) != null)
                folders.Add(hwaFolder);

            folders.AddRange(Directory
                .GetDirectories(hwaFolder)
                .Where(path => !IsIgnoredAlbumDirectory(path))
                .OrderBy(path => SharedFile.Compose(path), StringComparer.OrdinalIgnoreCase));
            return folders;
        }

        private static string FindFirstBms(string folder)
        {
            foreach (string pattern in BmsPatterns)
            {
                string match = SharedFile.ListSongFiles(folder, pattern).FirstOrDefault();
                if (match != null)
                    return match;
            }

            return null;
        }

        private static CustomTrackData CreateCustomTrack(
            TrackData donor,
            TrackInfoParser.TrackInfo trackInfo,
            string albumFolder,
            string bmsPath)
        {
            string title = !string.IsNullOrEmpty(trackInfo.Title)
                ? trackInfo.Title
                : "커스텀 차트";
            string composer = !string.IsNullOrEmpty(trackInfo.Artist)
                ? trackInfo.Artist
                : donor.Composer;

            return new CustomTrackData(donor, albumFolder, bmsPath)
            {
                ID = CustomTrackRules.BuildStableCustomId(bmsPath),
                DisplayName = title,
                AlphabetName = title,
                Composer = composer,
                ComposerEN = composer,
                visibilityOnList = true,
                BGAOffset = 0f,
                Level = CustomTrackRules.BuildLevelArray(trackInfo.Difficulties, donor.Level),
                Level_LITE = CustomTrackRules.BuildLevelArray(trackInfo.Difficulties, donor.Level_LITE),
                artistInfoDic = donor.artistInfoDic != null
                    ? new Dictionary<string, string>(donor.artistInfoDic, donor.artistInfoDic.Comparer)
                    : new Dictionary<string, string>(StringComparer.Ordinal)
            };
        }
    }

    [HarmonyPatch(typeof(ManagerMusicSelect))]
    public static class ManagerMusicSelectHook
    {
        private static int _previewRequestVersion;
        private static AudioClip _loadedPreviewClip;
        // StopCoroutine은 코루틴 안 using/finally를 실행하지 않으므로, 빠른 곡 이동 시
        // 진행 중인 UnityWebRequest를 직접 Dispose해 네이티브 누수를 막는다.
        private static UnityWebRequest _activePreviewRequest;

        private static void CancelActivePreviewRequest() =>
            BGMPlayerHook.CancelAndDisposeRequest(ref _activePreviewRequest);

        private static void ReleaseLoadedPreviewClip(AudioSource previewSource = null) =>
            BGMPlayerHook.ReleaseClip(ref _loadedPreviewClip, previewSource);

        [HarmonyPatch("Awake")]
        [HarmonyPostfix]
        private static void AwakePostfix(ManagerMusicSelect __instance)
        {
            // 중복 ManagerMusicSelect 인스턴스가 Awake에서 즉시 Destroy될 때는 기존 상태를 건드리지 않는다.
            if (__instance == null || (ManagerMusicSelect.Instance != null && ManagerMusicSelect.Instance != __instance))
                return;

            // 곡 선택 화면으로 돌아왔으면 직전 커스텀 플레이는 끝났다. 다음 공식 곡 결과는 정상 저장돼야 한다.
            CustomPlayState.IsCustomTrackPlay = false;
            _previewRequestVersion++;
            CancelActivePreviewRequest();
            ReleaseLoadedPreviewClip();

            try
            {
                ThumbnailLoader.TrimCache();
                TrackDataAnalyzer.InjectCustomTracks(__instance.trackDatas);
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"[ManagerMusicSelectHook] 커스텀 트랙 주입 실패: {ex}");
            }
        }

        [HarmonyPatch("PlayPreview")]
        [HarmonyPrefix]
        private static bool PlayPreviewPrefix(
            ManagerMusicSelect __instance,
            TrackData t,
            AudioSource ___bgmSource,
            AudioSource ___previewSource,
            ref Coroutine ___previewCoroutine,
            ref Coroutine ___previewStopperCoroutine)
        {
            int requestVersion = ++_previewRequestVersion;
            CancelActivePreviewRequest();
            if (!(t is CustomTrackData customTrack))
            {
                ReleaseLoadedPreviewClip(___previewSource);
                return true;
            }

            try
            {
                StopCurrentPlayback(
                    __instance,
                    ___bgmSource,
                    ___previewSource,
                    ref ___previewCoroutine,
                    ref ___previewStopperCoroutine);

                if (!TryStartCustomPreview(
                        __instance,
                        customTrack,
                        ___previewSource,
                        ___bgmSource,
                        requestVersion,
                        ref ___previewCoroutine))
                {
                    RestoreMenuBgm(___bgmSource);
                }
            }
            catch (Exception ex)
            {
                RestoreMenuBgm(___bgmSource);
                MelonLogger.Error($"[ManagerMusicSelectHook] 프리뷰 교체 실패: {ex}");
            }

            return false;
        }

        private static void StopCurrentPlayback(
            ManagerMusicSelect manager,
            AudioSource bgmSource,
            AudioSource previewSource,
            ref Coroutine previewCoroutine,
            ref Coroutine previewStopperCoroutine)
        {
            if (manager != null)
            {
                StopCoroutine(manager, ref previewCoroutine);
                StopCoroutine(manager, ref previewStopperCoroutine);
            }
            if (previewSource != null)
                previewSource.Stop();
            if (bgmSource != null)
                bgmSource.Stop();
        }

        private static bool TryStartCustomPreview(
            ManagerMusicSelect manager,
            CustomTrackData customTrack,
            AudioSource previewSource,
            AudioSource bgmSource,
            int requestVersion,
            ref Coroutine previewCoroutine)
        {
            string previewFile = BgmFileResolver.FindPreviewForAlbum(customTrack.AlbumFolder);
            if (string.IsNullOrEmpty(previewFile))
            {
                ReleaseLoadedPreviewClip(previewSource);
                MelonLogger.Warning(
                    $"[ManagerMusicSelectHook] 프리뷰 파일을 찾지 못했습니다: {customTrack.DisplayName}");
                return false;
            }

            if (manager == null)
                return false;

            previewCoroutine = manager.StartCoroutine(LoadAndPlayPreview(
                previewSource,
                bgmSource,
                previewFile,
                requestVersion));
            return true;
        }

        private static void StopCoroutine(
            ManagerMusicSelect manager,
            ref Coroutine coroutine)
        {
            if (coroutine == null)
                return;

            manager.StopCoroutine(coroutine);
            coroutine = null;
        }

        private static IEnumerator LoadAndPlayPreview(
            AudioSource previewSource,
            AudioSource bgmSource,
            string filePath,
            int requestVersion)
        {
            AudioClip clip = null;
            yield return FetchPreviewClip(filePath, requestVersion, loaded => clip = loaded);

            if (requestVersion != _previewRequestVersion)
            {
                if (clip != null)
                    UnityEngine.Object.Destroy(clip);
                yield break;
            }

            if (clip == null)
            {
                RestoreMenuBgm(bgmSource);
                yield break;
            }

            if (previewSource == null || previewSource.gameObject == null)
            {
                UnityEngine.Object.Destroy(clip);
                RestoreMenuBgm(bgmSource);
                yield break;
            }

            PlayPreviewClip(previewSource, clip, filePath);
            yield return WaitAndStopPreview(previewSource, bgmSource, clip.length, requestVersion);
        }

        private static IEnumerator FetchPreviewClip(
            string filePath,
            int requestVersion,
            Action<AudioClip> onLoaded)
        {
            UnityWebRequest created = BGMPlayerHook.CreateAudioRequest(filePath, "[ManagerMusicSelectHook] 프리뷰");
            if (created == null)
                yield break;

            _activePreviewRequest = created;
            try
            {
                yield return created.SendWebRequest();

                if (requestVersion != _previewRequestVersion)
                    yield break;

                if (created.result != UnityWebRequest.Result.Success)
                {
                    MelonLogger.Warning($"[ManagerMusicSelectHook] 프리뷰 로드 실패: {created.error}");
                    yield break;
                }

                onLoaded(DownloadHandlerAudioClip.GetContent(created));
            }
            finally
            {
                if (ReferenceEquals(_activePreviewRequest, created))
                    _activePreviewRequest = null;
                BGMPlayerHook.DisposeQuietly(created);
            }
        }

        private static IEnumerator WaitAndStopPreview(
            AudioSource previewSource,
            AudioSource bgmSource,
            float clipLength,
            int requestVersion)
        {
            if (clipLength > 0f && !float.IsNaN(clipLength) && !float.IsInfinity(clipLength))
                yield return new WaitForSeconds(clipLength);

            if (requestVersion != _previewRequestVersion)
                yield break;

            if (previewSource != null && previewSource.gameObject != null)
                previewSource.Stop();
            RestoreMenuBgm(bgmSource);
        }

        private static void PlayPreviewClip(AudioSource previewSource, AudioClip clip, string filePath)
        {
            ReleaseLoadedPreviewClip(previewSource);
            _loadedPreviewClip = clip;
            previewSource.clip = clip;
            previewSource.volume = Util.GetGameplayVolume();
            previewSource.Play();
            MelonLogger.Msg(
                $"[ManagerMusicSelectHook] 프리뷰 재생: {Path.GetFileName(filePath)}");
        }

        private static void RestoreMenuBgm(AudioSource bgmSource)
        {
            if (bgmSource == null || bgmSource.gameObject == null)
                return;

            bgmSource.volume = Util.GetBGMVolume();
            if (!bgmSource.isPlaying)
                bgmSource.Play();
        }
    }
}
