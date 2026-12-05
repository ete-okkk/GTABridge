using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace GTABridge
{
    /// <summary>
    /// Caches the invocation list of an event delegate.
    ///
    /// <para>
    /// <see cref="Delegate.GetInvocationList"/> allocates a new array on every call. The
    /// per-frame events (<c>GameProcess</c>, <c>Draw</c>, <c>DrawHud</c>,
    /// <c>ProcessScripts</c>, <c>GameTicking</c>...) were calling it once per frame and per
    /// event, which produced garbage on the game thread for no reason: a delegate is
    /// immutable, so <b>the instance itself</b> is a sound cache key. It only changes when
    /// a subscriber is added or removed, and at that point the entry is simply replaced.
    /// </para>
    /// <para>
    /// The cache is per thread (the game thread is the only one that raises events) and
    /// bounded: a plugin that keeps rebuilding handlers cannot leak entries. A miss falls
    /// back to <see cref="Delegate.GetInvocationList"/>, which is what happened before.
    /// </para>
    /// </summary>
    internal static class InvocationListCache
    {
        /// <summary>Upper bound of cached delegates (each entry is a delegate + its array).</summary>
        private const int MaxEntries = 128;

        private sealed class ReferenceComparer : IEqualityComparer<Delegate>
        {
            public static readonly ReferenceComparer Instance = new ReferenceComparer();

            public bool Equals(Delegate x, Delegate y)
            {
                return ReferenceEquals(x, y);
            }

            public int GetHashCode(Delegate obj)
            {
                return RuntimeHelpers.GetHashCode(obj);
            }
        }

        [ThreadStatic]
        private static Dictionary<Delegate, Delegate[]> _cache;

        /// <summary>
        /// Returns the subscribers of <paramref name="handlers"/> without allocating when the
        /// same delegate (same subscription state) was already seen on this thread.
        /// </summary>
        public static Delegate[] Get(Delegate handlers)
        {
            Dictionary<Delegate, Delegate[]> cache = _cache;
            if (cache == null)
            {
                cache = new Dictionary<Delegate, Delegate[]>(ReferenceComparer.Instance);
                _cache = cache;
            }

            Delegate[] subscribers;
            if (cache.TryGetValue(handlers, out subscribers))
                return subscribers;

            subscribers = handlers.GetInvocationList();

            // Bounded: on overflow start over rather than growing without limit. The events
            // alive at any moment are a handful, so a reset costs at most a few allocations.
            if (cache.Count >= MaxEntries)
                cache.Clear();

            cache[handlers] = subscribers;
            return subscribers;
        }

        /// <summary>Drops the cache of the current thread (used by tests and diagnostics).</summary>
        public static void Clear()
        {
            if (_cache != null)
                _cache.Clear();
        }
    }
}
