using System;
using System.Collections.Generic;
using System.Linq;
using GTABridge.DevConsole.Core.Protocol;

namespace GTABridge.DevConsole.Core.Session
{
    public enum HistoryEntryKind
    {
        Log,
        Event
    }

    public sealed class HistoryEntry
    {
        public long Seq { get; set; }
        public HistoryEntryKind Kind { get; set; }
        public string Time { get; set; } = string.Empty;
        public string Level { get; set; } = "Info";
        public string Source { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string Detail { get; set; }
        public int Repeat { get; set; } = 1;

        public bool IsError => string.Equals(Level, "Error", StringComparison.OrdinalIgnoreCase);
        public bool IsWarn => string.Equals(Level, "Warn", StringComparison.OrdinalIgnoreCase);
        public bool IsTraceOrDebug =>
            string.Equals(Level, "Trace", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(Level, "Debug", StringComparison.OrdinalIgnoreCase);

        public static HistoryEntry FromLog(LogMessage log)
        {
            return new HistoryEntry
            {
                Seq = log.Seq,
                Kind = HistoryEntryKind.Log,
                Time = log.Time ?? string.Empty,
                Level = log.Level ?? "Info",
                Source = log.Source ?? string.Empty,
                Message = log.Message ?? string.Empty,
                Repeat = log.Repeat < 1 ? 1 : log.Repeat
            };
        }

        public static HistoryEntry FromEvent(EventMessage evt)
        {
            return new HistoryEntry
            {
                Seq = evt.Seq,
                Kind = HistoryEntryKind.Event,
                Time = string.Empty,
                Level = "Event",
                Source = evt.Source ?? string.Empty,
                Message = evt.KindName ?? string.Empty,
                Detail = evt.PayloadJson
            };
        }
    }

    public enum LevelFilter
    {
        All,
        InfoAndAbove,
        WarnAndAbove,
        ErrorsOnly
    }

    public sealed class HistoryFilter
    {
        public LevelFilter Level { get; set; } = LevelFilter.All;
        public string Source { get; set; } = string.Empty;
        public string Text { get; set; } = string.Empty;

        public HistoryFilter Clone()
        {
            return new HistoryFilter { Level = Level, Source = Source, Text = Text };
        }

        public bool Matches(HistoryEntry entry)
        {
            if (entry == null)
                return false;

            if (!string.IsNullOrEmpty(Source) &&
                !string.Equals(entry.Source, Source, StringComparison.OrdinalIgnoreCase))
                return false;

            if (!string.IsNullOrEmpty(Text))
            {
                if (IndexOf(entry.Message, Text) < 0 &&
                    IndexOf(entry.Source, Text) < 0 &&
                    IndexOf(entry.Detail, Text) < 0 &&
                    IndexOf(entry.Time, Text) < 0)
                    return false;
            }

            switch (Level)
            {
                case LevelFilter.ErrorsOnly:
                    return entry.Kind == HistoryEntryKind.Log && entry.IsError;
                case LevelFilter.WarnAndAbove:
                    return entry.Kind == HistoryEntryKind.Log &&
                        (entry.IsWarn || entry.IsError);
                case LevelFilter.InfoAndAbove:
                    if (entry.Kind == HistoryEntryKind.Event)
                        return true;
                    return !entry.IsTraceOrDebug;
                default:
                    return true;
            }
        }

        private static int IndexOf(string haystack, string needle)
        {
            if (string.IsNullOrEmpty(haystack) || string.IsNullOrEmpty(needle))
                return -1;
            return haystack.IndexOf(needle, StringComparison.OrdinalIgnoreCase);
        }
    }

    public sealed class HistoryCounts
    {
        public long TotalAdded { get; set; }
        public int Dropped { get; set; }
        public int Trace { get; set; }
        public int Debug { get; set; }
        public int Info { get; set; }
        public int Warn { get; set; }
        public int Error { get; set; }
        public int Events { get; set; }
        public int Logs => Trace + Debug + Info + Warn + Error;
    }

    public sealed class HistoryQueryResult
    {
        public HistoryEntry[] Entries { get; set; } = Array.Empty<HistoryEntry>();
        public int Matched { get; set; }
        public HistoryCounts Counts { get; set; } = new HistoryCounts();
    }

    /// <summary>
    /// Bounded ring of the viewer's history (default 10,000 entries) plus per-second
    /// activity buckets for the dashboard sparkline. Thread-safe: the pipe reader adds,
    /// the UI reads snapshots.
    /// </summary>
    public sealed class EventHistory
    {
        public const int DefaultCapacity = 10000;
        private const int ActivityBuckets = 120;

        private readonly object _sync = new object();
        private readonly HistoryEntry[] _entries;
        private int _start;
        private int _count;
        private readonly HistoryCounts _counts = new HistoryCounts();
        private readonly long[] _activitySecond = new long[ActivityBuckets];
        private readonly int[] _activityCount = new int[ActivityBuckets];

        public EventHistory(int capacity = DefaultCapacity)
        {
            Capacity = capacity < 1 ? 1 : capacity;
            _entries = new HistoryEntry[Capacity];
        }

        public int Capacity { get; }
        public int Count { get { lock (_sync) return _count; } }

        public HistoryCounts Counts
        {
            get { lock (_sync) return CloneCounts(); }
        }

        public bool AddLog(LogMessage log)
        {
            if (log == null)
                return false;
            return Add(HistoryEntry.FromLog(log));
        }

        public bool AddEvent(EventMessage evt)
        {
            if (evt == null)
                return false;
            return Add(HistoryEntry.FromEvent(evt));
        }

        public bool Add(HistoryEntry entry)
        {
            if (entry == null)
                return false;

            lock (_sync)
            {
                if (_count == Capacity)
                {
                    HistoryEntry old = _entries[_start];
                    Decrement(old);
                    _counts.Dropped++;
                    _entries[_start] = null;
                    _start = (_start + 1) % Capacity;
                    _count--;
                }
                int index = (_start + _count) % Capacity;
                _entries[index] = entry;
                _count++;
                Increment(entry);
                _counts.TotalAdded++;
                BumpActivity();
                return true;
            }
        }

        private void Increment(HistoryEntry entry)
        {
            if (entry.Kind == HistoryEntryKind.Event)
            {
                _counts.Events++;
                return;
            }
            switch ((entry.Level ?? string.Empty).ToLowerInvariant())
            {
                case "trace": _counts.Trace++; break;
                case "debug": _counts.Debug++; break;
                case "warn": _counts.Warn++; break;
                case "error": _counts.Error++; break;
                default: _counts.Info++; break;
            }
        }

        private void Decrement(HistoryEntry entry)
        {
            if (entry == null)
                return;
            if (entry.Kind == HistoryEntryKind.Event)
            {
                if (_counts.Events > 0) _counts.Events--;
                return;
            }
            switch ((entry.Level ?? string.Empty).ToLowerInvariant())
            {
                case "trace": if (_counts.Trace > 0) _counts.Trace--; break;
                case "debug": if (_counts.Debug > 0) _counts.Debug--; break;
                case "warn": if (_counts.Warn > 0) _counts.Warn--; break;
                case "error": if (_counts.Error > 0) _counts.Error--; break;
                default: if (_counts.Info > 0) _counts.Info--; break;
            }
        }

        private HistoryCounts CloneCounts()
        {
            return new HistoryCounts
            {
                TotalAdded = _counts.TotalAdded,
                Dropped = _counts.Dropped,
                Trace = _counts.Trace,
                Debug = _counts.Debug,
                Info = _counts.Info,
                Warn = _counts.Warn,
                Error = _counts.Error,
                Events = _counts.Events
            };
        }

        public HistoryQueryResult Query(HistoryFilter filter = null, int maxEntries = 2000)
        {
            filter = filter ?? new HistoryFilter();
            if (maxEntries < 1)
                maxEntries = 1;

            lock (_sync)
            {
                var matches = new List<HistoryEntry>();
                int matched = 0;
                for (int i = 0; i < _count; i++)
                {
                    HistoryEntry entry = _entries[(_start + i) % Capacity];
                    if (entry == null || !filter.Matches(entry))
                        continue;
                    matched++;
                    matches.Add(entry);
                }

                if (matches.Count > maxEntries)
                    matches.RemoveRange(0, matches.Count - maxEntries);

                return new HistoryQueryResult
                {
                    Entries = matches.ToArray(),
                    Matched = matched,
                    Counts = CloneCounts()
                };
            }
        }

        public HistoryEntry GetByIndex(int index)
        {
            lock (_sync)
            {
                if (index < 0 || index >= _count)
                    return null;
                return _entries[(_start + index) % Capacity];
            }
        }

        public void Clear()
        {
            lock (_sync)
            {
                Array.Clear(_entries, 0, _entries.Length);
                _start = 0;
                _count = 0;
                _counts.Dropped = 0;
                _counts.Trace = _counts.Debug = _counts.Info = _counts.Warn = _counts.Error = _counts.Events = 0;
                Array.Clear(_activitySecond, 0, _activitySecond.Length);
                Array.Clear(_activityCount, 0, _activityCount.Length);
            }
        }

        private void BumpActivity()
        {
            long second = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            int slot = (int)(second % ActivityBuckets);
            if (_activitySecond[slot] != second)
            {
                _activitySecond[slot] = second;
                _activityCount[slot] = 0;
            }
            _activityCount[slot]++;
        }

        /// <summary>Counts added per second for the last <paramref name="seconds"/> whole seconds.</summary>
        public int[] SampleActivity(int seconds)
        {
            if (seconds < 1)
                seconds = 1;
            if (seconds > ActivityBuckets)
                seconds = ActivityBuckets;

            var result = new int[seconds];
            lock (_sync)
            {
                long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                for (int i = 0; i < seconds; i++)
                {
                    long second = now - (seconds - 1 - i);
                    int slot = (int)(second % ActivityBuckets);
                    if (slot < 0) slot += ActivityBuckets;
                    result[i] = _activitySecond[slot] == second ? _activityCount[slot] : 0;
                }
            }
            return result;
        }
    }
}
