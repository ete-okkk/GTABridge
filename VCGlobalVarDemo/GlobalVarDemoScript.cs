using System.Collections;
using System.Windows.Forms;
using GTABridge;
using GTABridge.Gameplay;

namespace VCGlobalVarDemo
{
    /// <summary>
    /// In-game example of a <b>custom global variable</b> inside the variable space of the
    /// <c>main.scm</c>:
    ///
    /// <list type="bullet">
    /// <item><b>It creates it</b> the first time (slot at zero -&gt; magic),</item>
    /// <item><b>reads it</b> from the slot every frame and on startup,</item>
    /// <item><b>reacts</b> to the value: the "mission" is completed on reaching 3, and if it already
    /// reads 3 when loading it warns that it was completed,</item>
    /// <item><b>persists</b> because the game saves the whole variable space in the
    /// save game: save, exit to the menu, load and the value is still there.</item>
    /// </list>
    ///
    /// <para>
    /// Without the <c>VCGlobalVarDemo.ini</c> file it uses the first global above the game's
    /// original space (<c>$8584</c> with a main.scm with 51,204 bytes of variables). That
    /// range is safe because the original script cannot reference indexes greater than
    /// 0x8620 / 4 - 1; with the original main.scm (34,336 bytes) there is no room and the mod warns:
    /// there, the clean approach is to declare the variable in the main.scm.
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
        /// <summary>Value at which the sample "mission" is considered completed.</summary>
        private const int Completed = 3;

        private ModGlobalVariable _variable;
        private bool _lostReported;

        protected override IEnumerator Main()
        {
            // In the main menu there is no world or script space loaded.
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

                yield return null; // next frame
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
