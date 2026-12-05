using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace GTABridge.ViceCity
{
    public class VCPlugin
    {
        [DllImport("kernel32")]
        public static extern bool AllocConsole();

        private static readonly object HookLock = new object();

        /// <summary>Kept so the hook is not garbage collected (EasyHook finalizes it otherwise).</summary>
        private static Memory.HookHandle _tickHook;
        private static Memory.VoidDelegate _originalTick;

        /// <summary>Address of CutSceneMgr::Update (Vice City 1.0 EN), called once per frame.</summary>
        private const int TickAddress = 0x405FA0;
        /// <summary>Boolean telling whether the game is paused.</summary>
        private const int IsPausedAddress = 0x869668;

        /// <summary>
        /// True while the key is down. Backed by the keyboard state of the game itself
        /// (<c>CPad.NewKeyState</c>, sampled once per frame by <see cref="GameEvents"/>), so it
        /// reports what the game sees; when the event catalog could not install its hooks it
        /// degrades to a live read of the Windows key state.
        /// </summary>
        public bool IsKeyPressed(Keys key)
        {
            return GameEvents.IsKeyDown(key);
        }

        /// <summary>
        /// True only on the frame the key went down (no repeats): the edge the game reacts to.
        /// Use this for one-shot actions (spawning, toggles) instead of <see cref="IsKeyPressed"/>.
        /// </summary>
        public bool IsKeyJustPressed(Keys key)
        {
            return GameEvents.IsKeyJustPressed(key);
        }

        /// <summary>True only on the frame the key was released.</summary>
        public bool IsKeyJustReleased(Keys key)
        {
            return GameEvents.IsKeyJustReleased(key);
        }

        /// <summary>
        /// Installs the SDK hooks for Vice City. Safe to call several times: the hook is
        /// only installed once no matter how many plugins are loaded (installing it per
        /// plugin would fire <see cref="GameTicking"/> once per plugin on every tick).
        /// </summary>
        public static void PluginInit()
        {
            lock (HookLock)
            {
                if (_tickHook != null)
                    return;

                // The event catalog samples the keyboard once per frame from CGame::Process;
                // give it the keyboard buffers of the game so plugins see the same input.
                GameEvents.SetKeySampler(CPad.IsKeyDown);

                InstallHooks();

                // Bring the D3D8 overlay up on its own thread: the renderer does not exist yet at
                // this point, and installing an EasyHook detour from inside another hook could
                // block on EasyHook's ACL barrier.
                StartD3DOverlay();
            }
        }

        private static Thread _d3dThread;

        private static void StartD3DOverlay()
        {
            if (_d3dThread != null)
                return;

            _d3dThread = new Thread(D3DOverlayLoop)
            {
                IsBackground = true,
                Name = "GTABridge.D3D8Overlay"
            };
            _d3dThread.Start();
        }

        private static void D3DOverlayLoop()
        {
            // The overlay is disabled by default (see D3D8Overlay.RuntimeEnabled) because hooking
            // the D3D8 device methods interferes with renderer mods such as Windowed Mode.
            if (!D3D8Overlay.RuntimeEnabled)
            {
                PluginEventsManager.Report("D3D8Overlay",
                    "disabled by default; renderer hooks not installed. " +
                    "Set GTABRIDGE_D3D8_OVERLAY=1 or create d3d8_overlay.on next to GTABridge.dll to enable it.");
                return;
            }

            // Wait for the renderer to create its device, then install the vtable hooks once.
            while (!D3D8Overlay.Installed)
            {
                if (D3D8Overlay.GetDevice() != IntPtr.Zero)
                    D3D8Overlay.TryInstall();
                Thread.Sleep(100);
            }
        }

        private static void InstallHooks()
        {
            // The hook replaces the game function, so the handler must forward the call
            // to the original through the EasyHook trampoline, otherwise CutSceneMgr::Update
            // would simply stop running.
            var hook = Memory.HookEx((IntPtr)TickAddress, new Memory.VoidDelegate(GameTickHook));
            Memory.VoidDelegate original = hook.GetOriginal<Memory.VoidDelegate>();

            _originalTick = original;
            _tickHook = hook;
        }

        private static void GameTickHook()
        {
            if (_originalTick != null)
                _originalTick();

            // Skip the event while the game is paused.
            if (Memory.Read1bBool(IsPausedAddress) == false)
                GameEvents.RaiseEvent(GameTicking);
        }

        public Scripting Command = new Scripting();

        // Events
        public delegate void GameTickingHanlder();
        public static event GameTickingHanlder GameTicking;
    }
}
