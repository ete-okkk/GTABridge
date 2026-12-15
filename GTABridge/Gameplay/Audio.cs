using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// A looping script sound (<c>ADD_CONTINUOUS_SOUND</c>). Keep the handle to stop it.
    /// </summary>
    public readonly struct Sound
    {
        private readonly bool _bound;
        private readonly int _generation;

        /// <summary>Sound handle returned by the opcode.</summary>
        public readonly int Handle;

        private Sound(int handle)
        {
            Handle = handle;
            _generation = GameplayRuntime.WorldGeneration;
            _bound = true;
        }

        /// <summary>True while this API created the sound in the current world.</summary>
        public bool Exists
        {
            get { return _bound && Handle >= 0 && GameplayRuntime.IsCurrentWorld(_generation); }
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
    /// Front-end (menu) sound ids from the audio manager's <c>eSound</c> table. They are not SCM
    /// opcodes: <see cref="Audio.PlayFrontEndSound"/> calls <c>cDMAudio::PlayFrontEndSound</c>
    /// (0x5F9960), the same path the game's own menus use. The values were read from the reversed
    /// VC 1.0 source (<c>src/audio/soundlist.h</c>) and are pinned by the unit tests.
    /// </summary>
    public enum FrontEndSound
    {
        /// <summary>Sound of a menu opening.</summary>
        MenuStarting = 169,
        /// <summary>Click when the radio is turned off.</summary>
        RadioTurnOff = 176,
        /// <summary>Click when the radio is turned on.</summary>
        RadioTurnOn = 177,
        /// <summary>Front-end hurricane ambience.</summary>
        Hurricane = 178,
        /// <summary>Generic HUD notice.</summary>
        Hud = 179,
        /// <summary>Tick when moving the selection in a menu.</summary>
        HighlightOption = 195,
        /// <summary>Confirm / adjust a menu option.</summary>
        EnterOrAdjust = 196,
        /// <summary>Back out of a menu.</summary>
        Back = 197,
        /// <summary>Menu error / denied action.</summary>
        Fail = 198,
        /// <summary>Audio test burst of the menu.</summary>
        AudioTest = 199,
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

        /// <summary>Plays a one-off 3D sound with the typed <see cref="ScriptSound"/> id.</summary>
        public static void PlaySfx(CVector position, ScriptSound soundId)
        {
            PlaySfx(position, (int)soundId);
        }

        /// <summary>Plays a one-off sound at the player position.</summary>
        public static void PlaySfx(int soundId)
        {
            CPlayerPed ped = Game.Player;
            CVector position = ped == null ? default(CVector) : ped.Placement.pos;
            PlaySfx(position, soundId);
        }

        /// <summary>Plays a one-off sound at the player position.</summary>
        public static void PlaySfx(ScriptSound soundId)
        {
            PlaySfx((int)soundId);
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

        /// <summary>Starts a looping 3D sound with the typed <see cref="ScriptSound"/> id.</summary>
        public static Sound PlayLoop(CVector position, ScriptSound soundId)
        {
            return PlayLoop(position, (int)soundId);
        }

        /// <summary>
        /// Plays a front-end (menu) sound through the audio manager, like the game's own menus.
        /// The engine uses its fixed front-end volume: the <c>volume</c> of the native is ignored
        /// for these ids. Outside the game the audio manager does not exist, so the call throws
        /// instead of touching the hardcoded address.
        /// </summary>
        public static void PlayFrontEndSound(FrontEndSound sound)
        {
            int id = (int)sound;
            if (!IsFrontEndSound(id))
                throw new GameplayException(
                    "Audio.PlayFrontEndSound: " + id + " is not a front-end id of this enum.\n" +
                    "        Use FrontEndSound.HighlightOption/EnterOrAdjust/Back/Fail or the " +
                    "announcement ids; SCM sounds belong to Audio.PlaySfx.");
            GameplayRuntime.EnsureGameThread();
            if (!GameplayRuntime.IsAttached)
            {
                throw new GameplayException(
                    "Audio.PlayFrontEndSound: no game is attached, so there is no audio manager.\n" +
                    "        Call it from a plugin (OnTick/OnDraw) or from a GTABridge.Gameplay " +
                    "Script.");
            }

            cDMAudio.DMAudio.PlayFrontEndSound((ushort)id, 0);
        }

        /// <summary>
        /// The <c>eSound</c> ids this enum exposes. The front-end ids are sparse in the table,
        /// so a raw cast is checked instead of passing it to the audio manager.
        /// </summary>
        private static bool IsFrontEndSound(int id)
        {
            switch (id)
            {
                case (int)FrontEndSound.MenuStarting:
                case (int)FrontEndSound.RadioTurnOff:
                case (int)FrontEndSound.RadioTurnOn:
                case (int)FrontEndSound.Hurricane:
                case (int)FrontEndSound.Hud:
                case (int)FrontEndSound.HighlightOption:
                case (int)FrontEndSound.EnterOrAdjust:
                case (int)FrontEndSound.Back:
                case (int)FrontEndSound.Fail:
                case (int)FrontEndSound.AudioTest:
                    return true;
                default:
                    return false;
            }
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

        // --- Audio manager (cDMAudio) controls not covered by SCM opcodes ---

        private static void EnsureAudioManager(string operation)
        {
            GameplayRuntime.EnsureGameThread();
            if (!GameplayRuntime.IsAttached || !Memory.IsViceCityImage())
            {
                throw new GameplayException(
                    operation + ": no game is attached, so there is no audio manager.\n" +
                    "        Call it from a plugin (OnTick/OnDraw) or from a GTABridge.Gameplay " +
                    "Script.");
            }
        }

        /// <summary>Sets the master sound-effects volume (0..127; higher values clamp in the native).</summary>
        public static void SetEffectsMasterVolume(byte volume)
        {
            EnsureAudioManager("Audio.SetEffectsMasterVolume");
            cDMAudio.DMAudio.SetEffectsMasterVolume(volume);
        }

        /// <summary>Sets the master music volume (0..127; higher values clamp in the native).</summary>
        public static void SetMusicMasterVolume(byte volume)
        {
            EnsureAudioManager("Audio.SetMusicMasterVolume");
            cDMAudio.DMAudio.SetMusicMasterVolume(volume);
        }

        /// <summary>Sets the sound-effects fade volume (0..127; higher values clamp in the native).</summary>
        public static void SetEffectsFadeVolume(byte volume)
        {
            EnsureAudioManager("Audio.SetEffectsFadeVolume");
            cDMAudio.DMAudio.SetEffectsFadeVol(volume);
        }

        /// <summary>Sets the music fade volume (0..127; higher values clamp in the native).</summary>
        public static void SetMusicFadeVolume(byte volume)
        {
            EnsureAudioManager("Audio.SetMusicFadeVolume");
            cDMAudio.DMAudio.SetMusicFadeVol(volume);
        }

        /// <summary>
        /// Sets the radio station in the player's car through <c>cDMAudio::SetRadioInCar</c>
        /// (0x5F9730), the audio-manager path used when the radio list changes station.
        /// </summary>
        public static void SetRadioInCar(uint radio)
        {
            EnsureAudioManager("Audio.SetRadioInCar");
            cDMAudio.DMAudio.SetRadioInCar(radio);
        }

        /// <summary>Plays a front-end music track through <c>cDMAudio::PlayFrontEndTrack</c> (0x5F9910).</summary>
        public static void PlayFrontEndTrack(uint track, sbyte flag = 0)
        {
            EnsureAudioManager("Audio.PlayFrontEndTrack");
            cDMAudio.DMAudio.PlayFrontEndTrack(track, flag);
        }

        /// <summary>Stops the front-end music track through <c>cDMAudio::StopFrontEndTrack</c> (0x5F98F0).</summary>
        public static void StopFrontEndTrack()
        {
            EnsureAudioManager("Audio.StopFrontEndTrack");
            cDMAudio.DMAudio.StopFrontEndTrack();
        }

        /// <summary>True when the audio manager reports an available MP3 radio channel (<c>cDMAudio::IsMP3RadioChannelAvailable</c>, 0x5F9BB0).</summary>
        public static bool IsMp3RadioAvailable()
        {
            EnsureAudioManager("Audio.IsMp3RadioAvailable");
            return cDMAudio.DMAudio.IsMP3RadioChannelAvailable();
        }
    }
}
