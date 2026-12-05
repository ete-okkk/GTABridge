using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace GTABridge
{
    /// <summary>
    /// Caches the delegates created by <see cref="Memory.CallFunction{TDelegate}(int)"/>.
    ///
    /// <para>
    /// <see cref="Marshal.GetDelegateForFunctionPointer{TDelegate}(IntPtr)"/> builds a new
    /// delegate (plus its marshalling stub) on <b>every</b> call. The wrappers that are used
    /// from the per-frame events (<c>CFont.PrintString</c>, <c>CFont.GetStringWidth</c>,
    /// <c>CWorld.*</c>, <c>CPed.FindPlayerPed</c>, <c>CSprite2d.DrawRect</c>...) went through
    /// it each frame, which produced managed garbage the GC had to collect while the game was
    /// running. The target address only changes when a different function is called, so a
    /// one-entry-per-function cache removes the allocation without changing any signature.
    /// </para>
    /// <para>
    /// The cache is per thread and per delegate type (a static field of a generic type is
    /// unique for that instantiation). Each entry is a delegate to a fixed code address,
    /// valid for the lifetime of the process.
    /// </para>
    /// </summary>
    internal static class FunctionPointerCache<TDelegate> where TDelegate : Delegate
    {
        /// <summary>Upper bound of distinct addresses cached per thread and delegate type.</summary>
        private const int MaxEntries = 256;

        [ThreadStatic]
        private static Dictionary<int, TDelegate> _cache;

        public static TDelegate GetOrCreate(int address)
        {
            Dictionary<int, TDelegate> cache = _cache;
            if (cache == null)
            {
                cache = new Dictionary<int, TDelegate>();
                _cache = cache;
            }

            TDelegate function;
            if (cache.TryGetValue(address, out function))
                return function;

            function = Marshal.GetDelegateForFunctionPointer<TDelegate>((IntPtr)address);

            // Bounded: the wrappers use constant addresses, but a computed one must not make
            // the cache grow without limit. Starting over costs a few allocations.
            if (cache.Count >= MaxEntries)
                cache.Clear();

            cache[address] = function;
            return function;
        }

        /// <summary>Drops the cache of the current thread (used by tests and diagnostics).</summary>
        public static void Clear()
        {
            if (_cache != null)
                _cache.Clear();
        }
    }
}
