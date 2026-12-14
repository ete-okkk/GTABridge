using System;
using System.Threading;
using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// Thread, clock and pool plumbing shared by the whole <c>GTABridge.Gameplay</c> layer.
    /// It is internal on purpose: a mod should never need to call it.
    /// </summary>
    internal static class GameplayRuntime
    {
        private static volatile int _gameThreadId;

        // Only a real game event sets this. EnsureGameThread also adopts the first caller (so
        // pure C# tests keep working), but that adoption must NOT make the runtime think the
        // engine is alive: a test host has no gta-vc.exe behind the hardcoded addresses, and
        // reading them is an uncatchable access violation.
        private static volatile bool _attached;

        static GameplayRuntime()
        {
            // These events run on the game thread. The first one to fire tells us which thread
            // owns the native calls; after that, an off-thread command is a bug we can report.
            // InitGame (new game) and RestartGame (loaded save) fire before the first tick, so
            // the layer is attached when Main starts; GameProcess covers the rest.
            GameEvents.InitGame += CaptureGameThread;
            GameEvents.RestartGame += CaptureGameThread;
            GameEvents.GameProcess += CaptureGameThread;
        }

        /// <summary>
        /// Forces the subscription to the game events before the session starts. It is called by
        /// <c>Main.Init</c> when loading the plugins: without it, the first use of the layer (the
        /// first <c>OnTick</c>) would arrive after <c>InitGame</c>/<c>RestartGame</c> and the
        /// runtime would believe there is no game until the <c>GameProcess</c> of that frame,
        /// which runs after the tick. It is internal: a mod does not need to call it.
        /// </summary>
        internal static void Attach()
        {
        }

        private static void CaptureGameThread()
        {
            if (_gameThreadId == 0)
                _gameThreadId = Thread.CurrentThread.ManagedThreadId;
            _attached = true;
        }

        /// <summary>
        /// True once a real game event has told the runtime which thread owns the engine.
        /// Pure C# tests stay unattached and never call game memory by accident: adopting a
        /// thread (see <see cref="EnsureGameThread"/>) only enables the thread check.
        /// </summary>
        public static bool IsAttached
        {
            get { return _attached; }
        }

        /// <summary>
        /// True when the caller is the thread that owns the game calls. False before the first
        /// game event (the owner is still unknown), which keeps a pure C# test from running
        /// native code inline by mistake.
        /// </summary>
        public static bool IsGameThread
        {
            get
            {
                int owner = _gameThreadId;
                return owner != 0 && owner == Thread.CurrentThread.ManagedThreadId;
            }
        }

        /// <summary>
        /// Fails (Debug) or warns once (Release) when a native game call comes from a thread
        /// that is not the game thread. Before the first game event the owner is unknown, so
        /// the first caller is adopted: this also keeps the pure C# tests working.
        /// </summary>
        public static void EnsureGameThread()
        {
            int current = Thread.CurrentThread.ManagedThreadId;
            if (_gameThreadId == 0)
            {
                _gameThreadId = current;
                return;
            }

            if (current == _gameThreadId)
                return;

#if DEBUG
            throw GameplayException.OffGameThread("GTABridge.Gameplay");
#else
            Diagnostics.Once("Gameplay.OffThread", LogLevel.Warn,
                "GTABridge.Gameplay: command called from a thread other than the game thread. " +
                "Opcodes and entities must run from OnTick/OnDraw or from a Script.");
#endif
        }

        private static readonly MonotonicClock Clock = new MonotonicClock();

        /// <summary>
        /// Game clock in milliseconds while the runtime is attached to the game; otherwise
        /// <see cref="Environment.TickCount"/>, so a <see cref="Wait"/> can also be unit-tested.
        /// It never goes backwards: loading a save zeroes <c>CTimer</c> and the first game event
        /// switches the source, and a <see cref="Wait"/> that crossed either jump used to hang
        /// for the whole old value (see §5.34 of docs/gameplay-implementacion.md).
        /// </summary>
        public static int NowMilliseconds
        {
            get { return Clock.Read(_attached ? CTimer.TimeInMilliseconds : Environment.TickCount); }
        }

        /// <summary>
        /// Turns a clock that jumps backwards into a monotonically growing one, by remembering
        /// how much it fell and adding that to every later reading.
        /// </summary>
        internal sealed class MonotonicClock
        {
            private int _last;
            private int _offset;

            public int Read(int raw)
            {
                if (raw < _last)
                    _offset += _last - raw;

                _last = raw;
                return raw + _offset;
            }
        }

        /// <summary>Pointer for an SCM ped handle, trying both handle layouts used by the builds.</summary>
        public static CPed ResolvePed(int handle)
        {
            if (handle < 0)
                return null;

            CPool pool = CPools.PedPool;
            if (pool == null)
                return null;

            IntPtr pointer = pool.GetAtRef(handle);
            if (pointer == IntPtr.Zero && handle < pool.m_nSize)
                pointer = pool.GetAt(handle);

            return pointer != IntPtr.Zero ? new CPed(pointer) : null;
        }

        /// <summary>Pointer for an SCM vehicle handle, trying both handle layouts used by the builds.</summary>
        public static CVehicle ResolveVehicle(int handle)
        {
            if (handle < 0)
                return null;

            CPool pool = CPools.VehiclePool;
            if (pool == null)
                return null;

            IntPtr pointer = pool.GetAtRef(handle);
            if (pointer == IntPtr.Zero && handle < pool.m_nSize)
                pointer = pool.GetAt(handle);

            return pointer != IntPtr.Zero ? new CVehicle(pointer) : null;
        }

        /// <summary>Pointer for an SCM object handle, trying both handle layouts used by the builds.</summary>
        public static CObject ResolveObject(int handle)
        {
            if (handle < 0)
                return null;

            CPool pool = CPools.ObjectPool;
            if (pool == null)
                return null;

            IntPtr pointer = pool.GetAtRef(handle);
            if (pointer == IntPtr.Zero && handle < pool.m_nSize)
                pointer = pool.GetAt(handle);

            return pointer != IntPtr.Zero ? new CObject(pointer) : null;
        }

        /// <summary>SCM handle for a live object, or -1 when the pointer is not in the pool.</summary>
        public static int HandleFor(CObject obj)
        {
            if (obj == null || !obj.IsValid)
                return -1;
            CPool pool = CPools.ObjectPool;
            return pool == null ? -1 : pool.GetRef((IntPtr)obj.BaseAddress);
        }

        /// <summary>SCM handle for a live ped, or -1 when the pointer is not in the pool.</summary>
        public static int HandleFor(CPed ped)
        {
            if (ped == null || !ped.IsValid)
                return -1;
            CPool pool = CPools.PedPool;
            return pool == null ? -1 : pool.GetRef((IntPtr)ped.BaseAddress);
        }

        /// <summary>SCM handle for a live vehicle, or -1 when the pointer is not in the pool.</summary>
        public static int HandleFor(CVehicle vehicle)
        {
            if (vehicle == null || !vehicle.IsValid)
                return -1;
            CPool pool = CPools.VehiclePool;
            return pool == null ? -1 : pool.GetRef((IntPtr)vehicle.BaseAddress);
        }

        /// <summary>
        /// World the layer is working in. It is <see cref="GameEvents.GameGeneration"/>: a new
        /// game or a loaded save bumps it, and every handle wrapper remembers the value it was
        /// created with.
        /// </summary>
        internal static int WorldGeneration
        {
            get { return GameEvents.GameGeneration; }
        }

        /// <summary>
        /// True while a wrapper created in <paramref name="generation"/> still belongs to the
        /// live world. A save load rebuilds the pools, so an old handle can point at the same
        /// slot and address but a different entity; the generation is what tells them apart.
        /// Pure C# tests (not attached) skip the check, since they never load a world.
        /// </summary>
        internal static bool IsCurrentWorld(int generation)
        {
            return !_attached || generation == GameEvents.GameGeneration;
        }
    }
}
