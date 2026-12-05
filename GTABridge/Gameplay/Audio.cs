using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// A looping script sound (<c>ADD_CONTINUOUS_SOUND</c>). Keep the handle to stop it.
    /// </summary>
    public readonly struct Sound
    {
        private readonly bool _bound;

        /// <summary>Sound handle returned by the opcode.</summary>
        public readonly int Handle;

        private Sound(int handle)
        {
            Handle = handle;
            _bound = true;
        }

        /// <summary>True while this API created the sound.</summary>
        public bool Exists
        {
            get { return _bound && Handle >= 0; }
        }

        internal static Sound FromHandle(int handle)
        {
            return handle < 0 ? default(Sound) : new Sound(handle);
        }

        /// <summary>Stops the sound.</summary>
        public void Stop()
        {
            if (Exists)
                ScriptCall.Call(ScriptCommands.REMOVE_SOUND, Handle);
        }

        public override string ToString()
        {
            return Exists ? "Sound(" + Handle + ")" : "Sound(invalid)";
        }
    }

    /// <summary>
    /// Script sounds. The sound ids are the ones from the game's audio table
    /// (<c>ScriptSound</c>); this layer keeps them as an <see cref="int"/> so a mod can also use
    /// a documented raw id from the SCM reference.
    /// </summary>
    public static partial class Audio
    {
        /// <summary>Plays a one-off 3D sound.</summary>
        public static void PlaySfx(CVector position, int soundId)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.ADD_ONE_OFF_SOUND,
                position.X, position.Y, position.Z, soundId);
        }

        /// <summary>Plays a one-off sound at the player position.</summary>
        public static void PlaySfx(int soundId)
        {
            CPlayerPed ped = Game.Player;
            CVector position = ped == null ? default(CVector) : ped.Placement.pos;
            PlaySfx(position, soundId);
        }

        /// <summary>Starts a looping 3D sound.</summary>
        public static Sound PlayLoop(CVector position, int soundId)
        {
            GameplayRuntime.EnsureGameThread();
            int[] locals = ScriptCall.Run(ScriptCommands.ADD_CONTINUOUS_SOUND,
                position.X, position.Y, position.Z, soundId, new LocalVar(0));
            int handle = ScriptCall.IntAt(locals, 0);
            return Sound.FromHandle(handle);
        }

        /// <summary>Plays the mission-passed tune.</summary>
        public static void PlayMissionPassedTune()
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.PLAY_MISSION_PASSED_TUNE, 0);
        }

        /// <summary>Changes the radio channel.</summary>
        public static void SetRadioChannel(int channel, int startFromMs = 0)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.SET_RADIO_CHANNEL, channel, startFromMs);
        }

        /// <summary>Plays a police radio message at a position.</summary>
        public static void PoliceRadio(CVector position)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.POLICE_RADIO_MESSAGE,
                position.X, position.Y, position.Z);
        }
    }
}
