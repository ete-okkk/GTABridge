using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using GTABridge.DevConsole.Core.Session;

namespace GTABridge.DevConsole.Core.Formatting
{
    public enum UiTone
    {
        Default,
        Muted,
        Accent,
        Info,
        Success,
        Warn,
        Error
    }

    public static class TextFormatting
    {
        private const string UnicodeBars = " ▁▂▃▄▅▆▇█";
        private const string AsciiBars = " .:-=+*#%@";

        public static string FormatSparkline(IReadOnlyList<int> values, bool unicode = true)
        {
            if (values == null || values.Count == 0)
                return string.Empty;

            int max = 1;
            for (int i = 0; i < values.Count; i++)
                if (values[i] > max) max = values[i];

            string bars = unicode ? UnicodeBars : AsciiBars;
            var sb = new StringBuilder(values.Count);
            for (int i = 0; i < values.Count; i++)
            {
                int level = (int)Math.Round(values[i] * (bars.Length - 1) / (double)max);
                if (level < 0) level = 0;
                if (level >= bars.Length) level = bars.Length - 1;
                sb.Append(bars[level]);
            }
            return sb.ToString();
        }

        public static string FormatUptime(long milliseconds)
        {
            if (milliseconds < 0)
                milliseconds = 0;
            TimeSpan time = TimeSpan.FromMilliseconds(milliseconds);
            if (time.TotalHours >= 1)
                return string.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00}:{2:00}",
                    (int)time.TotalHours, time.Minutes, time.Seconds);
            return string.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00}",
                time.Minutes, time.Seconds);
        }

        public static string ShortTime(string time)
        {
            if (string.IsNullOrEmpty(time))
                return "--:--:--";
            // "HH:mm:ss.fff" -> "HH:mm:ss"
            int dot = time.IndexOf('.');
            return dot > 0 ? time.Substring(0, dot) : time;
        }

        public static string LevelBadge(HistoryEntry entry)
        {
            if (entry == null)
                return "INFO ";
            if (entry.Kind == HistoryEntryKind.Event)
                return "EVENT";
            switch ((entry.Level ?? string.Empty).ToLowerInvariant())
            {
                case "trace": return "TRACE";
                case "debug": return "DEBUG";
                case "warn": return "WARN ";
                case "error": return "ERROR";
                default: return "INFO ";
            }
        }

        public static string FormatLine(HistoryEntry entry)
        {
            if (entry == null)
                return string.Empty;

            var sb = new StringBuilder();
            if (entry.Kind == HistoryEntryKind.Event)
            {
                sb.Append("--:--:-- EVENT  ");
                if (!string.IsNullOrEmpty(entry.Source))
                    sb.Append('[').Append(entry.Source).Append("] ");
                sb.Append(entry.Message);
                if (!string.IsNullOrEmpty(entry.Detail))
                    sb.Append(' ').Append(entry.Detail);
            }
            else
            {
                sb.Append(ShortTime(entry.Time)).Append(' ');
                sb.Append(LevelBadge(entry)).Append(' ');
                if (!string.IsNullOrEmpty(entry.Source))
                    sb.Append('[').Append(entry.Source).Append("] ");
                sb.Append(entry.Message);
                if (entry.Repeat > 1)
                    sb.Append(" (x").Append(entry.Repeat.ToString(CultureInfo.InvariantCulture)).Append(')');
            }
            return sb.ToString();
        }

        public static UiTone ToneOf(HistoryEntry entry)
        {
            if (entry == null)
                return UiTone.Default;
            if (entry.Kind == HistoryEntryKind.Event)
                return UiTone.Accent;
            switch ((entry.Level ?? string.Empty).ToLowerInvariant())
            {
                case "error": return UiTone.Error;
                case "warn": return UiTone.Warn;
                case "info": return UiTone.Info;
                case "trace":
                case "debug": return UiTone.Muted;
                default: return UiTone.Default;
            }
        }

        public static string FormatMetric(string scope, string key, string value, string unit,
            string updatedUtc = null)
        {
            var sb = new StringBuilder();
            if (!string.IsNullOrEmpty(scope))
                sb.Append(scope).Append('/');
            sb.Append(key).Append(" = ").Append(value ?? "null");
            if (!string.IsNullOrEmpty(unit))
                sb.Append(' ').Append(unit);
            if (!string.IsNullOrEmpty(updatedUtc))
            {
                int t = updatedUtc.IndexOf('T');
                if (t > 0 && updatedUtc.Length >= t + 9)
                    sb.Append("  @").Append(updatedUtc.Substring(t + 1, 8));
            }
            return sb.ToString();
        }

        public static string Fit(string text, int width)
        {
            if (text == null)
                text = string.Empty;
            if (width <= 0)
                return string.Empty;
            if (text.Length <= width)
                return text.PadRight(width);
            if (width <= 1)
                return text.Substring(0, width);
            return text.Substring(0, width - 1) + "~";
        }

        public static string Truncate(string text, int width)
        {
            if (text == null)
                return string.Empty;
            if (width <= 0)
                return string.Empty;
            if (text.Length <= width)
                return text;
            if (width <= 1)
                return text.Substring(0, width);
            return text.Substring(0, width - 1) + "~";
        }

        public static string FormatLevelFilter(LevelFilter filter)
        {
            switch (filter)
            {
                case LevelFilter.ErrorsOnly: return "solo errores";
                case LevelFilter.WarnAndAbove: return "warn+";
                case LevelFilter.InfoAndAbove: return "info+";
                default: return "todo";
            }
        }
    }
}
