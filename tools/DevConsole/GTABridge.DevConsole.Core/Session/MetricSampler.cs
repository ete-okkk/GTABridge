using System;
using System.Collections.Generic;
using System.Globalization;
using GTABridge.DevConsole.Core.Formatting;
using GTABridge.DevConsole.Core.Protocol;

namespace GTABridge.DevConsole.Core.Session
{
    /// <summary>
    /// Keeps a small ring of numeric samples per metric so the viewer can draw a sparkline
    /// next to the latest value. Non-numeric metrics are kept in the latest-value table but
    /// do not produce samples.
    /// </summary>
    public sealed class MetricSampler
    {
        public const int DefaultCapacity = 60;
        private readonly object _sync = new object();
        private readonly Dictionary<string, List<double>> _samples =
            new Dictionary<string, List<double>>(StringComparer.OrdinalIgnoreCase);

        public MetricSampler(int capacity = DefaultCapacity)
        {
            Capacity = capacity < 2 ? 2 : capacity;
        }

        public int Capacity { get; }

        public bool Add(MetricMessage metric)
        {
            if (metric == null || string.IsNullOrEmpty(metric.Scope) || string.IsNullOrEmpty(metric.Key))
                return false;

            double value;
            if (!double.TryParse(metric.ValueText, NumberStyles.Float, CultureInfo.InvariantCulture, out value) ||
                double.IsNaN(value) || double.IsInfinity(value))
                return false;

            string key = MakeKey(metric.Scope, metric.Key);
            lock (_sync)
            {
                List<double> list;
                if (!_samples.TryGetValue(key, out list))
                {
                    list = new List<double>();
                    _samples[key] = list;
                }
                list.Add(value);
                if (list.Count > Capacity)
                    list.RemoveAt(0);
            }
            return true;
        }

        public double[] GetSamples(string scope, string key)
        {
            if (string.IsNullOrEmpty(scope) || string.IsNullOrEmpty(key))
                return Array.Empty<double>();
            lock (_sync)
            {
                List<double> list;
                return _samples.TryGetValue(MakeKey(scope, key), out list)
                    ? list.ToArray()
                    : Array.Empty<double>();
            }
        }

        public string FormatSparkline(string scope, string key, bool unicode = true)
        {
            double[] values = GetSamples(scope, key);
            if (values.Length < 2)
                return string.Empty;

            double max = 0;
            for (int i = 0; i < values.Length; i++)
            {
                double v = values[i] < 0 ? 0 : values[i];
                if (v > max)
                    max = v;
            }

            var scaled = new int[values.Length];
            if (max <= 0)
                return string.Empty;
            for (int i = 0; i < values.Length; i++)
            {
                double v = values[i] < 0 ? 0 : values[i];
                scaled[i] = (int)Math.Round(v / max * 1000.0);
            }
            return TextFormatting.FormatSparkline(scaled, unicode);
        }

        public void Clear()
        {
            lock (_sync)
                _samples.Clear();
        }

        private static string MakeKey(string scope, string key)
        {
            return (scope ?? string.Empty) + "/" + (key ?? string.Empty);
        }
    }
}
