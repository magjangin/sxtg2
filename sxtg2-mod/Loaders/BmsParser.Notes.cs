using System.Collections.Generic;
using System.Globalization;

namespace sxtg2.Loaders
{
    // 마디 줄에서 노트를 뽑아 홀드·게이트의 시작과 끝을 짝짓는다.
    public static partial class BmsParser
    {
        private static void ParseNoteData(
            string channel,
            string data,
            int valueWidth,
            BmsTimeline timeline,
            List<ParsedNote> notes)
        {
            if (string.IsNullOrEmpty(channel) || string.IsNullOrEmpty(data))
                return;

            data = data.Trim();
            if (!TryParseDataHeader(channel, data, valueWidth, out int measure, out string channelNumber))
                return;

            int objectCount = data.Length / valueWidth;
            for (int index = 0; index < objectCount; index++)
            {
                string value = data.Substring(index * valueWidth, valueWidth);
                if (IsAllZeros(value))
                    continue;

                string typeKey = valueWidth == ExtendedNoteValueWidth && value[0] == '0'
                    ? value.Substring(1)
                    : value;
                if (!NoteTypeMapping.TryGetValue(typeKey, out var noteType) ||
                    !TryResolveLane(noteType, channelNumber, out int lane))
                {
                    continue;
                }

                // 마디 길이(#mmm02)·STOP 값이 터무니없이 크면 시각이 무한대로 넘친다. 그런 노트를 게임에 넘기지 않는다.
                float time = timeline.TimeAt(measure, (double)index / objectCount);
                if (float.IsNaN(time) || float.IsInfinity(time))
                    continue;

                notes.Add(new ParsedNote
                {
                    Time = time,
                    Lane = lane,
                    NoteType = noteType,
                    OriginalNoteValue = value
                });
            }
        }

        private static bool TryParseDataHeader(
            string channel,
            string trimmedData,
            int valueWidth,
            out int measure,
            out string channelNumber)
        {
            measure = 0;
            channelNumber = null;

            // 데이터 줄은 "#mmmcc:" 꼴만 받는다(BmsTimeline과 같은 기준). 그러지 않으면
            // "#TITLE Vol.11: 0101" 같은 헤더의 끝 두 글자가 채널로 읽혀 유령 노트가 생긴다.
            if (channel.Length != 5 ||
                trimmedData.Length < valueWidth ||
                !int.TryParse(channel.Substring(0, 3), NumberStyles.None, CultureInfo.InvariantCulture, out measure))
            {
                return false;
            }

            channelNumber = channel.Substring(3);
            return LaneMapping.ContainsKey(channelNumber) ||
                   channelNumber == "04" ||
                   channelNumber == "05";
        }

        private static bool IsAllZeros(string value)
        {
            for (int i = 0; i < value.Length; i++)
            {
                if (value[i] != '0')
                    return false;
            }
            return true;
        }

        private static bool TryResolveLane(
            NoteType noteType,
            string channel,
            out int lane)
        {
            if (noteType == NoteType.Open || noteType == NoteType.Close)
            {
                lane = 9;
                return true;
            }

            return LaneMapping.TryGetValue(channel, out lane);
        }

        private static ParseStatistics BuildStatistics(IEnumerable<ParsedNote> notes)
        {
            var statistics = new ParseStatistics();
            foreach (var note in notes)
            {
                switch (note.NoteType)
                {
                    case NoteType.Normal: statistics.NormalNotes++; break;
                    case NoteType.Long: statistics.LongNotes++; break;
                    case NoteType.HoldEnd: statistics.HoldEndNotes++; break;
                    case NoteType.Open: statistics.OpenNotes++; break;
                    case NoteType.Close: statistics.CloseNotes++; break;
                }
            }

            return statistics;
        }

        private static void PairHoldNotes(
            List<ParsedNote> notes,
            ParseStatistics statistics)
        {
            var lanes = new Dictionary<int, List<(ParsedNote Note, int Order)>>();
            for (int i = 0; i < notes.Count; i++)
            {
                var note = notes[i];
                if (!lanes.TryGetValue(note.Lane, out var bucket))
                {
                    bucket = new List<(ParsedNote, int)>();
                    lanes[note.Lane] = bucket;
                }
                bucket.Add((note, i));
            }

            foreach (var pair in lanes)
            {
                var bucket = pair.Value;
                if (bucket.Count > 1)
                {
                    bucket.Sort((left, right) =>
                    {
                        int cmp = left.Note.Time.CompareTo(right.Note.Time);
                        return cmp != 0 ? cmp : left.Order.CompareTo(right.Order);
                    });
                }

                var ordered = new List<ParsedNote>(bucket.Count);
                for (int i = 0; i < bucket.Count; i++)
                    ordered.Add(bucket[i].Note);

                PairLaneHoldNotes(pair.Key, ordered, statistics);
            }
        }

        private static void PairLaneHoldNotes(
            int lane,
            List<ParsedNote> ordered,
            ParseStatistics statistics)
        {
            NoteType startType = lane == 9 ? NoteType.Open : NoteType.Long;
            NoteType endType = lane == 9 ? NoteType.Close : NoteType.HoldEnd;
            ParsedNote pending = null;

            for (int i = 0; i < ordered.Count; i++)
            {
                if (pending != null && ordered[i].NoteType == startType)
                    MoveSameTimeEndFirst(ordered, i, endType);

                ParsedNote note = ordered[i];
                if (note.NoteType == startType)
                {
                    if (pending != null)
                        AddUnpaired(statistics.MissingEndNotes, lane, pending);
                    pending = note;
                }
                else if (note.NoteType == endType)
                {
                    if (pending == null)
                    {
                        AddUnpaired(statistics.OrphanEndNotes, lane, note);
                    }
                    else
                    {
                        pending.Length = note.Time - pending.Time;
                        pending = null;
                    }
                }
            }

            if (pending != null)
                AddUnpaired(statistics.MissingEndNotes, lane, pending);
        }

        /// <summary>
        /// 앞 홀드가 열려 있는데 같은 시각에 시작이 끝보다 먼저 놓였으면 끝을 앞으로 옮긴다.
        /// OPEN 게이트는 여러 채널이 레인 9 하나로 모여, 게이트가 닫히는 시각에 다른 채널에서 다음 게이트를 열면
        /// 파일 줄 순서에 따라 시작이 먼저 온다. 그대로 짝지으면 앞 게이트는 끝을 잃고 뒤 게이트는 길이가 0이 된다.
        /// </summary>
        private static void MoveSameTimeEndFirst(List<ParsedNote> notes, int start, NoteType endType)
        {
            for (int i = start + 1; i < notes.Count && notes[i].Time == notes[start].Time; i++)
            {
                if (notes[i].NoteType != endType)
                    continue;

                ParsedNote end = notes[i];
                notes.RemoveAt(i);
                notes.Insert(start, end);
                return;
            }
        }

        private static void AddUnpaired(
            ICollection<MissingEndNoteInfo> target,
            int lane,
            ParsedNote note)
        {
            target.Add(new MissingEndNoteInfo
            {
                Lane = lane,
                Time = note.Time,
                NoteType = note.NoteType.ToString()
            });
        }
    }
}
