using System;

namespace sxtg2.Helpers
{
    /// <summary>
    /// BGA(영상)를 BGM 시간에 맞출 때 쓰는 순수 계산. Unity 없이 테스트할 수 있게 <c>BGABGMSyncHook</c>에서 뺐다.
    ///
    /// 영상이 BGM보다 짧은 곡에서 루프가 아닌 영상은 끝에 닿으면 멈춘다(<c>isPlaying=false</c>).
    /// 예전 동기화는 그 상태를 "BGM은 도는데 영상이 멈춤"으로 보고 매 프레임 <c>time = BGM 시간</c>·<c>Play()</c>를
    /// 다시 불러, 영상 끝에서 곡 끝까지 재시작·탐색을 두드렸다. 루프 영상은 BGM 시간을 그대로 목표로 잡아
    /// 한 바퀴 돌 때마다 0.5초 넘게 어긋났다고 보고 하드 탐색을 반복했다.
    /// (뮤즈대시2 이식본 <c>BgaSyncRules</c>가 먼저 막은 것을 되가져옴.)
    /// </summary>
    public static class BgaSyncMath
    {
        /// <summary>이보다 짧은 길이는 아직 모르는 값으로 본다(준비 직후 0 등).</summary>
        public const double MinKnownLength = 0.5;

        /// <summary>끝 판정 여유. 마지막 프레임 근처에서 되감지 않게 한다.</summary>
        public const double EndMargin = 0.05;

        /// <summary>루프가 아닌 영상이 이미 끝났어야 하는 BGM 시점인가. 이때는 재생·탐색을 하지 않는다.</summary>
        public static bool IsPastEnd(double bgmTime, double videoLength, bool isLooping)
        {
            if (isLooping || !IsKnownLength(videoLength) || double.IsNaN(bgmTime) || double.IsInfinity(bgmTime))
                return false;
            return bgmTime >= videoLength - EndMargin;
        }

        /// <summary>BGM 시간에 맞는 영상 시간. 루프 영상은 길이로 나눈 나머지.</summary>
        public static double ExpectedVideoTime(double bgmTime, double videoLength, bool isLooping)
        {
            if (double.IsNaN(bgmTime) || double.IsInfinity(bgmTime) || bgmTime < 0)
                return 0;
            if (isLooping && IsKnownLength(videoLength))
                return bgmTime % videoLength;
            return bgmTime;
        }

        /// <summary>영상 시간 - 기대 시간. 루프 영상은 이음매를 넘는 차이를 반 바퀴 안으로 접는다.</summary>
        public static double Difference(double videoTime, double expectedTime, double videoLength, bool isLooping)
        {
            double diff = videoTime - expectedTime;
            if (isLooping && IsKnownLength(videoLength))
            {
                double half = videoLength * 0.5;
                if (diff > half) diff -= videoLength;
                else if (diff < -half) diff += videoLength;
            }
            return diff;
        }

        private static bool IsKnownLength(double videoLength)
        {
            return !double.IsNaN(videoLength) && !double.IsInfinity(videoLength) && videoLength > MinKnownLength;
        }
    }
}
