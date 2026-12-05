namespace GTABridge.Gameplay
{
    /// <summary>
    /// Respawn points (Sanny's <c>Restart</c> class): where the player appears after dying or
    /// being arrested, and the one-shot override used by missions.
    ///
    /// <code>
    /// Restart.OverrideNext(checkpoint, 180f);
    /// ...
    /// Restart.CancelOverride();
    /// </code>
    /// </summary>
    public static partial class Restart
    {
        /// <summary>Adds a hospital respawn point (after death).</summary>
        public static void AddHospital(CVector position, float headingDegrees)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.ADD_HOSPITAL_RESTART,
                position.X, position.Y, position.Z, headingDegrees);
        }

        /// <summary>Adds a police-station respawn point (after arrest).</summary>
        public static void AddPolice(CVector position, float headingDegrees)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.ADD_POLICE_RESTART,
                position.X, position.Y, position.Z, headingDegrees);
        }

        /// <summary>Forces the next respawn to use this position and heading.</summary>
        public static void OverrideNext(CVector position, float headingDegrees)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.OVERRIDE_NEXT_RESTART,
                position.X, position.Y, position.Z, headingDegrees);
        }

        /// <summary>Cancels <see cref="OverrideNext"/>.</summary>
        public static void CancelOverride()
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.CANCEL_OVERRIDE_RESTART);
        }
    }
}
