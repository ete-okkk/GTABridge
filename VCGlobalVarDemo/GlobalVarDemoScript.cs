using System.Collections;
using System.Windows.Forms;
using GTABridge;
using GTABridge.Gameplay;

namespace VCGlobalVarDemo
{
    /// <summary>
    /// Ejemplo en partida de una <b>variable global propia</b> dentro del espacio de variables
    /// del <c>main.scm</c>:
    ///
    /// <list type="bullet">
    /// <item><b>La crea</b> la primera vez (slot a cero -&gt; magic),</item>
    /// <item><b>la lee</b> del slot cada frame y al arrancar,</item>
    /// <item><b>responde</b> al valor: la "mision" se completa al llegar a 3, y si al cargar
    /// ya vale 3 avisa de que estaba completada,</item>
    /// <item><b>persiste</b> porque el juego guarda el espacio de variables entero en la
    /// partida: guarda, sal al menu, carga y el valor sigue ahi.</item>
    /// </list>
    ///
    /// <para>
    /// Sin el fichero <c>VCGlobalVarDemo.ini</c> usa el primer global por encima del espacio
    /// original del juego (<c>$8584</c> con un main.scm de 51.204 bytes de variables). Ese
    /// rango es seguro porque el script original no puede referenciar indices mayores que
    /// 0x8620 / 4 - 1; con el main.scm original (34.336 bytes) no hay hueco y el mod avisa:
    /// ahi lo limpio es declarar la variable en el main.scm.
    /// </para>
    /// </summary>
    [PluginInfo(
        Author = "GTABridge",
        Version = "1.0.0",
        Id = "VCGlobalVarDemo",
        Name = "Variable global propia",
        Game = "VC",
        Hotkeys = "F5,F11,Shift+F11",
        Description = "Crea, lee y responde a una global propia dentro del espacio de variables " +
            "de main.scm: F5 lee, F11 avanza, Shift+F11 reinicia.")]
    public sealed class GlobalVarDemoScript : Script
    {
        /// <summary>Valor al que la "mision" de ejemplo se considera completada.</summary>
        private const int Completed = 3;

        private ModGlobalVariable _variable;
        private bool _lostReported;

        protected override IEnumerator Main()
        {
            // En el menu principal no hay mundo ni script space cargado.
            yield return Wait.Until(() => Game.IsPlaying);

            _lostReported = false;
            _variable = ModGlobalVariable.Open(DemoConfig.ReadSlotOverride());
            Announce();

            while (true)
            {
                _variable.Poll();
                ReportLostOnce();

                if (Game.Input.IsKeyJustPressed(Keys.F11))
                {
                    if (ShiftDown())
                        ResetVariable();
                    else
                        Advance();
                }

                if (Game.Input.IsKeyJustPressed(Keys.F5))
                    Report();

                yield return null; // siguiente frame
            }
        }

        private static bool ShiftDown()
        {
            return Game.Input.IsKeyDown(Keys.ShiftKey)
                || Game.Input.IsKeyDown(Keys.LShiftKey)
                || Game.Input.IsKeyDown(Keys.RShiftKey);
        }

        private void Announce()
        {
            if (_variable.IsWritable && !_variable.HasSlack)
                WarnNoSlack();

            switch (_variable.State)
            {
                case GlobalVariableState.Invalid:
                    Text.Print("Variable global desactivada: main.scm sin cabecera valida " +
                        "o slot fuera de rango (mira el log).", 8000);
                    return;

                case GlobalVariableState.Created:
                    Diagnostics.Info("variable global $" + _variable.Slot + " (offset " +
                        _variable.Offset + ") creada; varSpace=" + _variable.VariableSpace +
                        " (ultima global $" + _variable.LastSlot + ")");
                    Text.Print("Variable propia creada: $" + _variable.Slot +
                        ". F11 avanza, Shift+F11 reinicia, F5 lee.", 9000);
                    return;

                case GlobalVariableState.Loaded:
                    Diagnostics.Info("variable global $" + _variable.Slot + " (offset " +
                        _variable.Offset + ") cargada con valor " + _variable.Value);

                    if (_variable.Value >= Completed)
                        Text.Print("La mision ya estaba completada ($" + _variable.Slot +
                            " = " + _variable.Value + ").", 9000);
                    else
                        Text.Print("Variable propia $" + _variable.Slot + " = " + _variable.Value +
                            "/" + Completed + ". F11 avanza; Shift+F11 reinicia.", 9000);
                    return;

                case GlobalVariableState.Occupied:
                    Diagnostics.Warn("el slot $" + _variable.Slot + " ya contiene " +
                        _variable.Raw + " y no es nuestro; no se escribe. Cambia slot= en " +
                        DemoConfig.FileName + ".");
                    Text.Print("$" + _variable.Slot + " esta ocupada por el juego (" +
                        _variable.Raw + ").", 9000);
                    return;
            }
        }

        private void WarnNoSlack()
        {
            Diagnostics.Warn("el main.scm no reserva espacio extra (varSpace=" +
                _variable.VariableSpace + "): $" + _variable.Slot +
                " puede ser una variable del juego. Elige otro slot en " + DemoConfig.FileName +
                " o declara la tuya en main.scm.");
        }

        private void Advance()
        {
            if (!_variable.IsWritable)
            {
                Text.Print("No se puede escribir en $" + _variable.Slot + " (" +
                    _variable.State + ").", 5000);
                return;
            }

            if (_variable.Value >= Completed)
            {
                Text.Print("Ya esta en " + Completed + "/" + Completed +
                    ". Shift+F11 la reinicia.", 5000);
                return;
            }

            int next = _variable.Value + 1;
            _variable.TrySet(next);
            Diagnostics.Info("variable global $" + _variable.Slot + " = " + next);
            Text.Print("Variable global $" + _variable.Slot + " = " + next + "/" + Completed, 4000);

            if (next >= Completed)
            {
                Text.PrintBig("MISION COMPLETADA (variable propia persistente)", 7000);
                Diagnostics.Info("mision marcada como completada; guarda y carga para comprobar que persiste");
            }
        }

        private void ResetVariable()
        {
            if (!_variable.IsWritable)
            {
                Text.Print("No se puede escribir en $" + _variable.Slot + " (" +
                    _variable.State + ").", 5000);
                return;
            }

            _variable.TrySet(0);
            Diagnostics.Info("variable global $" + _variable.Slot + " reiniciada a 0");
            Text.Print("Variable global $" + _variable.Slot + " reiniciada a 0.", 5000);
        }

        private void Report()
        {
            _variable.Poll();
            ReportLostOnce();
            Text.Print("$" + _variable.Slot + " = " + _variable.Value + "/" + Completed +
                " (offset " + _variable.Offset + ", " + _variable.State + ")", 5000);
        }

        private void ReportLostOnce()
        {
            if (_variable.State != GlobalVariableState.Lost || _lostReported)
                return;

            _lostReported = true;
            Diagnostics.Warn("el juego ha sobrescrito $" + _variable.Slot + " (valor " +
                _variable.Raw + "); dejo de escribir en esa global.");
            Text.Print("El juego ha pisado $" + _variable.Slot +
                "; variable desactivada.", 8000);
        }
    }
}
