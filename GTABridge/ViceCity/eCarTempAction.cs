namespace GTABridge.ViceCity
{
    /// <summary>eCarTempAction (Vice City 1.0 EN). Valores de plugin-sdk (CAutoPilot.h).</summary>
    public enum eCarTempAction : byte
    {
        TEMPACT_NONE = 0,
        TEMPACT_WAIT = 1,
        TEMPACT_REVERSE = 2,
        TEMPACT_HANDBRAKETURNLEFT = 3,
        TEMPACT_HANDBRAKETURNRIGHT = 4,
        TEMPACT_HANDBRAKESTRAIGHT = 5,
        TEMPACT_TURNLEFT = 6,
        TEMPACT_TURNRIGHT = 7,
        TEMPACT_GOFORWARD = 8,
        TEMPACT_SWERVELEFT = 9,
        TEMPACT_SWERVERIGHT = 0xA
    }
}
