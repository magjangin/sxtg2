using System;
using System.Collections;
using System.IO;
using MelonLoader;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.Video;
using sxtg2.Helpers;

namespace sxtg2.Hooks.Audio
{
    internal static class BgaFileResolver
    {
        public static string FindForAlbum(string albumFolder)
        {
            try
            {
                var albumFile = FindFirstMp4(albumFolder);
                if (!string.IsNullOrEmpty(albumFile))
                {
                    MelonLogger.Msg($"[BGAPlayerHook] 앨범 폴더에서 BGA 파일 발견: {Path.GetFileName(albumFile)}");
                    return albumFile;
                }

                return null;
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"[BGAPlayerHook] BGA 파일 검색 실패: {ex.Message}");
                return null;
            }
        }

        private static string FindFirstMp4(string folder)
        {
            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
            {
                return null;
            }

            var files = SharedFile.ListSongFiles(folder, "*.mp4");
            return files.Length > 0 ? files[0] : null;
        }
    }

    internal static class BgmFileResolver
    {
        private static readonly string[] AudioPatterns = { "*.ogg", "*.mp3", "*.wav" };
        private static readonly string[] AudioExtensions = { ".ogg", ".mp3", ".wav" };

        public static string FindForAlbum(string albumFolder)
        {
            try
            {
                var albumFile = FindNamedAudioFile(albumFolder, "music")
                    ?? FindFirstAudioFile(albumFolder);
                if (!string.IsNullOrEmpty(albumFile))
                {
                    MelonLogger.Msg($"[BGMPlayerHook] 앨범 폴더에서 BGM 파일 발견: {Path.GetFileName(albumFile)}");
                    return albumFile;
                }

                return null;
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"[BGMPlayerHook] BGM 파일 검색 실패: {ex.Message}");
                return null;
            }
        }

        public static string FindPreviewForAlbum(string albumFolder)
        {
            return FindNamedAudioFile(albumFolder, "demo")
                ?? FindNamedAudioFile(albumFolder, "music")
                ?? FindFirstAudioFile(albumFolder);
        }

        private static string FindNamedAudioFile(string folder, string baseName)
        {
            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
                return null;

            foreach (string extension in AudioExtensions)
            {
                string path = Path.Combine(folder, baseName + extension);
                if (File.Exists(path))
                    return path;
            }

            return null;
        }

        private static string FindFirstAudioFile(string folder)
        {
            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
            {
                return null;
            }

            foreach (var pattern in AudioPatterns)
            {
                var files = SharedFile.ListSongFiles(folder, pattern);
                if (files.Length > 0)
                    return files[0];
            }

            return null;
        }
    }

    public static class BGABGMSyncHook
    {
        private static float _lastSyncCheckTime = 0f;

        public static void CheckAndSync()
        {
            try
            {
                var videoPlayer = BGAPlayerHook.GetCurrentVideoPlayer();
                if (videoPlayer == null)
                    return;

                var bgmAudioSource = BGMPlayerHook.GetCurrentAudioSource();
                if (bgmAudioSource == null)
                    return;

                if (bgmAudioSource.isPlaying)
                {
                    SyncPlayingVideo(videoPlayer, bgmAudioSource.time);
                }
                else
                {
                    if (videoPlayer.isPlaying)
                    {
                        videoPlayer.Pause();
                        ModLog.Verbose("[BGABGMSyncHook] BGM 일시정지 감지 -> BGA 일시정지");
                    }
                }
            }
            catch (Exception ex)
            {
                ModLog.WarningOnChange("bga-sync", "[BGABGMSyncHook] 동기화 체크 실패", ex);
            }
        }

        private const float SyncCheckIntervalSeconds = 0.1f;
        private const float HardResyncThresholdSeconds = 0.5f;

        private static void SyncPlayingVideo(VideoPlayer videoPlayer, double bgmNow)
        {
            if (!videoPlayer.isPrepared)
                return;

            double videoLength = videoPlayer.length;
            bool videoLooping = videoPlayer.isLooping;

            // 루프가 아닌 영상이 BGM보다 짧아 이미 끝났으면 그대로 둔다. 예전에는 끝난 영상을 "멈춤"으로 보고
            // 곡 끝까지 매 프레임 time·Play()를 다시 불러 재시작·탐색을 두드렸다(v1.6.6).
            if (BgaSyncMath.IsPastEnd(bgmNow, videoLength, videoLooping))
            {
                if (videoPlayer.canSetPlaybackSpeed && Mathf.Abs(videoPlayer.playbackSpeed - 1.0f) > 0.001f)
                    videoPlayer.playbackSpeed = 1.0f;
                return;
            }

            double expectedTime = BgaSyncMath.ExpectedVideoTime(bgmNow, videoLength, videoLooping);
            ResumeVideoIfNeeded(videoPlayer, expectedTime);

            if (Time.time - _lastSyncCheckTime < SyncCheckIntervalSeconds)
                return;
            _lastSyncCheckTime = Time.time;

            var bgaTime = (float)videoPlayer.time;
            var bgmTime = (float)bgmNow;
            if (bgaTime <= 0 || bgmTime <= 0)
                return;

            // 루프 영상은 BGM 시간을 길이로 나눈 나머지와 비교한다(한 바퀴마다 하드 탐색하지 않게).
            var timeDifference = (float)BgaSyncMath.Difference(bgaTime, expectedTime, videoLength, videoLooping);
            var absDifference = Mathf.Abs(timeDifference);

            if (absDifference > HardResyncThresholdSeconds)
            {
                videoPlayer.time = expectedTime;
                if (videoPlayer.canSetPlaybackSpeed)
                    videoPlayer.playbackSpeed = 1.0f;
                if (ModLog.Level == ModLogLevel.Verbose)
                    ModLog.Verbose($"[BGABGMSyncHook] 하드 재동기화: BGA {bgaTime:F3} -> {expectedTime:F3} (BGM {bgmTime:F3}, 차이 {timeDifference:F3})");
            }
            else
            {
                AdjustPlaybackSpeed(videoPlayer, timeDifference, absDifference);
            }
        }

        private static void ResumeVideoIfNeeded(VideoPlayer videoPlayer, double expectedTime)
        {
            if (videoPlayer.isPlaying)
                return;

            videoPlayer.time = expectedTime;
            videoPlayer.Play();
            if (ModLog.Level == ModLogLevel.Verbose)
                ModLog.Verbose($"[BGABGMSyncHook] BGM 재생 감지 -> BGA 재생 재개 (시점: {expectedTime:F2}s)");
        }

        private static void AdjustPlaybackSpeed(VideoPlayer videoPlayer, float timeDifference, float absDifference)
        {
            if (!videoPlayer.canSetPlaybackSpeed)
                return;

            bool isAdjusting = Mathf.Abs(videoPlayer.playbackSpeed - 1.0f) > 0.001f;
            float threshold = isAdjusting ? 0.01f : 0.05f;

            if (absDifference > threshold)
            {
                float adjustmentFactor = (absDifference > 0.1f) ? 0.05f : 0.02f;
                float targetSpeed = (timeDifference > 0) ? (1.0f - adjustmentFactor) : (1.0f + adjustmentFactor);

                if (Mathf.Abs(videoPlayer.playbackSpeed - targetSpeed) > 0.001f)
                {
                    videoPlayer.playbackSpeed = targetSpeed;
                    if (ModLog.Level == ModLogLevel.Verbose)
                        ModLog.Verbose($"[BGABGMSyncHook] 소프트 동기화: 속도 {targetSpeed:F3} (차이 {timeDifference:F4})");
                }
            }
            else if (isAdjusting)
            {
                videoPlayer.playbackSpeed = 1.0f;
                ModLog.Verbose("[BGABGMSyncHook] 동기화 안정: 속도 1.0 복귀");
            }
        }
    }

    public static class BGAPlayerHook
    {
        private static bool _isReplaced = false;
        private static string _bgaFilePath = null;
        private static VideoPlayer _currentVideoPlayer = null;

        public static void ResetReplacementFlag()
        {
            _isReplaced = false;
            _bgaFilePath = null;
            _currentVideoPlayer = null;
        }

        public static VideoPlayer GetCurrentVideoPlayer()
        {
            return _currentVideoPlayer;
        }

        public static bool ReplacePlaySceneBGA(VideoPlayer videoPlayer, string customAlbumFolder)
        {
            if (_isReplaced)
            {
                return true;
            }

            try
            {
                if (string.IsNullOrEmpty(customAlbumFolder))
                {
                    MelonLogger.Msg("[BGAPlayerHook] 커스텀 앨범 폴더가 없어 BGA 교체를 건너뜁니다.");
                    return false;
                }

                MelonLogger.Msg($"[BGAPlayerHook] ReplacePlaySceneBGA 호출: albumFolder={customAlbumFolder}");

                string bgaFile = BgaFileResolver.FindForAlbum(customAlbumFolder);

                if (string.IsNullOrEmpty(bgaFile))
                {
                    return false;
                }

                if (videoPlayer == null)
                {
                    MelonLogger.Warning("[BGAPlayerHook] 대상 VideoPlayer가 없습니다.");
                    return false;
                }

                return LoadRegularBGA(videoPlayer, bgaFile);
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"[BGAPlayerHook] BGA 교체 실패: {ex.Message}");
                return false;
            }
        }

        private static bool LoadRegularBGA(VideoPlayer videoPlayer, string bgaFilePath)
        {
            try
            {
                var videoPath = Path.GetFullPath(bgaFilePath);

                if (videoPlayer.isPlaying)
                {
                    videoPlayer.Stop();
                }

                videoPlayer.source = VideoSource.Url;
                videoPlayer.clip = null;
                // Unity 2020.3 WindowsMediaFoundation은 %20·UTF-8로 퍼센트 인코딩된 file:// URI를
                // 그대로 디스크 경로로 열어 "received empty file"을 내므로 원본 로컬 경로를 넘긴다.
                videoPlayer.url = videoPath;

                videoPlayer.audioOutputMode = VideoAudioOutputMode.None;
                videoPlayer.skipOnDrop = true;

                if (videoPlayer.gameObject != null && !videoPlayer.gameObject.activeSelf)
                {
                    videoPlayer.gameObject.SetActive(true);
                }

                try
                {
                    videoPlayer.Prepare();
                }
                catch (Exception ex)
                {
                    MelonLogger.Warning($"[BGAPlayerHook] VideoPlayer.Prepare 실패 (계속 진행): {ex.Message}");
                }

                _currentVideoPlayer = videoPlayer;
                _bgaFilePath = bgaFilePath;
                _isReplaced = true;
                MelonLogger.Msg($"[BGAPlayerHook] BGA 교체 완료: {Path.GetFileName(_bgaFilePath)}");
                return true;
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"[BGAPlayerHook] 일반 BGA 로드 실패: {ex}");
                return false;
            }
        }
    }

    public static class BGMPlayerHook
    {
        private const long StreamAudioSizeThresholdBytes = 5 * 1024 * 1024;
        private static bool _isLoading;
        private static int _requestVersion;
        private static AudioSource _currentAudioSource;
        private static AudioClip _loadedCustomClip;
        private static UnityWebRequest _activeRequest;
        private static CoroutineRunner _coroutineRunner;

        public static bool IsLoading()
        {
            return _isLoading;
        }

        public static AudioSource GetCurrentAudioSource()
        {
            return _currentAudioSource;
        }

        internal static void CancelAndDisposeRequest(ref UnityWebRequest activeRequest)
        {
            var req = activeRequest;
            activeRequest = null;
            if (req == null)
                return;

            try { req.Abort(); }
            catch { /* 이미 끝났거나 해제된 요청이면 멈출 것이 없다 */ }
            DisposeQuietly(req);
        }

        /// <summary>요청을 해제한다. 취소 쪽에서 먼저 해제했을 수 있어 예외는 무시한다.</summary>
        internal static void DisposeQuietly(UnityWebRequest request)
        {
            try { request?.Dispose(); }
            catch { /* 정리 실패로 다음 곡 재생을 막지 않는다 */ }
        }

        internal static void ReleaseClip(ref AudioClip loadedClip, AudioSource source = null)
        {
            if (loadedClip == null)
                return;

            if (source != null && source.gameObject != null && source.clip == loadedClip)
            {
                if (source.isPlaying)
                    source.Stop();
                source.clip = null;
            }

            UnityEngine.Object.Destroy(loadedClip);
            loadedClip = null;
        }

        internal static UnityWebRequest CreateAudioRequest(string filePath, string logTag)
        {
            UnityWebRequest request = null;
            try
            {
                string extension = Path.GetExtension(filePath);
                string url = ConfigValueParser.ToFileUri(Path.GetFullPath(filePath));
                AudioType audioType = GetAudioType(extension);
                request = UnityWebRequestMultimedia.GetAudioClip(url, audioType);
                if (request.downloadHandler is DownloadHandlerAudioClip handler)
                {
                    handler.streamAudio =
                        extension.Equals(".wav", StringComparison.OrdinalIgnoreCase) ||
                        new FileInfo(filePath).Length > StreamAudioSizeThresholdBytes;
                }
                return request;
            }
            catch (Exception ex)
            {
                DisposeQuietly(request);
                MelonLogger.Warning($"{logTag} 요청 생성 실패: {ex.Message}");
                return null;
            }
        }

        public static void ResetReplacementFlag()
        {
            _requestVersion++;
            _isLoading = false;
            CancelAndDisposeRequest(ref _activeRequest);
            ReleaseClip(ref _loadedCustomClip, _currentAudioSource);
            _currentAudioSource = null;
        }

        public static void ReplacePlaySceneBGM(AudioSource target, string albumFolder)
        {
            string filePath = BgmFileResolver.FindForAlbum(albumFolder);
            if (target == null || string.IsNullOrEmpty(filePath))
            {
                MelonLogger.Warning("[BGMPlayerHook] BGM 대상 또는 파일을 찾을 수 없습니다.");
                return;
            }

            int version = ++_requestVersion;
            _isLoading = true;
            _currentAudioSource = target;
            CancelAndDisposeRequest(ref _activeRequest);
            try
            {
                GetRunner().StartCoroutine(LoadAudio(target, filePath, version));
            }
            catch (Exception ex)
            {
                FinishLoading(version);
                MelonLogger.Warning($"[BGMPlayerHook] BGM 로더 코루틴 시작 실패: {ex.Message}");
            }
        }

        private static IEnumerator LoadAudio(AudioSource target, string filePath, int version)
        {
            // 요청을 못 만들면(경로 오류 등) 여기서 끝낸다. _isLoading이 남으면 CheckBGMStart가 영원히 BGM 시작을 막는다.
            var request = CreateAudioRequest(filePath, "[BGMPlayerHook] BGM");
            if (request == null)
            {
                FinishLoading(version);
                yield break;
            }

            _activeRequest = request;
            try
            {
                yield return request.SendWebRequest();

                if (version != _requestVersion)
                    yield break;

                if (request.result != UnityWebRequest.Result.Success)
                {
                    MelonLogger.Warning($"[BGMPlayerHook] BGM 로드 실패: {request.error}");
                    yield break;
                }

                AudioClip clip = DownloadHandlerAudioClip.GetContent(request);
                if (clip == null)
                    yield break;

                ApplyLoadedClip(target, clip, filePath);
            }
            finally
            {
                if (ReferenceEquals(_activeRequest, request))
                    _activeRequest = null;
                DisposeQuietly(request);
                FinishLoading(version);
            }
        }

        private static void ApplyLoadedClip(AudioSource target, AudioClip clip, string filePath)
        {
            if (target == null || target.gameObject == null)
            {
                UnityEngine.Object.Destroy(clip);
                return;
            }

            if (target.isPlaying)
                target.Stop();

            ReleaseClip(ref _loadedCustomClip, _currentAudioSource);
            _loadedCustomClip = clip;
            target.clip = clip;
            target.loop = false;
            MelonLogger.Msg($"[BGMPlayerHook] BGM 교체 완료: {Path.GetFileName(filePath)}");
        }

        private static void FinishLoading(int version)
        {
            if (version == _requestVersion)
                _isLoading = false;
        }

        internal static AudioType GetAudioType(string extension)
        {
            if (string.Equals(extension, ".ogg", StringComparison.OrdinalIgnoreCase))
                return AudioType.OGGVORBIS;
            if (string.Equals(extension, ".mp3", StringComparison.OrdinalIgnoreCase))
                return AudioType.MPEG;
            if (string.Equals(extension, ".wav", StringComparison.OrdinalIgnoreCase))
                return AudioType.WAV;
            return AudioType.UNKNOWN;
        }

        private static CoroutineRunner GetRunner()
        {
            if (_coroutineRunner != null)
                return _coroutineRunner;

            var runnerObject = new GameObject("sxtg2 BGM Loader");
            _coroutineRunner = runnerObject.AddComponent<CoroutineRunner>();
            UnityEngine.Object.DontDestroyOnLoad(runnerObject);
            return _coroutineRunner;
        }

        private sealed class CoroutineRunner : MonoBehaviour
        {
        }
    }
}
