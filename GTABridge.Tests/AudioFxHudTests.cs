using GTABridge.Gameplay;
using GTABridge.ViceCity;
using Xunit;

namespace GTABridge.Tests
{
    /// <summary>
    /// Pure checks of the 10.7 surface: the typed tables (front-end sounds, explosions, HUD
    /// elements, script sounds and corona/particle ids) keep their engine values, and the one
    /// native call of the layer (<c>PlayFrontEndSound</c>) refuses to run outside the game.
    /// The calls themselves run in game (`10.7-audio-fx-hud`).
    /// </summary>
    public class AudioFxHudTests
    {
        [Fact]
        public void FrontEndSoundMatchesTheAudioManagersESoundTable()
        {
            // Values from the reversed VC 1.0 source (src/audio/soundlist.h, enum eSound).
            // ProcessFrontEnd maps each one to its SFX_* sample.
            Assert.Equal(169, (int)FrontEndSound.MenuStarting);
            Assert.Equal(176, (int)FrontEndSound.RadioTurnOff);
            Assert.Equal(177, (int)FrontEndSound.RadioTurnOn);
            Assert.Equal(178, (int)FrontEndSound.Hurricane);
            Assert.Equal(179, (int)FrontEndSound.Hud);
            Assert.Equal(195, (int)FrontEndSound.HighlightOption);
            Assert.Equal(196, (int)FrontEndSound.EnterOrAdjust);
            Assert.Equal(197, (int)FrontEndSound.Back);
            Assert.Equal(198, (int)FrontEndSound.Fail);
            Assert.Equal(199, (int)FrontEndSound.AudioTest);
        }

        [Fact]
        public void ExplosionTypeMatchesThePluginSdkEnum()
        {
            // eExplosionType is the plugin-sdk enum used by CWorld.TriggerExplosion; ExplosionType
            // is the Sanny/AUD opcode table. They are the same 12 entries in the same order.
            Assert.Equal((int)eExplosionType.EXPLOSION_GRENADE, (int)ExplosionType.Grenade);
            Assert.Equal((int)eExplosionType.EXPLOSION_MOLOTOV, (int)ExplosionType.Molotov);
            Assert.Equal((int)eExplosionType.EXPLOSION_ROCKET, (int)ExplosionType.Rocket);
            Assert.Equal((int)eExplosionType.EXPLOSION_CAR, (int)ExplosionType.Car);
            Assert.Equal((int)eExplosionType.EXPLOSION_CAR_QUICK, (int)ExplosionType.CarQuick);
            Assert.Equal((int)eExplosionType.EXPLOSION_BOAT, (int)ExplosionType.Boat);
            Assert.Equal((int)eExplosionType.EXPLOSION_HELI, (int)ExplosionType.Heli);
            Assert.Equal((int)eExplosionType.EXPLOSION_HELI2, (int)ExplosionType.Heli2);
            Assert.Equal((int)eExplosionType.EXPLOSION_MINE, (int)ExplosionType.Mine);
            Assert.Equal((int)eExplosionType.EXPLOSION_BARREL, (int)ExplosionType.Barrel);
            Assert.Equal((int)eExplosionType.EXPLOSION_TANK_GRENADE, (int)ExplosionType.TankGrenade);
            Assert.Equal((int)eExplosionType.EXPLOSION_HELI_BOMB, (int)ExplosionType.HeliBomb);
        }

        [Fact]
        public void HudObjectMatchesTheFlashOpcodeTable()
        {
            // FLASH_HUD_OBJECT (0x03E7) accepts 3 armour, 4 health and 8 radar in VC.
            Assert.Equal(3, (int)HudObject.Armor);
            Assert.Equal(4, (int)HudObject.Health);
            Assert.Equal(8, (int)HudObject.Radar);
        }

        [Fact]
        public void ScriptSoundStaysInSyncWithTheScriptTable()
        {
            // ADD_ONE_OFF_SOUND/ADD_CONTINUOUS_SOUND index the eScriptSounds table.
            Assert.Equal(0, (int)ScriptSound.SoundBankAlarmLoop);
            Assert.Equal(68, (int)ScriptSound.SoundTotal);
            Assert.Equal(69, (int)ScriptSound.SoundInvalid);
        }

        [Fact]
        public void MissionAudioSlotsMatchTheAudioManager()
        {
            // MISSION_AUDIO_SLOTS is 2 and both opcodes index 1..2.
            Assert.Equal(1, (int)MissionAudioSlot.Slot1);
            Assert.Equal(2, (int)MissionAudioSlot.Slot2);
        }

        [Fact]
        public void CoronaAndParticleEnumsKeepTheirIds()
        {
            Assert.Equal(0, (int)CoronaType.Star);
            Assert.Equal(1, (int)CoronaType.Normal);
            Assert.Equal(0, (int)FlareType.None);

            // CREATE_SINGLE_PARTICLE indexes tParticleType (ParticleType); ADD_MOVING_PARTICLE_EFFECT
            // indexes eParticleObjectType (ParticleObject). They are different tables.
            Assert.Equal(0, (int)ParticleType.Spark);
            Assert.Equal(13, (int)ParticleType.Flame);
            Assert.Equal(20, (int)ParticleType.Smoke);
            Assert.Equal(42, (int)ParticleType.ExplosionMedium);
            Assert.Equal(82, (int)ParticleType.HeathazeInDist);

            Assert.Equal(0, (int)ParticleObject.PavementSteam);
            Assert.Equal(4, (int)ParticleObject.DarkSmoke);
            Assert.Equal(19, (int)ParticleObject.ExplosionOnce);
            Assert.Equal(21, (int)ParticleObject.CatalinasShotgunflash);
        }

        [Fact]
        public void PlayFrontEndSoundRefusesToRunWithoutAGame()
        {
            // The audio manager is a hardcoded address: outside gta-vc.exe the call would be an
            // uncatchable AV, so the layer checks IsAttached first and reports it as an exception.
            Assert.False(GameplayRuntime.IsAttached);
            GameplayException error = Assert.Throws<GameplayException>(
                () => Audio.PlayFrontEndSound(FrontEndSound.Fail));
            Assert.Contains("no game is attached", error.Message);
        }

        [Fact]
        public void LoadMissionTextRefusesToRunWithoutAGame()
        {
            // LOAD_MISSION_TEXT reads the offset table of the loaded main.scm. Outside the game
            // there is no table to read (and the address would be an AV), so it fails first.
            GameplayException error = Assert.Throws<GameplayException>(
                () => Text.LoadMissionText("MAIN"));
            Assert.Contains("no game is attached", error.Message);
        }
    }
}
