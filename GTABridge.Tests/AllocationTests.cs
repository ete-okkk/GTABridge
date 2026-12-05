using System;
using System.Runtime.InteropServices;
using GTABridge;
using Xunit;
using Xunit.Abstractions;

namespace GTABridge.Tests
{
    /// <summary>
    /// The per-frame dispatch must not allocate. Every event of the catalog
    /// (<c>GameTicking</c>, <c>GameProcess</c>, <c>Draw</c>, <c>DrawHud</c>,
    /// <c>ProcessScripts</c>...) is raised once per frame, and the previous implementation
    /// called <see cref="Delegate.GetInvocationList"/> on each raise, allocating a new array
    /// per event and per frame. That garbage is collected on the game thread, which shows up
    /// as a hitch (and, on old machines, as a real stutter).
    ///
    /// <para>
    /// These tests measure managed allocation of the current thread
    /// (<see cref="GC.GetAllocatedBytesForCurrentThread"/>) around a tight loop; the
    /// <see cref="InvocationListCache"/> is a per-thread cache, so the measurement is
    /// deterministic once the first raise has filled it.
    /// </para>
    /// </summary>
    public class AllocationTests
    {
        private readonly ITestOutputHelper _output;

        public AllocationTests(ITestOutputHelper output)
        {
            _output = output;
        }

        /// <summary>Total bytes allocated by the current thread so far.</summary>
        private static long AllocatedBytes()
        {
#if NET48
            return GC.GetAllocatedBytesForCurrentThread();
#else
            return GC.GetTotalAllocatedBytes(false);
#endif
        }

        [Fact]
        public void PerFrameEventDispatchDoesNotAllocate()
        {
            int hits = 0;
            GameEventHandler first = delegate { hits++; };
            GameEventHandler second = delegate { hits++; };
            GameEventHandler third = delegate { hits++; };
            GameEventHandler handler = first + second + third;

            // First raise fills the cache: that allocation is expected and bounded.
            GameEvents.RaiseEvent(handler);
            Assert.Equal(3, hits);

            const int Raises = 10000;
            long before = AllocatedBytes();
            for (int i = 0; i < Raises; i++)
                GameEvents.RaiseEvent(handler);
            long allocated = AllocatedBytes() - before;

            Assert.Equal(3 * (Raises + 1), hits);
            _output.WriteLine("GameEvents.RaiseEvent: {0} bytes en {1} eventos ({2:F3} B/evento)",
                allocated, Raises, allocated / (double)Raises);

            // A single missed cache would be 32 bytes/event (the array) -> 320 KB. This gate
            // leaves room for JIT/runtime noise but fails on any per-raise array.
            Assert.True(allocated < Raises * 4,
                "GameEvents.RaiseEvent asigno " + allocated + " bytes en " + Raises + " eventos.");
        }

        [Fact]
        public void PluginEventsManagerDispatchDoesNotAllocate()
        {
            int hits = 0;
            GameEventHandler first = delegate { hits++; };
            GameEventHandler second = delegate { hits++; };
            GameEventHandler third = delegate { hits++; };
            GameEventHandler handler = first + second + third;

            PluginEventsManager.SafeInvoke(handler);
            Assert.Equal(3, hits);

            const int Invokes = 10000;
            long before = AllocatedBytes();
            for (int i = 0; i < Invokes; i++)
                PluginEventsManager.SafeInvoke(handler);
            long allocated = AllocatedBytes() - before;

            Assert.Equal(3 * (Invokes + 1), hits);
            _output.WriteLine("PluginEventsManager.SafeInvoke: {0} bytes en {1} invocaciones ({2:F3} B/invocacion)",
                allocated, Invokes, allocated / (double)Invokes);

            Assert.True(allocated < Invokes * 4,
                "PluginEventsManager.SafeInvoke asigno " + allocated + " bytes en " + Invokes + " invocaciones.");
        }

        [Fact]
        public void CachedInvocationListTracksSubscriptions()
        {
            int first = 0, second = 0;
            GameEventHandler a = delegate { first++; };
            GameEventHandler b = delegate { second++; };

            // Fills the cache with "a".
            GameEvents.RaiseEvent(a);
            Assert.Equal(1, first);
            Assert.Equal(0, second);

            // Adding a subscriber creates a different delegate instance, so the cache must
            // not return the stale list (this is the bug a naive cache would introduce).
            GameEvents.RaiseEvent(a + b);
            Assert.Equal(2, first);
            Assert.Equal(1, second);

            GameEvents.RaiseEvent(b);
            Assert.Equal(2, first);
            Assert.Equal(2, second);

            GameEvents.RaiseEvent(a);
            Assert.Equal(3, first);
            Assert.Equal(2, second);
        }

