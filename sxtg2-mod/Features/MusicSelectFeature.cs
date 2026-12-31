using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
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

            string gamePath = Path.GetDirectoryName(Application.dataPath);
            string hwaFolder = Path.Combine(gamePath, "hwa");
            if (!Directory.Exists(hwaFolder))
            {
                return;
            }

            TrackData donor = trackDatas[0];
            int addedCount = 0;

            foreach (string albumFolder in EnumerateAlbumFolders(hwaFolder))
            {
                // 폴더 하나가 접근 거부·경로 오류로 실패해도 나머지 앨범은 계속 추가한다.
                try
                {
                    string bmsPath = FindFirstBms(albumFolder);
                    if (string.IsNullOrEmpty(bmsPath))
                        continue;

                    var trackInfo = TrackInfoParser.ParseTrackInfo(
                        albumFolder,
                        Path.GetFileNameWithoutExtension(bmsPath));

                    trackDatas.Add(CreateCustomTrack(donor, trackInfo, albumFolder, bmsPath));
                    addedCount++;
                }
                catch (Exception ex)
                {
                    MelonLogger.Warning(
                        $"{LogPrefix} 앨범 추가 실패 ({Path.GetFileName(albumFolder)}): {ex.Message}");
                }
            }

            MelonLogger.Msg($"{LogPrefix} 커스텀 트랙 {addedCount}개 추가 완료");
        }

        private static IEnumerable<string> EnumerateAlbumFolders(string hwaFolder)
        {
            var folders = new List<string>();
            if (FindFirstBms(hwaFolder) != null)
                folders.Add(hwaFolder);

            folders.AddRange(Directory
                .GetDirectories(hwaFolder)
                .OrderBy(path => path, StringComparer.OrdinalIgnoreCase));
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
                ID = BuildStableCustomId(bmsPath),
                DisplayName = title,
                AlphabetName = title,
                Composer = composer,
                ComposerEN = composer,
                visibilityOnList = true,
                BGAOffset = 0f,
                Level = BuildLevelArray(trackInfo.Difficulties, donor.Level),
                Level_LITE = BuildLevelArray(trackInfo.Difficulties, donor.Level_LITE),
                artistInfoDic = donor.artistInfoDic != null
                    ? new Dictionary<string, string>(donor.artistInfoDic)
                    : new Dictionary<string, string>()
            };
        }

        private static string BuildStableCustomId(string path)
        {
            const ulong offsetBasis = 14695981039346656037UL;
            const ulong prime = 1099511628211UL;
            ulong hash = offsetBasis;

            string albumName = Path.GetFileName(Path.GetDirectoryName(path) ?? string.Empty) ?? string.Empty;
            string stablePath = albumName + "/" + Path.GetFileName(path);
            foreach (char character in stablePath.ToUpperInvariant())
            {
                hash ^= character;
                hash *= prime;
            }

            return $"CUSTOM_{hash:X16}";
        }

        private static string[] BuildLevelArray(List<int> difficulties, string[] fallback)
        {
            var levels = new string[4];
            bool hasCustomLevels = difficulties != null && difficulties.Count > 0;

            for (int i = 0; i < levels.Length; i++)
            {
                int value = hasCustomLevels
                    ? difficulties[Math.Min(i, difficulties.Count - 1)]
                    : TrackInfoParser.UnreadableLevel;
                if (value >= 0)
                {
                    levels[i] = value.ToString("D2", CultureInfo.InvariantCulture);
                }
                else if (fallback != null && i < fallback.Length && !string.IsNullOrEmpty(fallback[i]))
                {
                    levels[i] = fallback[i];
                }
                else
                {
                    levels[i] = "00";
                }
            }

            return levels;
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

        private static void CancelActivePreviewRequest()
        {
            var req = _activePreviewRequest;
            _activePreviewRequest = null;
            if (req == null)
                return;

            try { req.Abort(); } catch { }
            try { req.Dispose(); } catch { }
        }

        private static void ReleaseLoadedPreviewClip(AudioSource previewSource = null)
        {
            if (_loadedPreviewClip == null)
                return;

            if (previewSource != null && previewSource.clip == _loadedPreviewClip)
            {
                if (previewSource.isPlaying)
                    previewSource.Stop();
                previewSource.clip = null;
            }

            UnityEngine.Object.Destroy(_loadedPreviewClip);
            _loadedPreviewClip = null;
        }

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
                if (__instance != null)
                {
                    StopCoroutine(__instance, ref ___previewCoroutine);
                    StopCoroutine(__instance, ref ___previewStopperCoroutine);
                }
                if (___previewSource != null)
                    ___previewSource.Stop();
                if (___bgmSource != null)
                    ___bgmSource.Stop();

                string previewFile = BgmFileResolver.FindPreviewForAlbum(customTrack.AlbumFolder);
                if (string.IsNullOrEmpty(previewFile))
                {
                    ReleaseLoadedPreviewClip(___previewSource);
                    RestoreMenuBgm(___bgmSource);
                    MelonLogger.Warning(
                        $"[ManagerMusicSelectHook] 프리뷰 파일을 찾지 못했습니다: {customTrack.DisplayName}");
                    return false;
                }

                if (__instance == null)
                {
                    RestoreMenuBgm(___bgmSource);
                    return false;
                }

                ___previewCoroutine = __instance.StartCoroutine(LoadAndPlayPreview(
                    ___previewSource,
                    ___bgmSource,
                    previewFile,
                    requestVersion));
            }
            catch (Exception ex)
            {
                RestoreMenuBgm(___bgmSource);
                MelonLogger.Error($"[ManagerMusicSelectHook] 프리뷰 교체 실패: {ex}");
            }

            return false;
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
            UnityWebRequest created = CreatePreviewRequest(filePath);
            if (created == null)
            {
                // 요청을 못 만들면 PlayPreviewPrefix가 이미 멈춘 메뉴 BGM이 무음으로 남으므로 되살린다.
                RestoreMenuBgm(bgmSource);
                yield break;
            }

            AudioClip clip;
            _activePreviewRequest = created;
            try
            {
                yield return created.SendWebRequest();

                if (requestVersion != _previewRequestVersion)
                    yield break;

                if (created.result != UnityWebRequest.Result.Success)
                {
                    MelonLogger.Warning(
                        $"[ManagerMusicSelectHook] 프리뷰 로드 실패: {created.error}");
                    RestoreMenuBgm(bgmSource);
                    yield break;
                }

                clip = DownloadHandlerAudioClip.GetContent(created);
                if (clip == null)
                {
                    RestoreMenuBgm(bgmSource);
                    yield break;
                }
            }
            finally
            {
                if (ReferenceEquals(_activePreviewRequest, created))
                    _activePreviewRequest = null;
                try { created.Dispose(); } catch { }
            }

            if (previewSource == null)
            {
                UnityEngine.Object.Destroy(clip);
                RestoreMenuBgm(bgmSource);
                yield break;
            }

            PlayPreviewClip(previewSource, clip, filePath);

            if (clip.length > 0f && !float.IsNaN(clip.length) && !float.IsInfinity(clip.length))
                yield return new WaitForSeconds(clip.length);

            if (requestVersion == _previewRequestVersion)
            {
                if (previewSource != null)
                    previewSource.Stop();
                RestoreMenuBgm(bgmSource);
            }
        }

        private static UnityWebRequest CreatePreviewRequest(string filePath)
        {
            UnityWebRequest created = null;
            try
            {
                string url = ConfigValueParser.ToFileUri(Path.GetFullPath(filePath));
                created = UnityWebRequestMultimedia.GetAudioClip(url, BGMPlayerHook.GetAudioType(Path.GetExtension(filePath)));
                if (created.downloadHandler is DownloadHandlerAudioClip handler)
                {
                    handler.streamAudio =
                        Path.GetExtension(filePath).Equals(".wav", StringComparison.OrdinalIgnoreCase) ||
                        new FileInfo(filePath).Length > 5 * 1024 * 1024;
                }
                return created;
            }
            catch (Exception ex)
            {
                try { created?.Dispose(); } catch { }
                MelonLogger.Warning($"[ManagerMusicSelectHook] 프리뷰 요청 생성 실패: {ex.Message}");
                return null;
            }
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
            if (bgmSource == null)
                return;

            bgmSource.volume = Util.GetBGMVolume();
            if (!bgmSource.isPlaying)
                bgmSource.Play();
        }
    }
}
