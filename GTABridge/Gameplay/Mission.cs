using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// Mission-level opcodes that are not entity handles: finish, fail and launch a mission
    /// from the <c>main.scm</c> table, plus the readable mission state.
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
        /// True while the player is in a mission: the native
        /// <c>CTheScripts::IsPlayerOnAMission</c> (0x44FE30), the same check the engine runs.
        /// In Vice City the reader walks the internal mission script, so the call is cheap but
        /// must run on the game thread.
        /// </summary>
        public static bool IsActive
        {
            get
            {
                GameplayRuntime.EnsureGameThread();
                return GameEvents.IsPlayerOnAMission;
            }
        }

        /// <summary>
        /// Name of the running mission script, or an empty string when there is none.
        ///
        /// <para>
        /// Vice City does not store mission names in <c>main.scm</c>: its table only holds the
        /// byte offsets (<c>CTheScripts::MultiScriptArray</c>), and <c>CRunningScript::Init</c>
        /// writes <c>"noname"</c> into every thread it creates. So a stock mission reports an
        /// empty name; a thread a mod started and named through
        /// <see cref="GTABridge.ViceCity.CRunningScript.Name"/> reads back as long as it is the
        /// active mission script.
        /// </para>
        /// </summary>
        public static string Name
        {
            get
            {
                GameplayRuntime.EnsureGameThread();

                foreach (CRunningScript script in CTheScripts.ActiveScripts())
                {
                    if (!script.IsMission)
                        continue;

                    string name = script.Name;
                    if (string.IsNullOrEmpty(name) || name == "noname")
                        return string.Empty;
                    return name;
                }

                return string.Empty;
            }
        }

        /// <summary>
        /// Resets the mission flags (<c>MISSION_HAS_FINISHED</c>), the way the final command of
        /// a Sanny mission does. It does <b>not</b> delete entities: that is
        /// <see cref="MissionScope"/>'s job.
        ///
        /// <para>
        /// The engine only runs the handler when the calling thread has the mission flag
        /// (<c>CRunningScript::m_bIsMissionScript</c>), so from a plugin thread it is a no-op.
        /// Use it in a script that really is the mission; to clean up a mod's entities use
        /// <see cref="MissionScope"/>.
        /// </para>
        /// </summary>
        public static void Finish()
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.MISSION_HAS_FINISHED);
        }

        /// <summary>Alias of <see cref="Finish"/> (Sanny's <c>Mission.End</c>).</summary>
        public static void End()
        {
            Finish();
        }

        /// <summary>Fails the active mission and runs its cleanup routine.</summary>
        public static void Fail()
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.FAIL_CURRENT_MISSION);
        }

        /// <summary>
        /// Loads a mission from the list in the <c>main.scm</c> header. This is an advanced
        /// command: index 0 is usually the first mission slot of the original game. A build
        /// without a mission table has no entry for the index and the call restarts the script
        /// instead of launching anything, so check <see cref="Name"/>/the table before using it.
        /// </summary>
        public static void LoadAndLaunch(int index)
        {
            if (index < 0)
                throw new GameplayException(
                    "Mission.LoadAndLaunch: the index is 0-based and cannot be negative.\n" +
                    "        Use the mission slot from the main.scm table (0 is the first one).");
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.LOAD_AND_LAUNCH_MISSION_INTERNAL, index);
        }

        /// <summary>Alias of <see cref="LoadAndLaunch"/> (Sanny's <c>Mission.Start</c>).</summary>
        public static void Start(int index)
        {
            LoadAndLaunch(index);
        }

        /// <summary>
        /// Shows the mission objective as a help box that stays until
        /// <see cref="ClearObjective"/>: it is the <see cref="Text"/> HUD helper, not an engine
        /// field. Vice City keeps no objective string; a mission script prints its own text.
        /// </summary>
        public static void SetObjective(string text)
        {
            GameplayRuntime.EnsureGameThread();
            Text.PrintHelpForever(text ?? string.Empty);
        }

        /// <summary>Clears the help box <see cref="SetObjective"/> shows.</summary>
        public static void ClearObjective()
        {
            GameplayRuntime.EnsureGameThread();
            Text.ClearHelp();
        }
    }
}
