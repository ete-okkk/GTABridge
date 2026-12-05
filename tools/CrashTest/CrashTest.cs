using System;
using System.Windows.Forms;
using GTABridge;
using GTABridge.ViceCity;

namespace CrashTest
{
    /// <summary>
    /// Plugin de prueba del diagnostico de la Fase 0. <b>No forma parte del SDK</b>: existe solo
    /// para comprobar, en partida, que un fallo nativo deja en disco lo que debe dejar.
    ///
    /// <para><b>Teclas</b></para>
    /// <list type="bullet">
    ///   <item><c>Ctrl + F6</c> — llama a la direccion <c>0x00000004</c>: violacion de acceso
    ///   nativa (<c>0xC0000005</c>). Debe aparecer <c>logs\crash-&lt;fecha&gt;\</c> con
    ///   <c>dump.dmp</c>, <c>context.txt</c> y <c>session.log</c>, y el ultimo breadcrumb debe
    ///   ser el de este plugin.</item>
    ///   <item><c>Ctrl + F7</c> — escribe un <c>ERROR</c> y <b>no</b> hace crash: sirve para
    ///   comprobar que los breadcrumbs se vuelcan al log sin necesidad de morir.</item>
    /// </list>
    ///
    /// <para>
    /// Tambien acepta <c>CRASHTEST_AUTO=&lt;segundos&gt;</c>: crashea solo tras N segundos, para
    /// poder probar el volcado sin pulsar nada (util en un script).
    /// </para>
    ///
    /// <para>
    /// Fuera del juego (con un <c>gta-vc.exe</c> de verdad) no sirve de nada; se borra cuando
    /// termine la prueba.
    /// </para>
    /// </summary>
    [PluginInfo(
        Author = "GTABridge",
        Version = "1.0.0",
        Id = "CrashTest",
        Name = "Crash test",
        Game = "VC",
        Description = "Fuerza una AV nativa para verificar el minidump y los breadcrumbs.")]
    public class CrashTestPlugin : VCPlugin
    {
        /// <summary>
        /// Instante (<see cref="Environment.TickCount"/>) en el que hay que crashear solo, o 0.
        /// Se activa con <c>CRASHTEST_AUTO=&lt;segundos&gt;</c> y existe porque inyectar teclas en
        /// el juego no es fiable: VC lee el teclado por DirectInput, asi que SendKeys/AppActivate
        /// no siempre llegan. Con esto la prueba del minidump se puede lanzar sin manos.
        /// </summary>
        private static readonly int _autoCrashAt = ReadAutoCrash();

        private static bool _fired;
        private static int _ticksSeen;

        /// <summary>True with <c>CRASHTEST_AUTO=0</c>: crashea en el constructor del plugin.</summary>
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
                        // Crashear ya: sirve para probar el volcado sin llegar a jugar (el
                        // GameTicking solo corre con la partida cargada, no en el menu).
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
                // Sin variable: modo manual.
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

            // El modificador se comprueba con IsKeyPressed (estado) y la tecla con
            // IsKeyJustPressed (transicion), para que el crash no se dispare dos veces
            // mientras se mantiene pulsado.
            if (!IsKeyPressed(Keys.ControlKey))
                return;

            if (IsKeyJustPressed(Keys.F6))
                CrashOnPurpose("Ctrl+F6, tecla");

            if (IsKeyJustPressed(Keys.F7))
                ErrorWithoutCrash();
        }

        private static void CrashOnPurpose(string origin)
        {
            // El breadcrumb va ANTES de la llamada nativa: una AV no la captura try/catch en
            // .NET 4, asi que esta linea es la unica prueba de que llegamos hasta aqui.
            Diagnostics.Breadcrumb("CrashTest: " + origin + ", antes de la llamada a 0x00000004");
            Diagnostics.Info("[CrashTest] llamando a 0x00000004 a proposito (esto debe crashear)...");

            try
            {
                Console.Out.Flush();
            }
            catch
            {
                // Sin consola no hay nada que vaciar.
            }

            // Puntero de funcion invalido: el delegate salta a 0x00000004 y el proceso muere
            // con 0xC0000005. Justo el caso que el VEH + MiniDumpWriteDump deben documentar.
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
