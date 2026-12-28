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
        internal sealed class BmsTimeline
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

            public bool HasVariableTiming => !_isConstantBpm;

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

            public static BmsTimeline Build(string[] lines, float baseBpm)
            {
                var bpmDefinitions = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
                var stopDefinitions = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
                var lengths = new Dictionary<int, double>();
                var rawChanges = new List<(int Measure, double Fraction, int Order, double Bpm)>();
                var rawStops = new List<(int Measure, double Fraction, int Order, double StopVal)>();
                int maxMeasure = 0;
                bool has3CharBpmDef = false;
                bool has3CharStopDef = false;

                // 1패스: #BPMxx 확장 BPM 정의와 #STOPxx 정의를 먼저 모두 수집한다.
                foreach (string rawLine in lines)
                {
                    string line = rawLine?.Trim();
                    if (string.IsNullOrEmpty(line) || line[0] != '#')
                        continue;

                    // #BPMxx 값 (확장 BPM 정의). "#BPM 150"(기본 BPM)은 공백이 있어 여기 걸리지 않는다.
                    if (line.Length > 6 && line.StartsWith("#BPM", StringComparison.OrdinalIgnoreCase) && line[4] != ' ' && line[4] != '\t')
                    {
                        string[] split = line.Substring(4).Split(WhitespaceSeparators, 2, StringSplitOptions.RemoveEmptyEntries);
                        if (split.Length == 2 &&
                            (split[0].Length == 2 || split[0].Length == 3) &&
                            IsAllBase36(split[0]) &&
                            double.TryParse(split[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double defined) &&
                            !double.IsNaN(defined) &&
                            !double.IsInfinity(defined) &&
                            defined > 0)
                        {
                            bpmDefinitions[split[0]] = Math.Max(MinBpm, defined);
                            if (split[0].Length == 3) has3CharBpmDef = true;
                        }
                    }
                    else if (line.Length > 7 && line.StartsWith("#STOP", StringComparison.OrdinalIgnoreCase) && line[5] != ' ' && line[5] != '\t')
                    {
                        string[] split = line.Substring(5).Split(WhitespaceSeparators, 2, StringSplitOptions.RemoveEmptyEntries);
                        if (split.Length == 2 &&
                            (split[0].Length == 2 || split[0].Length == 3) &&
                            IsAllBase36(split[0]) &&
                            double.TryParse(split[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double stopVal) &&
                            !double.IsNaN(stopVal) &&
                            !double.IsInfinity(stopVal) &&
                            stopVal > 0)
                        {
                            stopDefinitions[split[0]] = stopVal;
                            if (split[0].Length == 3) has3CharStopDef = true;
                        }
                    }
                }

                // 2패스: 마디 길이(#mmm02), 변속 이벤트(#mmm03/#mmm08), STOP(#mmm09)를 수집한다.
                int order = 0;
                bool hasCustomMeasureLength = false;
                foreach (string rawLine in lines)
                {
                    string line = rawLine?.Trim();
                    if (string.IsNullOrEmpty(line) || line[0] != '#')
                        continue;

                    int colon = line.IndexOf(':');
                    if (colon != 6)
                        continue;

                    if (!int.TryParse(line.Substring(1, 3), NumberStyles.None, CultureInfo.InvariantCulture, out int measure))
                        continue;
                    string channel = line.Substring(4, 2);
                    string data = line.Substring(colon + 1).Trim();
                    if (measure > maxMeasure)
                        maxMeasure = measure;

                    if (channel == "02")
                    {
                        if (double.TryParse(data, NumberStyles.Float, CultureInfo.InvariantCulture, out double length) &&
                            !double.IsNaN(length) &&
                            !double.IsInfinity(length) &&
                            length > 0)
                        {
                            lengths[measure] = length;
                            if (Math.Abs(length - 1.0) > 1e-9)
                                hasCustomMeasureLength = true;
                        }
                    }
                    else if (channel == "03" || channel == "08")
                    {
                        // 채널 03은 16진 두 글자 고정, 08은 정의 키 길이를 따른다.
                        int tokLen = channel == "08"
                            ? DefinitionTokenWidth(data, bpmDefinitions, has3CharBpmDef)
                            : 2;
                        int count = data.Length / tokLen;
                        for (int i = 0; i < count; i++)
                        {
                            string value = data.Substring(i * tokLen, tokLen);
                            if (value == "00" || value == "000")
                                continue;

                            double bpm;
                            if (channel == "03")
                            {
                                if (!IsHexPair(value) || !int.TryParse(value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int hexBpm) || hexBpm <= 0)
                                    continue;
                                bpm = Math.Max(MinBpm, (double)hexBpm);
                            }
                            else if (!bpmDefinitions.TryGetValue(value, out bpm))
                            {
                                continue;
                            }

                            rawChanges.Add((measure, (double)i / count, order++, bpm));
                        }
                    }
                    else if (channel == "09")
                    {
                        int tokLen = DefinitionTokenWidth(data, stopDefinitions, has3CharStopDef);
                        int count = data.Length / tokLen;
                        for (int i = 0; i < count; i++)
                        {
                            string value = data.Substring(i * tokLen, tokLen);
                            if (value == "00" || value == "000")
                                continue;

                            if (stopDefinitions.TryGetValue(value, out double stopVal) && stopVal > 0)
                            {
                                rawStops.Add((measure, (double)i / count, order++, stopVal));
                            }
                        }
                    }
                }

                double resolvedBaseBpm = baseBpm > 0f && !float.IsNaN(baseBpm) && !float.IsInfinity(baseBpm)
                    ? Math.Max(MinBpm, (double)baseBpm)
                    : DefaultBpm;

                // 실제로 BPM이 변하는 이벤트가 있는지 확인한다.
                bool hasEffectiveBpmChange = false;
                for (int i = 0; i < rawChanges.Count; i++)
                {
                    if (Math.Abs(rawChanges[i].Bpm - resolvedBaseBpm) > 1e-9)
                    {
                        hasEffectiveBpmChange = true;
                        break;
                    }
                }

                // 변속·변박·STOP이 전혀 없으면 기존 고정 공식((measure + fraction) * 240 / baseBpm) 직행.
                if (!hasCustomMeasureLength && !hasEffectiveBpmChange && rawStops.Count == 0)
                {
                    return new BmsTimeline(
                        resolvedBaseBpm,
                        isConstantBpm: true,
                        lengths,
                        maxMeasure,
                        Array.Empty<double>(),
                        Array.Empty<double>(),
                        Array.Empty<double>(),
                        Array.Empty<double>(),
                        Array.Empty<double>());
                }

                var startBeats = BuildMeasureStartBeats(lengths, maxMeasure);
                var sorted = new List<(double Beat, int Order, double Bpm)>(rawChanges.Count);
                foreach (var change in rawChanges)
                {
                    double beat = ComputeBeat(startBeats, lengths, change.Measure, change.Fraction);
                    sorted.Add((beat, change.Order, change.Bpm));
                }

                // 같은 박자에 여러 변속이 있으면 파일 순서(Order)를 보존해 결정론적으로 뒤쪽 정의가 이기게 한다.
                sorted.Sort((left, right) =>
                {
                    int cmp = left.Beat.CompareTo(right.Beat);
                    return cmp != 0 ? cmp : left.Order.CompareTo(right.Order);
                });

                var collapsed = new List<(double Beat, double Bpm)>(sorted.Count);
                foreach (var entry in sorted)
                {
                    if (collapsed.Count > 0 && collapsed[collapsed.Count - 1].Beat == entry.Beat)
                        collapsed[collapsed.Count - 1] = (entry.Beat, entry.Bpm);
                    else
                        collapsed.Add((entry.Beat, entry.Bpm));
                }

                int countChanges = collapsed.Count;
                var changeBeats = new double[countChanges];
                var changeBpms = new double[countChanges];
                var changeSeconds = new double[countChanges];

                double curBeat = 0.0;
                double curBpm = resolvedBaseBpm;
                double curSeconds = 0.0;
                for (int i = 0; i < countChanges; i++)
                {
                    double nextBeat = collapsed[i].Beat;
                    curSeconds += (nextBeat - curBeat) * 60.0 / curBpm;
                    curBeat = nextBeat;
                    curBpm = collapsed[i].Bpm;

                    changeBeats[i] = curBeat;
                    changeBpms[i] = curBpm;
                    changeSeconds[i] = curSeconds;
                }

                // STOP 이벤트(#mmm09): 정지 위치의 BPM 기준으로 정지 시간(초) = (stopVal / 192) * (240 / bpmAtBeat) 누적
                double[] stopBeats = Array.Empty<double>();
                double[] stopPrefixSeconds = Array.Empty<double>();
                if (rawStops.Count > 0)
                {
                    var sortedStops = new List<(double Beat, int Order, double StopVal)>(rawStops.Count);
                    foreach (var st in rawStops)
                    {
                        double beat = ComputeBeat(startBeats, lengths, st.Measure, st.Fraction);
                        sortedStops.Add((beat, st.Order, st.StopVal));
                    }
                    sortedStops.Sort((a, b) =>
                    {
                        int cmp = a.Beat.CompareTo(b.Beat);
                        return cmp != 0 ? cmp : a.Order.CompareTo(b.Order);
                    });

                    var collapsedStops = new List<(double Beat, double StopVal)>(sortedStops.Count);
                    foreach (var st in sortedStops)
                    {
                        if (collapsedStops.Count > 0 && collapsedStops[collapsedStops.Count - 1].Beat == st.Beat)
                            collapsedStops[collapsedStops.Count - 1] = (st.Beat, st.StopVal);
                        else
                            collapsedStops.Add((st.Beat, st.StopVal));
                    }

                    stopBeats = new double[collapsedStops.Count];
                    stopPrefixSeconds = new double[collapsedStops.Count];
                    double accStop = 0.0;
                    for (int i = 0; i < collapsedStops.Count; i++)
                    {
                        double b = collapsedStops[i].Beat;
                        double bpmAtStop = BpmAtBeat(resolvedBaseBpm, changeBeats, changeBpms, b);
                        accStop += (collapsedStops[i].StopVal / 192.0) * (240.0 / bpmAtStop);
                        stopBeats[i] = b;
                        stopPrefixSeconds[i] = accStop;
                    }
                }

                return new BmsTimeline(
                    resolvedBaseBpm,
                    isConstantBpm: false,
                    lengths,
                    maxMeasure,
                    changeBeats,
                    changeBpms,
                    changeSeconds,
                    stopBeats,
                    stopPrefixSeconds);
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
