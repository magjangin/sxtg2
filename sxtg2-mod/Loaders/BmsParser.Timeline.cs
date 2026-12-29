using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace sxtg2.Loaders
{
    // 마디 위치 → 시각(변속·변박·정지).
    public static partial class BmsParser
    {
        /// <summary>
        /// 마디·마디 안 위치를 초로 바꾼다.
        /// BPM 변화·변박(#mmm02 != 1.0)·STOP(#mmm09)이 없으면 기존 고정 공식((마디 + 분수) × 240 / BPM)을 직접 쓰고,
        /// 변속곡(채널 03/08, 마디 길이 02, STOP 09) 감지 시 구간별 누적 타임라인 공식으로 유연하게 전환한다.
        /// </summary>
        internal sealed partial class BmsTimeline
        {
            private readonly bool _isConstantBpm;
            private readonly Dictionary<int, double> _measureLengths;
            private readonly double[] _changeBeats;
            private readonly double[] _changeBpms;
            private readonly double[] _changeSeconds;
            private readonly double[] _stopBeats;
            private readonly double[] _stopPrefixSeconds;
            private readonly double _baseBpm;
            private readonly double[] _measureStartBeats;

            private BmsTimeline(
                double baseBpm,
                bool isConstantBpm,
                Dictionary<int, double> measureLengths,
                int maxMeasure,
                double[] changeBeats,
                double[] changeBpms,
                double[] changeSeconds,
                double[] stopBeats,
                double[] stopPrefixSeconds)
            {
                _baseBpm = baseBpm;
                _isConstantBpm = isConstantBpm;
                _measureLengths = measureLengths;
                _measureStartBeats = isConstantBpm ? Array.Empty<double>() : BuildMeasureStartBeats(measureLengths, maxMeasure);
                _changeBeats = changeBeats;
                _changeBpms = changeBpms;
                _changeSeconds = changeSeconds;
                _stopBeats = stopBeats;
                _stopPrefixSeconds = stopPrefixSeconds;
            }

            private static double[] BuildMeasureStartBeats(Dictionary<int, double> measureLengths, int maxMeasure)
            {
                var startBeats = new double[maxMeasure + 2];
                for (int m = 1; m < startBeats.Length; m++)
                {
                    double len = measureLengths.TryGetValue(m - 1, out double custom) ? custom : 1.0;
                    startBeats[m] = startBeats[m - 1] + 4.0 * len;
                }
                return startBeats;
            }

            internal static bool IsAllBase36(string value)
            {
                if (string.IsNullOrEmpty(value))
                    return false;
                for (int i = 0; i < value.Length; i++)
                {
                    char c = value[i];
                    bool ok = (c >= '0' && c <= '9') || (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z');
                    if (!ok)
                        return false;
                }
                return true;
            }

            private static bool IsHexPair(string value)
            {
                if (value == null || value.Length != 2)
                    return false;
                for (int i = 0; i < 2; i++)
                {
                    char c = value[i];
                    bool ok = (c >= '0' && c <= '9') || (c >= 'A' && c <= 'F') || (c >= 'a' && c <= 'f');
                    if (!ok)
                        return false;
                }
                return true;
            }

            private static bool AreAllKeysLength3(Dictionary<string, double> definitions)
            {
                foreach (string key in definitions.Keys)
                {
                    if (key.Length != 3)
                        return false;
                }
                return true;
            }

            /// <summary>
            /// 채널 08/09 데이터를 몇 글자씩 자를지 정한다. 3글자 정의만 있으면 3글자,
            /// 2글자와 섞였고 길이가 6의 배수라 애매하면 0이 아닌 토큰이 더 많이 정의와 맞는 쪽을 고른다.
            /// </summary>
            private static int DefinitionTokenWidth(string data, Dictionary<string, double> definitions, bool has3CharKey)
            {
                if (!has3CharKey || data.Length % 3 != 0)
                    return 2;
                if (data.Length % 2 != 0 || AreAllKeysLength3(definitions))
                    return 3;

                return CountDefinedTokens(data, 3, definitions) > CountDefinedTokens(data, 2, definitions) ? 3 : 2;
            }

            private static int CountDefinedTokens(string data, int width, Dictionary<string, double> definitions)
            {
                int count = 0;
                for (int i = 0; i + width <= data.Length; i += width)
                {
                    string token = data.Substring(i, width);
                    if (IsAllZeros(token))
                        continue;
                    if (definitions.ContainsKey(token))
                        count++;
                }
                return count;
            }

            private static double BpmAtBeat(double baseBpm, double[] changeBeats, double[] changeBpms, double beat)
            {
                if (changeBeats.Length == 0)
                    return baseBpm;
                int idx = Array.BinarySearch(changeBeats, beat);
                if (idx >= 0)
                    return changeBpms[idx];
                int seg = (~idx) - 1;
                return seg < 0 ? baseBpm : changeBpms[seg];
            }

            private double StopSecondsBefore(double targetBeat)
            {
                if (_stopBeats.Length == 0)
                    return 0.0;

                // 정지 위치와 같은 박자의 노트는 정지 전에 처리되므로 strictly < targetBeat인 마지막 STOP만 누적
                int lo = 0;
                int hi = _stopBeats.Length - 1;
                int found = -1;
                while (lo <= hi)
                {
                    int mid = lo + ((hi - lo) >> 1);
                    if (_stopBeats[mid] < targetBeat)
                    {
                        found = mid;
                        lo = mid + 1;
                    }
                    else
                    {
                        hi = mid - 1;
                    }
                }
                return found >= 0 ? _stopPrefixSeconds[found] : 0.0;
            }

            private static double ComputeBeat(double[] startBeats, Dictionary<int, double> measureLengths, int measure, double fraction)
            {
                if (measure < 0)
                    measure = 0;

                double start;
                if (measure < startBeats.Length)
                {
                    start = startBeats[measure];
                }
                else
                {
                    // 마디 표보다 뒤(노트만 있는 마디)는 기본 길이로 이어 붙인다.
                    int last = startBeats.Length - 1;
                    start = startBeats[last] + 4.0 * (measure - last);
                }

                double len = measureLengths.TryGetValue(measure, out double custom) ? custom : 1.0;
                return start + 4.0 * len * fraction;
            }

            private double BeatAt(int measure, double fraction)
            {
                return ComputeBeat(_measureStartBeats, _measureLengths, measure, fraction);
            }

            public float TimeAt(int measure, double fraction)
            {
                // 비변속·비변박·비STOP 곡은 기존 고정 공식 직접 사용
                if (_isConstantBpm)
                    return (float)((measure + fraction) * 240.0 / _baseBpm);

                double targetBeat = BeatAt(measure, fraction);
                double baseSeconds;
                if (_changeBeats.Length == 0)
                {
                    baseSeconds = targetBeat * 60.0 / _baseBpm;
                }
                else
                {
                    int idx = Array.BinarySearch(_changeBeats, targetBeat);
                    if (idx >= 0)
                    {
                        baseSeconds = _changeSeconds[idx];
                    }
                    else
                    {
                        int seg = (~idx) - 1;
                        baseSeconds = seg < 0
                            ? targetBeat * 60.0 / _baseBpm
                            : _changeSeconds[seg] + (targetBeat - _changeBeats[seg]) * 60.0 / _changeBpms[seg];
                    }
                }

                return (float)(baseSeconds + StopSecondsBefore(targetBeat));
            }
        }
    }
}
