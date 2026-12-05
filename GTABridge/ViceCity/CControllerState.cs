using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// One frame of controller input: 21 signed 16-bit values, 0x2A bytes in native code.
    /// <see cref="CPad"/> keeps three of them (<c>NewState</c>, <c>OldState</c> and the
    /// <c>PCTemp*</c> buffers), and every <c>CPad::Get*</c> function is a scaled read of one
    /// of these fields (plugin-sdk: CControllerState).
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct CControllerState
    {
        /// <summary>Size of this type in native code, in bytes.</summary>
        public const uint _Size = 0x2AU;

        public short LeftStickX;
        public short LeftStickY;
        public short RightStickX;
        public short RightStickY;
        public short LeftShoulder1;
        public short LeftShoulder2;
        public short RightShoulder1;
        public short RightShoulder2;
        public short DPadUp;
        public short DPadDown;
        public short DPadLeft;
        public short DPadRight;
        public short Start;
        public short Select;
        public short ButtonSquare;
        public short ButtonTriangle;
        public short ButtonCross;
        public short ButtonCircle;
        public short ShockButtonL;
        public short ShockButtonR;
        public short RadioTrackSkip;

        /// <summary>True when any field of the state is non-zero (something is being pressed).</summary>
        public bool CheckForInput()
        {
            return LeftStickX != 0 || LeftStickY != 0 || RightStickX != 0 || RightStickY != 0 ||
                   LeftShoulder1 != 0 || LeftShoulder2 != 0 || RightShoulder1 != 0 || RightShoulder2 != 0 ||
                   DPadUp != 0 || DPadDown != 0 || DPadLeft != 0 || DPadRight != 0 ||
                   Start != 0 || Select != 0 ||
                   ButtonSquare != 0 || ButtonTriangle != 0 || ButtonCross != 0 || ButtonCircle != 0 ||
                   ShockButtonL != 0 || ShockButtonR != 0 || RadioTrackSkip != 0;
        }
    }
}
