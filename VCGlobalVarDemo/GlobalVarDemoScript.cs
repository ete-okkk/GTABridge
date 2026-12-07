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
        Name = "Custom global variable",
        Game = "VC",
        Hotkeys = "F5,F11,Shift+F11",
        Description = "Creates, reads and reacts to a custom global inside the main.scm variable " +
            "space: F5 reads, F11 advances, Shift+F11 resets.")]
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
                    Text.Print("Custom global disabled: main.scm without a valid header " +
                        "or slot out of range (check the log).", 8000);
                    return;

                case GlobalVariableState.Created:
                    Diagnostics.Info("global variable $" + _variable.Slot + " (offset " +
                        _variable.Offset + ") created; varSpace=" + _variable.VariableSpace +
                        " (last global $" + _variable.LastSlot + ")");
                    Text.Print("Custom variable created: $" + _variable.Slot +
                        ". F11 advances, Shift+F11 resets, F5 reads.", 9000);
                    return;

                case GlobalVariableState.Loaded:
                    Diagnostics.Info("global variable $" + _variable.Slot + " (offset " +
                        _variable.Offset + ") loaded with value " + _variable.Value);

                    if (_variable.Value >= Completed)
                        Text.Print("The mission was already completed ($" + _variable.Slot +
                            " = " + _variable.Value + ").", 9000);
                    else
                        Text.Print("Custom variable $" + _variable.Slot + " = " + _variable.Value +
                            "/" + Completed + ". F11 advances; Shift+F11 resets.", 9000);
                    return;

                case GlobalVariableState.Occupied:
                    Diagnostics.Warn("slot $" + _variable.Slot + " already contains " +
                        _variable.Raw + " and it is not ours; not writing. Change slot= in " +
                        DemoConfig.FileName + ".");
                    Text.Print("$" + _variable.Slot + " is used by the game (" +
                        _variable.Raw + ").", 9000);
                    return;
            }
        }

        private void WarnNoSlack()
        {
            Diagnostics.Warn("main.scm does not reserve extra space (varSpace=" +
                _variable.VariableSpace + "): $" + _variable.Slot +
                " may be a game variable. Choose another slot in " + DemoConfig.FileName +
                " or declare yours in main.scm.");
        }

        private void Advance()
        {
            if (!_variable.IsWritable)
            {
                Text.Print("Cannot write to $" + _variable.Slot + " (" +
                    _variable.State + ").", 5000);
                return;
            }

            if (_variable.Value >= Completed)
            {
                Text.Print("Already at " + Completed + "/" + Completed +
                    ". Shift+F11 resets it.", 5000);
                return;
            }

            int next = _variable.Value + 1;
            _variable.TrySet(next);
            Diagnostics.Info("global variable $" + _variable.Slot + " = " + next);
            Text.Print("Global variable $" + _variable.Slot + " = " + next + "/" + Completed, 4000);

            if (next >= Completed)
            {
                Text.PrintBig("MISSION COMPLETE (persistent custom variable)", 7000);
                Diagnostics.Info("mission marked as completed; save and load to verify it persists");
            }
        }

        private void ResetVariable()
        {
            if (!_variable.IsWritable)
            {
                Text.Print("Cannot write to $" + _variable.Slot + " (" +
                    _variable.State + ").", 5000);
                return;
            }

            _variable.TrySet(0);
            Diagnostics.Info("global variable $" + _variable.Slot + " reset to 0");
            Text.Print("Global variable $" + _variable.Slot + " reset to 0.", 5000);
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
            Diagnostics.Warn("the game overwrote $" + _variable.Slot + " (value " +
                _variable.Raw + "); no longer writing to that global.");
            Text.Print("The game overwrote $" + _variable.Slot +
                "; variable disabled.", 8000);
        }
    }
}
