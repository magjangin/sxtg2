using System;
using System.Collections.Generic;
using System.Globalization;

namespace sxtg2.Loaders
{
    // 채보 줄 → 변속·변박·정지 구간표.
    public static partial class BmsParser
    {
        internal sealed partial class BmsTimeline
        {
            /// <summary>채널 02·03·08·09에서 읽은 값. 자리는 아직 (마디, 마디 안 분수)이다.</summary>
            private sealed class TimingEvents
            {
                public readonly Dictionary<int, double> MeasureLengths = new Dictionary<int, double>();
                public readonly List<(int Measure, double Fraction, int Order, double Value)> Bpms = new List<(int, double, int, double)>();
                public readonly List<(int Measure, double Fraction, int Order, double Value)> Stops = new List<(int, double, int, double)>();
                public int MaxMeasure;
            }

            /// <summary>#BPMxx 또는 #STOPxx 정의. 키는 두 글자나 세 글자다.</summary>
            private sealed class Definitions
            {
                public readonly Dictionary<string, double> Values = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
                public bool Has3CharKey;

                public void Add(string body, double minimum)
                {
                    string[] split = body.Split(WhitespaceSeparators, 2, StringSplitOptions.RemoveEmptyEntries);
                    if (split.Length != 2 || (split[0].Length != 2 && split[0].Length != 3) || !IsAllBase36(split[0]) ||
                        !TryParsePositive(split[1], out double value))
                        return;
                    Values[split[0]] = Math.Max(minimum, value);
                    if (split[0].Length == 3) Has3CharKey = true;
                }

                public int TokenWidth(string data) => DefinitionTokenWidth(data, Values, Has3CharKey);
            }

            public static BmsTimeline Build(string[] lines, float baseBpm)
            {
                var events = ReadEvents(lines);
                double resolvedBaseBpm = baseBpm > 0f && !float.IsNaN(baseBpm) && !float.IsInfinity(baseBpm)
                    ? Math.Max(MinBpm, (double)baseBpm)
                    : DefaultBpm;

                // 변속·변박·STOP이 전혀 없으면 기존 고정 공식((measure + fraction) * 240 / baseBpm) 직행.
                if (IsConstant(events, resolvedBaseBpm))
                {
                    double[] none = Array.Empty<double>();
                    return new BmsTimeline(resolvedBaseBpm, isConstantBpm: true, events.MeasureLengths, events.MaxMeasure, none, none, none, none, none);
                }

                var startBeats = BuildMeasureStartBeats(events.MeasureLengths, events.MaxMeasure);
                BuildBpmChanges(
                    events.Bpms, startBeats, events.MeasureLengths, resolvedBaseBpm,
                    out double[] changeBeats, out double[] changeBpms, out double[] changeSeconds);
                BuildStops(
                    events.Stops, startBeats, events.MeasureLengths, resolvedBaseBpm, changeBeats, changeBpms,
                    out double[] stopBeats, out double[] stopPrefixSeconds);

                return new BmsTimeline(resolvedBaseBpm, isConstantBpm: false, events.MeasureLengths, events.MaxMeasure,
                    changeBeats, changeBpms, changeSeconds, stopBeats, stopPrefixSeconds);
            }

            private static void BuildBpmChanges(
                List<(int Measure, double Fraction, int Order, double Value)> bpmEvents,
                double[] startBeats,
                Dictionary<int, double> measureLengths,
                double resolvedBaseBpm,
                out double[] changeBeats,
                out double[] changeBpms,
                out double[] changeSeconds)
            {
                var changes = ToBeats(bpmEvents, startBeats, measureLengths);
                changeBeats = new double[changes.Count];
                changeBpms = new double[changes.Count];
                changeSeconds = new double[changes.Count];
                double curBeat = 0.0;
                double curBpm = resolvedBaseBpm;
                double curSeconds = 0.0;
                for (int i = 0; i < changes.Count; i++)
                {
                    curSeconds += (changes[i].Beat - curBeat) * 60.0 / curBpm;
                    changeBeats[i] = curBeat = changes[i].Beat;
                    changeBpms[i] = curBpm = changes[i].Value;
                    changeSeconds[i] = curSeconds;
                }
            }

            // STOP 이벤트(#mmm09): 정지 위치의 BPM 기준으로 정지 시간(초) = (stopVal / 192) * (240 / bpmAtBeat) 누적
            private static void BuildStops(
                List<(int Measure, double Fraction, int Order, double Value)> stopEvents,
                double[] startBeats,
                Dictionary<int, double> measureLengths,
                double resolvedBaseBpm,
                double[] changeBeats,
                double[] changeBpms,
                out double[] stopBeats,
                out double[] stopPrefixSeconds)
            {
                var stops = ToBeats(stopEvents, startBeats, measureLengths);
                stopBeats = new double[stops.Count];
                stopPrefixSeconds = new double[stops.Count];
                double stopped = 0.0;
                for (int i = 0; i < stops.Count; i++)
                {
                    stopped += (stops[i].Value / 192.0) * (240.0 / BpmAtBeat(resolvedBaseBpm, changeBeats, changeBpms, stops[i].Beat));
                    stopBeats[i] = stops[i].Beat;
                    stopPrefixSeconds[i] = stopped;
                }
            }