        [Fact]
        public void CachedInvocationListKeepsTheErrorIsolation()
        {
            int raised = 0;
            GameEventHandler broken = delegate { throw new InvalidOperationException("boom"); };
            GameEventHandler healthy = delegate { raised++; };
            GameEventHandler handler = broken + healthy;

            // Twice: the cache must not turn the isolated failure into a shared one.
            GameEvents.RaiseEvent(handler);
            GameEvents.RaiseEvent(handler);

            Assert.Equal(2, raised);
        }

        [UnmanagedFunctionPointer(CallingConvention.Winapi)]
        private delegate uint NoArgUIntFn();

        [DllImport("kernel32", CharSet = CharSet.Ansi, ExactSpelling = true)]
        private static extern IntPtr GetModuleHandleA(string moduleName);

        [DllImport("kernel32", CharSet = CharSet.Ansi, ExactSpelling = true)]
        private static extern IntPtr GetProcAddress(IntPtr module, string procName);

        private static int LoadKernelAddress(string name)
        {
            IntPtr address = GetProcAddress(GetModuleHandleA("kernel32.dll"), name);
            Assert.NotEqual(IntPtr.Zero, address);
            return address.ToInt32();
        }

        [Fact]
        public void CallFunctionCachesTheMarshallingDelegate()
        {
            // A real native function: the same path a wrapper of the game takes.
            int getTickCount = LoadKernelAddress("GetTickCount");

            Assert.True(Memory.CallFunction<NoArgUIntFn>(getTickCount)() > 0);
            Assert.True(Memory.CallFunction<NoArgUIntFn>(getTickCount)() > 0);

            const int Calls = 10000;
            long before = AllocatedBytes();
            for (int i = 0; i < Calls; i++)
            {
                NoArgUIntFn function = Memory.CallFunction<NoArgUIntFn>(getTickCount);
                if (function() == 0)
                    throw new InvalidOperationException("the cached delegate called the wrong address");
            }
            long allocated = AllocatedBytes() - before;

            _output.WriteLine("Memory.CallFunction: {0} bytes en {1} llamadas ({2:F3} B/llamada)",
                allocated, Calls, allocated / (double)Calls);

            // Without the cache this is a delegate per call (~40 bytes) -> ~400 KB.
            Assert.True(allocated < Calls * 4,
                "Memory.CallFunction asigno " + allocated + " bytes en " + Calls + " llamadas.");
        }

        [Fact]
        public void CallVirtualFunctionReadsTheSlotAndCachesByTarget()
        {
            int getTickCount = LoadKernelAddress("GetTickCount");
            int getCurrentProcessId = LoadKernelAddress("GetCurrentProcessId");

            // CallVirtualFunction receives the address of the object's vtable pointer field
            // (like CEntity._vtable = BaseAddress + 0), so the fake object points at the table.
            IntPtr fakeObject = Marshal.AllocHGlobal(4);
            IntPtr vtable = Marshal.AllocHGlobal(4 * 4);
            try
            {
                Memory.WriteInt32(fakeObject.ToInt32(), vtable.ToInt32());

                Memory.WriteInt32(vtable.ToInt32(), getTickCount);
                Assert.True(Memory.CallVirtualFunction<NoArgUIntFn>(fakeObject.ToInt32(), 0)() > 0);
                Assert.True(Memory.CallVirtualFunction<NoArgUIntFn>(fakeObject.ToInt32(), 0)() > 0);

                // A patched vtable slot must be honoured: the slot is re-read on every call and
                // only the delegate is cached (keyed by its target address).
                Memory.WriteInt32(vtable.ToInt32(), getCurrentProcessId);
                Assert.Equal((uint)System.Diagnostics.Process.GetCurrentProcess().Id,
                    Memory.CallVirtualFunction<NoArgUIntFn>(fakeObject.ToInt32(), 0)());
            }
            finally
            {
                Marshal.FreeHGlobal(vtable);
                Marshal.FreeHGlobal(fakeObject);
            }
        }
    }
}
