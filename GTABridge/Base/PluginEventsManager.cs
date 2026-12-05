using System;
using System.Collections.Generic;
using System.Reflection;

namespace GTABridge
{
    /// <summary>
    /// Raises game events in a way that a single misbehaving plugin can never take
    /// the whole game down: every subscriber of an event is invoked on its own, inside
    /// its own try/catch, and failures are reported instead of crossing the native
    /// boundary (which would crash the process).
    ///
    /// <para>
    /// The parameterless and keyboard overloads exist for the per-frame paths: they call
    /// the subscriber directly instead of going through <see cref="Delegate.DynamicInvoke(object[])"/>,
    /// which allocates an argument array, boxes every value and reflects on the method on
    /// every call. The generic overload is kept for one-off events.
    /// </para>
    /// </summary>
    public static class PluginEventsManager
    {
        private static readonly object Sync = new object();
        private static readonly HashSet<string> ReportedErrors = new HashSet<string>();
        private static readonly Queue<string> ReportedOrder = new Queue<string>();
        private const int MaxReportedErrors = 50;

        /// <summary>
        /// Invokes every subscriber of a parameterless event (the per-frame hot path).
        /// Exceptions are caught and reported per subscriber, so one broken plugin does not
        /// hide the events of the others.
        /// </summary>
        public static void SafeInvoke(GameEventHandler handler)
        {
            if (handler == null)
                return;

            Delegate[] subscribers = InvocationListCache.Get(handler);
            for (int i = 0; i < subscribers.Length; i++)
            {
                try
                {
                    ((GameEventHandler)subscribers[i])();
                }
                catch (Exception ex)
                {
                    ReportSubscriber(subscribers[i], ex);
                }
            }
        }

        /// <summary>Invokes every subscriber of the keyboard event without reflection.</summary>
        public static void SafeInvoke(KeyboardEventHandler handler, int keyCode, bool up)
        {
            if (handler == null)
                return;

            Delegate[] subscribers = InvocationListCache.Get(handler);
            for (int i = 0; i < subscribers.Length; i++)
            {
                try
                {
                    ((KeyboardEventHandler)subscribers[i])(keyCode, up);
                }
                catch (Exception ex)
                {
                    ReportSubscriber(subscribers[i], ex);
                }
            }
        }

        /// <summary>
        /// Invokes every subscriber of <paramref name="handler"/> with the given arguments.
        /// Kept for events that carry arbitrary arguments; prefer the typed overloads on the
        /// per-frame paths.
        /// </summary>
        public static void SafeInvoke(Delegate handler, params object[] args)
        {
            if (handler == null)
                return;

            Delegate[] subscribers = InvocationListCache.Get(handler);
            for (int i = 0; i < subscribers.Length; i++)
            {
                try
                {
                    subscribers[i].DynamicInvoke(args);
                }
                catch (Exception ex)
                {
                    ReportSubscriber(subscribers[i], ex);
                }
            }
        }

        private static void ReportSubscriber(Delegate subscriber, Exception ex)
        {
            Exception real = ex is TargetInvocationException && ex.InnerException != null
                ? ex.InnerException
                : ex;
            Report(subscriber.Method.DeclaringType != null
                    ? subscriber.Method.DeclaringType.FullName
                    : subscriber.Method.Name,
                real);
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

            ReportMessage(string.Format("[GTABridge] {0}: {1}", source, error), true);
        }

        /// <summary>Reports an informational message raised by the SDK itself.</summary>
        public static void Report(object source, string message)
        {
            ReportMessage(string.Format("[GTABridge] {0}: {1}", source, message), false);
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
