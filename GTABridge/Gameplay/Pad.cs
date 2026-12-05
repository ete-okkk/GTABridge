using System;
using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// Keyboard and gamepad input, read from the pad the game already refreshed this frame.
    /// Call it from <c>GameTicking</c> or from a <see cref="Script"/>: the states are only
    /// updated once per frame by <c>CPad::UpdatePads</c>.
    ///
    /// <code>
    /// if (Pad.IsKeyJustPressed(KeyCode.F7)) { ... }
    /// if (Pad.IsButtonPressed(PadId.Pad1, Button.Cross)) { ... }
    /// </code>
    /// </summary>
    public static partial class Pad
    {
        /// <summary>True while the key is down in the current frame.</summary>
        public static bool IsKeyPressed(KeyCode key)
        {
            GameplayRuntime.EnsureGameThread();
            return CPad.IsKeyDown((int)key);
        }

        /// <summary>True only on the frame the key went down.</summary>
        public static bool IsKeyJustPressed(KeyCode key)
        {
            GameplayRuntime.EnsureGameThread();
            return CPad.IsKeyJustPressed((System.Windows.Forms.Keys)(int)key);
        }

        /// <summary>True only on the frame the key was released.</summary>
        public static bool IsKeyJustReleased(KeyCode key)
        {
            GameplayRuntime.EnsureGameThread();
            return CPad.IsKeyJustReleased((System.Windows.Forms.Keys)(int)key);
        }

        /// <summary>True while a gamepad button is held (the pad is already reconciled by the game).</summary>
        public static bool IsButtonPressed(PadId pad, Button button)
        {
            GameplayRuntime.EnsureGameThread();
            CControllerState state = CPad.GetPad((int)pad).NewState;
            return Value(state, button) != 0;
        }

        /// <summary>True only on the frame the gamepad button went down.</summary>
        public static bool IsButtonJustPressed(PadId pad, Button button)
        {
            GameplayRuntime.EnsureGameThread();
            CPad nativePad = CPad.GetPad((int)pad);
            return Value(nativePad.NewState, button) != 0 && Value(nativePad.OldState, button) == 0;
        }

        /// <summary>True only on the frame the gamepad button was released.</summary>
        public static bool IsButtonJustReleased(PadId pad, Button button)
        {
            GameplayRuntime.EnsureGameThread();
            CPad nativePad = CPad.GetPad((int)pad);
            return Value(nativePad.NewState, button) == 0 && Value(nativePad.OldState, button) != 0;
        }

        /// <summary>
        /// Feeds a cheat string to the game (CLEO's <c>TEST_CHEAT</c>). The characters are
        /// appended to the same cheat buffer the keyboard uses, so the next frame runs the
        /// cheat exactly as if it had been typed.
        /// </summary>
        public static void TestCheat(string input)
        {
            GameplayRuntime.EnsureGameThread();
            if (string.IsNullOrEmpty(input))
                return;

            CPad pad = CPad.GetPad(0);
            if (pad == null || pad.BaseAddress == 0)
                return;

            for (int i = 0; i < input.Length; i++)
                pad.AddToPCCheatString((byte)input[i]);
        }

        /// <summary>Clears the keyboard cheat buffer (<c>CPad::ResetCheats</c>).</summary>
        public static void ResetCheats()
        {
            GameplayRuntime.EnsureGameThread();
            CPad.ResetCheats();
        }

        private static short Value(CControllerState state, Button button)
        {            switch ((int)button)
            {
                case 0: return state.LeftStickX;
                case 1: return state.LeftStickY;
                case 2: return state.RightStickX;
                case 3: return state.RightStickY;
                case 4: return state.LeftShoulder1;
                case 5: return state.LeftShoulder2;
                case 6: return state.RightShoulder1;
                case 7: return state.RightShoulder2;
                case 8: return state.DPadUp;
                case 9: return state.DPadDown;
                case 10: return state.DPadLeft;
                case 11: return state.DPadRight;
                case 12: return state.Start;
                case 13: return state.Select;
                case 14: return state.ButtonSquare;
                case 15: return state.ButtonTriangle;
                case 16: return state.ButtonCross;
                case 17: return state.ButtonCircle;
                case 18: return state.ShockButtonL;
                case 19: return state.ShockButtonR;
                default:
                    throw new GameplayException("Pad: el botón " + button + " no es un valor de Button.");
            }
        }
    }
}
