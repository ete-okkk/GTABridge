using System;
using System.Collections.Generic;

namespace GTASDK
{
    /// <summary>
    /// Raises game events in a way that a single misbehaving plugin can never take
    /// the whole game down: every subscriber of an event is invoked on its own, inside
    /// its own try/catch, and failures are reported instead of crossing the native
    /// boundary (which would crash the process).
    /// </summary>
    public static class PluginEventsManager
    {
        private static readonly object Sync = new object();
        private static readonly HashSet<string> ReportedErrors = new HashSet<string>();
        private static readonly Queue<string> ReportedOrder = new Queue<string>();
        private const int MaxReportedErrors = 50;

        /// <summary>
        /// Invokes every subscriber of <paramref name="handler"/>. Exceptions are caught
        /// and reported per subscriber, so one broken plugin does not hide the events of
        /// the others.
        /// </summary>
        public static void SafeInvoke(Delegate handler, params object[] args)
        {
            if (handler == null)
                return;

            Delegate[] subscribers = handler.GetInvocationList();
            for (int i = 0; i < subscribers.Length; i++)
            {
                try
                {
                    subscribers[i].DynamicInvoke(args);
                }
                catch (Exception ex)
                {
                    Exception real = ex is System.Reflection.TargetInvocationException && ex.InnerException != null
                        ? ex.InnerException
                        : ex;
                    Report(subscribers[i].Method.DeclaringType != null
                            ? subscribers[i].Method.DeclaringType.FullName
                            : subscribers[i].Method.Name,
                        real);
                }
            }
        }

        /// <summary>
        /// Reports a plugin failure. Goes to the log file and to the console (if the SDK
        /// allocated one). Repeated identical errors are de-duplicated so a failure on
        /// every frame does not flood the log.
        /// </summary>
        public static void Report(object source, Exception error)
        {
            if (error == null)
                return;

            ReportMessage(string.Format("[GTASDK.NET] {0}: {1}", source, error), true);
        }

        /// <summary>Reports an informational message raised by the SDK itself.</summary>
        public static void Report(object source, string message)
        {
            ReportMessage(string.Format("[GTASDK.NET] {0}: {1}", source, message), false);
        }

        private static void ReportMessage(string message, bool isError)
        {
            lock (Sync)
            {
                if (!ReportedErrors.Add(message))
                    return;

                ReportedOrder.Enqueue(message);

                // Evict the OLDEST message. The previous implementation removed the one
                // that had just been added, which never shrank the set and let the newest
                // error repeat on every frame.
                while (ReportedOrder.Count > MaxReportedErrors)
                    ReportedErrors.Remove(ReportedOrder.Dequeue());
            }

            if (isError)
                Diagnostics.Error(message);
            else
                Diagnostics.Warn(message);
        }
    }
}