            private static bool IsConstant(TimingEvents events, double baseBpm)
            {
                if (events.Stops.Count > 0)
                    return false;
                foreach (double length in events.MeasureLengths.Values)
                {
                    if (Math.Abs(length - 1.0) > 1e-9)
                        return false;
                }
                foreach (var change in events.Bpms)
                {
                    if (Math.Abs(change.Value - baseBpm) > 1e-9)
                        return false;
                }
                return true;
            }

            /// <summary>박 위치로 바꿔 정렬한다. 같은 박에 여러 개면 파일에서 뒤에 적힌 값이 이긴다(적힌 순서 Order로 결정).</summary>
            private static List<(double Beat, double Value)> ToBeats(
                List<(int Measure, double Fraction, int Order, double Value)> events, double[] startBeats, Dictionary<int, double> measureLengths)
            {
                var sorted = new List<(double Beat, int Order, double Value)>(events.Count);
                foreach (var ev in events)
                    sorted.Add((ComputeBeat(startBeats, measureLengths, ev.Measure, ev.Fraction), ev.Order, ev.Value));
                sorted.Sort((left, right) =>
                {
                    int cmp = left.Beat.CompareTo(right.Beat);
                    return cmp != 0 ? cmp : left.Order.CompareTo(right.Order);
                });

                var result = new List<(double Beat, double Value)>(sorted.Count);
                foreach (var ev in sorted)
                {
                    if (result.Count > 0 && result[result.Count - 1].Beat == ev.Beat)
                        result[result.Count - 1] = (ev.Beat, ev.Value);
                    else
                        result.Add((ev.Beat, ev.Value));
                }
                return result;
            }

            private static TimingEvents ReadEvents(string[] lines)
            {
                // 1패스: 정의가 데이터보다 뒤에 적힌 파일도 있어 #BPMxx·#STOPxx를 먼저 모두 모은다.
                ReadTimingDefinitions(lines, out var bpms, out var stops);
                // 2패스: 마디 길이(#mmm02), 변속(#mmm03/#mmm08), STOP(#mmm09).
                return ReadTimingChannelEvents(lines, bpms, stops);
            }

            private static void ReadTimingDefinitions(string[] lines, out Definitions bpms, out Definitions stops)
            {
                bpms = new Definitions();
                stops = new Definitions();
                foreach (string rawLine in lines)
                {
                    string line = rawLine?.Trim();
                    if (string.IsNullOrEmpty(line) || line[0] != '#')
                        continue;

                    // "#BPM 150"(기본 BPM)은 공백이 있어 여기 걸리지 않는다.
                    if (HasDefinitionKey(line, "#BPM"))
                        bpms.Add(line.Substring(4), MinBpm);
                    else if (HasDefinitionKey(line, "#STOP"))
                        stops.Add(line.Substring(5), 0.0);
                }
            }

            private static TimingEvents ReadTimingChannelEvents(string[] lines, Definitions bpms, Definitions stops)
            {
                var events = new TimingEvents();
                int order = 0;
                foreach (string rawLine in lines)
                {
                    string line = rawLine?.Trim();
                    if (string.IsNullOrEmpty(line) || line[0] != '#' || line.IndexOf(':') != 6)
                        continue;
                    if (!int.TryParse(line.Substring(1, 3), NumberStyles.None, CultureInfo.InvariantCulture, out int measure))
                        continue;

                    string data = line.Substring(7).Trim();
                    if (measure > events.MaxMeasure)
                        events.MaxMeasure = measure;

                    switch (line.Substring(4, 2))
                    {
                        case "02":
                            if (TryParsePositive(data, out double length))
                                events.MeasureLengths[measure] = length;
                            break;
                        case "03": // 16진 두 글자 고정
                            AddTokens(events.Bpms, measure, data, 2, TryParseHexBpm, ref order);
                            break;
                        case "08":
                            AddTokens(events.Bpms, measure, data, bpms.TokenWidth(data), bpms.Values.TryGetValue, ref order);
                            break;
                        case "09":
                            AddTokens(events.Stops, measure, data, stops.TokenWidth(data), stops.Values.TryGetValue, ref order);
                            break;
                    }
                }
                return events;
            }

            private delegate bool TokenReader(string token, out double value);

            private static void AddTokens(
                List<(int Measure, double Fraction, int Order, double Value)> target, int measure, string data, int width, TokenReader read, ref int order)
            {
                int count = data.Length / width;
                for (int i = 0; i < count; i++)
                {
                    string token = data.Substring(i * width, width);
                    if (token != "00" && token != "000" && read(token, out double value))
                        target.Add((measure, (double)i / count, order++, value));
                }
            }

            private static bool TryParseHexBpm(string token, out double bpm)
            {
                bpm = 0.0;
                if (!IsHexPair(token) || !int.TryParse(token, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int value) || value <= 0)
                    return false;
                bpm = Math.Max(MinBpm, (double)value);
                return true;
            }

            /// <summary>"#BPM01 값"처럼 지시어 바로 뒤에 키가 붙은 줄인가.</summary>
            private static bool HasDefinitionKey(string line, string directive)
                => line.Length > directive.Length + 2 && line.StartsWith(directive, StringComparison.OrdinalIgnoreCase) &&
                   !char.IsWhiteSpace(line[directive.Length]);

            private static bool TryParsePositive(string text, out double value)
                => double.TryParse(text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out value) &&
                   !double.IsNaN(value) && !double.IsInfinity(value) && value > 0;
        }
    }
}
