using System;
using System.Windows.Forms;
using GTABridge;
using GTABridge.ViceCity;

namespace CrashTest
{
    /// <summary>
    /// Phase 0 diagnostics test plugin. <b>It is not part of the SDK</b>: it exists only
    /// to check, in game, that a native failure leaves on disk what it should leave.
    ///
    /// <para><b>Keys</b></para>
    /// <list type="bullet">
    ///   <item><c>Ctrl + F6</c> — calls the address <c>0x00000004</c>: native access violation
    ///   (<c>0xC0000005</c>). <c>logs\crash-&lt;fecha&gt;\</c> must appear with
    ///   <c>dump.dmp</c>, <c>context.txt</c> and <c>session.log</c>, and the last breadcrumb must
    ///   be the one from this plugin.</item>
    ///   <item><c>Ctrl + F7</c> — writes an <c>ERROR</c> and does <b>not</b> crash: it is used to
    ///   check that the breadcrumbs are flushed to the log without having to die.</item>
    /// </list>
    ///
    /// <para>
    /// It also accepts <c>CRASHTEST_AUTO=&lt;segundos&gt;</c>: it crashes on its own after N seconds, so
    /// the dump can be tested without pressing anything (useful in a script).
    /// </para>
    ///
    /// <para>
    /// Outside the game (with a real <c>gta-vc.exe</c>) it is useless; it is deleted when
    /// the test is over.
    /// </para>
    /// </summary>
    [PluginInfo(
        Author = "GTABridge",
        Version = "1.0.0",
        Id = "CrashTest",
        Name = "Crash test",
        Game = "VC",
        Description = "Forces a native AV to verify the minidump and the breadcrumbs.")]
    public class CrashTestPlugin : VCPlugin
    {
        /// <summary>
        /// Instant (<see cref="Environment.TickCount"/>) at which it must crash on its own, or 0.
        /// It is enabled with <c>CRASHTEST_AUTO=&lt;segundos&gt;</c> and exists because injecting keys in
        /// the game is not reliable: VC reads the keyboard through DirectInput, so SendKeys/AppActivate
        /// do not always get through. With this the minidump test can be launched hands-free.
        /// </summary>
        private static readonly int _autoCrashAt = ReadAutoCrash();

        private static bool _fired;
        private static int _ticksSeen;

        /// <summary>True with <c>CRASHTEST_AUTO=0</c>: it crashes in the plugin constructor.</summary>
        private static bool _crashImmediately;

        private static int ReadAutoCrash()
        {
            try
            {
                string raw = Environment.GetEnvironmentVariable("CRASHTEST_AUTO");
                int seconds;
                if (!string.IsNullOrEmpty(raw) && int.TryParse(raw, out seconds) && seconds >= 0)
                {
                    if (seconds == 0)
                    {
                        // Crash now: it is used to test the dump without getting to play (the
                        // GameTicking only runs with a save loaded, not in the menu).
                        _crashImmediately = true;
                        Diagnostics.Info("[CrashTest] CRASHTEST_AUTO=0 (crash en el constructor)");
                        return 0;
                    }

                    Diagnostics.Info("[CrashTest] CRASHTEST_AUTO=" + seconds + "s");
                    return Environment.TickCount + seconds * 1000;
                }
            }
            catch
            {
                // No variable: manual mode.
            }

            return 0;
        }

        public CrashTestPlugin()
        {
            GameTicking += Tick;

            Diagnostics.Info("[CrashTest] listo. Ctrl+F6 = AV nativa (genera crash-\\), " +
                             "Ctrl+F7 = ERROR de prueba (no debe crashear).");
            Diagnostics.Breadcrumb("CrashTest: plugin cargado");

            if (_crashImmediately)
            {
                Diagnostics.Info("[CrashTest] crasheando en el constructor...");
                CrashOnPurpose("CRASHTEST_AUTO=0, constructor");
            }
        }

        private void Tick()
        {
            if (_autoCrashAt != 0 && _ticksSeen++ == 0)
                Diagnostics.Info("[CrashTest] primer tick con CRASHTEST_AUTO activo");

            if (_autoCrashAt != 0 && !_fired && unchecked(Environment.TickCount - _autoCrashAt) >= 0)
            {
                _fired = true;
                Diagnostics.Info("[CrashTest] CRASHTEST_AUTO: crasheando a proposito...");
                CrashOnPurpose("CRASHTEST_AUTO, temporizador");
            }

            // The modifier is checked with IsKeyPressed (state) and the key with
            // IsKeyJustPressed (transition), so the crash does not fire twice
            // while it is held down.
            if (!IsKeyPressed(Keys.ControlKey))
                return;

            if (IsKeyJustPressed(Keys.F6))
                CrashOnPurpose("Ctrl+F6, tecla");

            if (IsKeyJustPressed(Keys.F7))
                ErrorWithoutCrash();
        }

        private static void CrashOnPurpose(string origin)
        {
            // The breadcrumb goes BEFORE the native call: an AV is not caught by try/catch in
            // .NET 4, so this line is the only proof that we got this far.
            Diagnostics.Breadcrumb("CrashTest: " + origin + ", antes de la llamada a 0x00000004");
            Diagnostics.Info("[CrashTest] llamando a 0x00000004 a proposito (esto debe crashear)...");

            try
            {
                Console.Out.Flush();
            }
            catch
            {
                // Without a console there is nothing to flush.
            }

            // Invalid function pointer: the delegate jumps to 0x00000004 and the process dies
            // with 0xC0000005. Exactly the case the VEH + MiniDumpWriteDump must document.
            Memory.CallFunction<Memory.VoidDelegate>(0x00000004)();
        }

        private static void ErrorWithoutCrash()
        {
            Diagnostics.Breadcrumb("CrashTest: Ctrl+F7, ruta de error");
            Diagnostics.Error("[CrashTest] ERROR de prueba: el juego debe seguir vivo y el log " +
                              "debe traer la seccion de breadcrumbs.");
        }
    }
}
