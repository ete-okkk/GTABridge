using GTABridge;
using GTABridge.Gameplay;
using Xunit;

namespace GTABridge.Tests
{
    /// <summary>
    /// 10.8 quality checks that do not need the game: the new wrappers reject values the native
    /// table cannot encode with a <see cref="GameplayException"/> and a fix, and a handle built
    /// before a save load is stale even when the engine reused its slot and address (the
    /// generation stamp). The real save/load and allocation audit run in game
    /// (<c>10.8-quality</c> and <c>10.8-staleness-save</c>).
    /// </summary>
    public class QualityTests
    {
        private static readonly CVector Origin = new CVector(0f, 0f, 0f);

        [Fact]
        public void ParticleOutsideTheTableThrowsWithTheFix()
        {
            // CREATE_SINGLE_PARTICLE indexes tParticleType (0..82). A raw cast would read past
            // the table in the engine; the layer checks the range before the opcode.
            GameplayException error = Assert.Throws<GameplayException>(
                () => Fx.Particle(83, Origin, Origin, 1f));
            Assert.Contains("tParticleType", error.Message);
            Assert.Contains("ParticleType", error.Message);

            Assert.Throws<GameplayException>(() => Fx.Particle(-1, Origin, Origin, 1f));
            Assert.Throws<GameplayException>(
                () => Fx.Particle((ParticleType)200, Origin, Origin, 1f));
        }

        [Fact]
        public void MovingParticleOutsideTheObjectTableThrowsWithTheFix()
        {
            // ADD_MOVING_PARTICLE_EFFECT indexes eParticleObjectType (0..21), a different table.
            GameplayException error = Assert.Throws<GameplayException>(
                () => Fx.MovingParticle((ParticleObject)22, Origin, Origin, 1f, 0, 0, 0, 1000));
            Assert.Contains("eParticleObjectType", error.Message);
            Assert.Contains("ParticleObject", error.Message);

            Assert.Throws<GameplayException>(
                () => Fx.MovingParticle((ParticleObject)(-1), Origin, Origin, 1f, 0, 0, 0, 1000));
        }

        [Fact]
        public void FrontEndSoundOutsideTheEnumThrowsWithTheFix()
        {
            GameplayException error = Assert.Throws<GameplayException>(
                () => Audio.PlayFrontEndSound((FrontEndSound)123));
            Assert.Contains("front-end", error.Message);
            Assert.Contains("PlaySfx", error.Message);

            Assert.Throws<GameplayException>(
                () => Audio.PlayFrontEndSound((FrontEndSound)0));
        }

        [Fact]
        public void LoadMissionTextRejectsANameThatIsNotAnScmString()
        {
            // A null or oversized name would never match the main.scm table and CText can spin
            // forever, so it is rejected before the opcode (see §5.43 of the log).
            GameplayException error = Assert.Throws<GameplayException>(
                () => Text.LoadMissionText((string)null));
            Assert.Contains("1..7", error.Message);

            Assert.Throws<GameplayException>(() => Text.LoadMissionText(string.Empty));
            Assert.Throws<GameplayException>(() => Text.LoadMissionText("TOOLONGX"));
        }

        [Fact]
        public void MissionIndexCannotBeNegative()
        {
            GameplayException error = Assert.Throws<GameplayException>(
                () => Mission.LoadAndLaunch(-1));
            Assert.Contains("0-based", error.Message);
        }

        [Fact]
        public void FlashRejectsAHudObjectViceCityDoesNotHave()
        {
            GameplayException error = Assert.Throws<GameplayException>(
                () => Hud.Flash((HudObject)0));
            Assert.Contains("not a HUD object", error.Message);

            Assert.Throws<GameplayException>(() => Hud.Flash((HudObject)99));
        }

        [Fact]
        public void HandlesFromThePreviousWorldAreStale()
        {
            // A save load bumps GameEvents.GameGeneration. The engine rebuilds the pools and can
            // hand the same slot and address to a different entity, so the wrapper remembers the
            // generation it was built in. This is the pure half of 10.8-staleness-save.
            Assert.False(GameplayRuntime.IsAttached);
            TestSupport.SetGameplayAttached(true);
            int original = TestSupport.WorldGeneration();

            try
            {
                Pickup pickup = Pickup.FromHandle(5);
                CarGenerator generator = CarGenerator.FromHandle(3);

                Assert.True(pickup.Exists);
                Assert.True(generator.Exists);

                // The new world recycles the same handles.
                TestSupport.SetWorldGeneration(original + 1);

                Assert.False(pickup.Exists);
                Assert.False(generator.Exists);
                Assert.NotEqual(pickup, Pickup.FromHandle(5));
                Assert.NotEqual(generator, CarGenerator.FromHandle(3));

                // Rebuilt after the load, the same number is a live handle again.
                Assert.True(Pickup.FromHandle(5).Exists);
                Assert.True(CarGenerator.FromHandle(3).Exists);
            }
            finally
            {
                TestSupport.SetWorldGeneration(original);
                TestSupport.SetGameplayAttached(false);
            }
        }

        [Fact]
        public void DefaultHandlesStayInvalidInAttachedMode()
        {
            TestSupport.SetGameplayAttached(true);
            try
            {
                Assert.False(default(Pickup).Exists);
                Assert.False(default(CarGenerator).Exists);
                Assert.False(default(Sound).Exists);
                Assert.False(default(Blip).Exists);
                Assert.False(default(Entity).Exists);
            }
            finally
            {
                TestSupport.SetGameplayAttached(false);
            }
        }
    }
}
