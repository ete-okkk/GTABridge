using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace GTASDK.ViceCity
{
    public class VCPlugin
    {
        [DllImport("USER32.dll")]
        static extern short GetKeyState(int nVirtKey);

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

        public bool IsKeyPressed(Keys key)
        {
            return (GetKeyState((int)key) & 0x8000) != 0;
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
                InstallHooks();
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
                PluginEventsManager.SafeInvoke(GameTicking);
        }

        public Scripting Command = new Scripting();

        // Events
        public delegate void GameTickingHanlder();
        public static event GameTickingHanlder GameTicking;
    }
}
