using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace GTABridge.SanAndreas
{
    public class SAPlugin
    {
        [DllImport("USER32.dll")]
        static extern short GetKeyState(int nVirtKey);

        [DllImport("kernel32")]
        public static extern bool AllocConsole();

        private static readonly object HookLock = new object();

        /// <summary>Kept so the hook is not garbage collected (EasyHook finalizes it otherwise).</summary>
        private static Memory.HookHandle _tickHook;
        private static Memory.VoidDelegate _originalTick;

        /// <summary>Address of the per-frame update function (San Andreas 1.0 US).</summary>
        private const int TickAddress = 0x4D5D00;
        /// <summary>Boolean telling whether the game is paused.</summary>
        private const int IsPausedAddress = 0xBA67A4;

        public bool IsKeyPressed(Keys key)
        {
            return (GetKeyState((int)key) & 0x8000) != 0;
        }

        /// <summary>
        /// Installs the SDK hooks for San Andreas. Safe to call several times.
        /// </summary>
        public static void PluginInit()
        {
            lock (HookLock)
            {
                if (_tickHook != null)
                    return;
                InstallHooks();
            }
        }

        private static void InstallHooks()
        {
            var hook = Memory.HookEx((IntPtr)TickAddress, new Memory.VoidDelegate(GameTickHook));
            Memory.VoidDelegate original = hook.GetOriginal<Memory.VoidDelegate>();

            _originalTick = original;
            _tickHook = hook;
        }

        private static void GameTickHook()
        {
            // Must run through the trampoline: calling the hooked address again would
            // re-enter this handler forever.
            if (_originalTick != null)
                _originalTick();

            if (Memory.Read1bBool(IsPausedAddress) == false)
                PluginEventsManager.SafeInvoke(GameTicking);
        }

        public Scripting Command = new Scripting();

        // Events
        public delegate void GameTickingHanlder();
        public static event GameTickingHanlder GameTicking;
    }
}
