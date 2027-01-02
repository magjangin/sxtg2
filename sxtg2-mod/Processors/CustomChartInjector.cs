using System;
using System.Collections.Generic;
using MelonLoader;
using RhythmGame;
using sxtg2.Loaders;

namespace sxtg2.Processors
{
    public static class CustomChartInjector
    {
        private const float DefaultBpm = 150f;
        private const float MinBpm = 1f;
        // 비정상 STOP·극단 길이 롱노트가 HoldNote.FinishHoldNote에서 수억 개 틱 배열을 할당(OOM)하지 않게 막는 상한.
        private const int MaxHoldTicks = 100000;
        private static BmsParser.ParseResult _parsedChart;

        public static void SetParsedChart(BmsParser.ParseResult chart)
        {
            _parsedChart = chart;
        }

        public static void InjectBmsNotesToLaneData(SXGTData data)
        {
            if (data == null || data.laneData == null)
            {
                MelonLogger.Warning("[CustomChartInjector] SXGTData 또는 laneData가 null입니다.");
                return;
            }

            if (_parsedChart?.Notes == null || _parsedChart.Notes.Count == 0)
            {
                MelonLogger.Warning("[CustomChartInjector] 파싱된 노트가 없습니다.");
                return;
            }

            try
            {
                ClearLaneData(data);

                float bpm = ResolveEffectiveBpm(_parsedChart.BaseBpm);
                PopulateLanes(data, bpm, out int totalNotes, out int totalNoteWithTicks);
                SortLanes(data);
                ApplyChartStats(data, bpm, totalNotes, totalNoteWithTicks);

                MelonLogger.Msg(
                    $"[CustomChartInjector] {_parsedChart.Notes.Count}개 주입, " +
                    $"totalNotes={totalNotes}, totalNoteWithTicks={totalNoteWithTicks}, BPM={bpm}");
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"[CustomChartInjector] 노트 주입 실패: {ex}");
            }
        }

        private static float ResolveEffectiveBpm(float baseBpm) =>
            baseBpm >= MinBpm && !float.IsNaN(baseBpm) && !float.IsInfinity(baseBpm)
                ? baseBpm
                : DefaultBpm;

        private static void PopulateLanes(SXGTData data, float bpm, out int totalNotes, out int totalNoteWithTicks)
        {
            totalNotes = 0;
            totalNoteWithTicks = 0;

            foreach (var parsedNote in _parsedChart.Notes)
            {
                Note note = CreateNote(parsedNote, bpm);
                if (note == null || !data.laneData.TryGetValue(parsedNote.Lane, out var lane) || lane == null)
                    continue;

                lane.Add(note);

                if (parsedNote.Lane == 9 || parsedNote.Lane == 10)
                    continue;

                totalNotes++;
                totalNoteWithTicks++;

                if (note is HoldNote holdNote &&
                    (holdNote.nColor == NoteColor.BLUE || holdNote.nColor == NoteColor.RED))
                {
                    totalNoteWithTicks += holdNote.tickLength;
                }
            }
        }

        private static void SortLanes(SXGTData data)
        {
            foreach (var lane in data.laneData.Values)
            {
                lane?.Sort((left, right) => left.timing.CompareTo(right.timing));
            }
        }

        private static void ApplyChartStats(SXGTData data, float bpm, int totalNotes, int totalNoteWithTicks)
        {
            if (data.bpm != null)
            {
                data.bpm.Clear();
                data.bpm.Add(bpm);
            }
            data.totalNotes = totalNotes;
            data.totalNoteWithTicks = totalNoteWithTicks;
            data.scorePerNote = totalNotes > 0 ? data.maxScore / totalNotes : 0f;
        }

        private static void ClearLaneData(SXGTData data)
        {
            if (data.laneData != null)
            {
                foreach (var lane in data.laneData.Values)
                {
                    lane?.Clear();
                }
            }

            if (data.unfinished != null && data.unfinished.Count > 0)
            {
                foreach (var laneNumber in new List<int>(data.unfinished.Keys))
                {
                    data.unfinished[laneNumber] = null;
                }
            }
        }

        private static Note CreateNote(BmsParser.ParsedNote parsedNote, float bpm)
        {
            switch (parsedNote.NoteType)
            {
                case BmsParser.NoteType.Normal:
                    return CreateShortNote(parsedNote);

                case BmsParser.NoteType.Long:
                    return CreateHoldOrOpenNote(parsedNote, bpm, fallbackToShortNote: true);

                case BmsParser.NoteType.Open:
                    return CreateHoldOrOpenNote(parsedNote, bpm, fallbackToShortNote: false);

                default:
                    return null;
            }
        }

        private static ShortNote CreateShortNote(BmsParser.ParsedNote parsedNote) =>
            new ShortNote(parsedNote.Time, parsedNote.Lane)
            {
                nColor = ResolveColor(parsedNote)
            };

        private static Note CreateHoldOrOpenNote(BmsParser.ParsedNote parsedNote, float bpm, bool fallbackToShortNote)
        {
            if (parsedNote.Length <= 0f || !IsSafeHoldDuration(parsedNote.Length, bpm))
            {
                if (parsedNote.Length > 0f)
                {
                    string action = fallbackToShortNote ? "일반 노트로 변환합니다" : "건너뜁니다";
                    string kind = fallbackToShortNote ? "롱노트" : "Open 노트";
                    MelonLogger.Warning($"[CustomChartInjector] 비정상 {kind} 길이({parsedNote.Length}, BPM {bpm})를 감지해 {action} (OOM 방지).");
                }
                return fallbackToShortNote ? CreateShortNote(parsedNote) : null;
            }

            var holdNote = new HoldNote(parsedNote.Time, parsedNote.Lane)
            {
                nColor = ResolveColor(parsedNote),
                nAction = NoteAction.NONE
            };
            holdNote.FinishHoldNote(parsedNote.Length, bpm);
            return holdNote;
        }

        private static bool IsSafeHoldDuration(float dur, float bpm)
        {
            if (float.IsNaN(dur) || float.IsInfinity(dur) || dur <= 0f)
                return false;
            if (float.IsNaN(bpm) || float.IsInfinity(bpm) || bpm < MinBpm)
                return false;

            double step = 60.0 / bpm / 4.0;
            double estimatedTicks = (dur - 3.0 * step) / step;
            return !double.IsNaN(estimatedTicks) && !double.IsInfinity(estimatedTicks) && estimatedTicks <= MaxHoldTicks;
        }

        private static NoteColor ResolveColor(BmsParser.ParsedNote note)
        {
            if (note.NoteType == BmsParser.NoteType.Open)
                return NoteColor.OPEN;

            return note.Lane == 4 || note.Lane == 5
                ? NoteColor.RED
                : NoteColor.BLUE;
        }
    }
}
