namespace GTABridge.Gameplay
{
    /// <summary>
    /// Mission-level opcodes that are not entity handles: finish, fail and launch a mission
    /// from the <c>main.scm</c> table.
    ///
    /// <para>
    /// Use <see cref="MissionScope"/> for the entities and models a mission creates. This class
    /// is for the mission state itself, the commands Sanny exposes as
    /// <c>Mission.Finish</c>, <c>Mission.Fail</c> and <c>Mission.LoadAndLaunchInternal</c>.
    /// </para>
    /// </summary>
    public static partial class Mission
    {
        /// <summary>
        /// Resets the mission flags (<c>MISSION_HAS_FINISHED</c>), the way the final command of
        /// a Sanny mission does. It does <b>not</b> delete entities: that is
        /// <see cref="MissionScope"/>'s job.
        /// </summary>
        public static void Finish()
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.MISSION_HAS_FINISHED);
        }

        /// <summary>Fails the active mission and runs its cleanup routine.</summary>
        public static void Fail()
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.FAIL_CURRENT_MISSION);
        }

        /// <summary>
        /// Loads a mission from the list in the <c>main.scm</c> header. This is an advanced
        /// command: index 0 is usually the first mission slot of the original game.
        /// </summary>
        public static void LoadAndLaunch(int index)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.LOAD_AND_LAUNCH_MISSION_INTERNAL, index);
        }
    }
}
