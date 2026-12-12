using System;
using System.Collections;
using System.Reflection;
using GTABridge.Gameplay;
using GTABridge.ViceCity;
using Xunit;

namespace GTABridge.Tests
{
    /// <summary>
    /// The parts of <see cref="CustomPickup"/> that must be safe outside the game: option
    /// validation, the radius state machine, respawn timers and the collected callback. The
    /// native calls live behind <see cref="IPickupBackend"/>; this suite uses a fake.
    /// </summary>
    public class CustomPickupTests
    {
        private sealed class FakeBackend : IPickupBackend
        {
            public bool Ready = true;
            public CVector Player = new CVector(0f, 0f, 0f);
            public bool FailSpawn;
            public int Spawns;
            public int Despawns;
            public int Forgets;
            public int Moves;
            public int Draws;
            public int Effects;
            public bool Useful = true;
            public Model LastModel;

            public bool IsReady
            {
                get { return Ready; }
            }

            public CVector PlayerPosition
            {
                get { return Player; }
            }

            public Model ResolveModel(CustomPickup pickup)
            {
                return pickup.Options.Model;
            }

            public int Spawn(CustomPickup pickup, Model model)
            {
                if (FailSpawn)
                    throw new GameplayException("fake spawn failure");

                Spawns++;
                LastModel = model;
                return Spawns;
            }

            public void Despawn(CustomPickup pickup)
            {
                Despawns++;
            }

            public void Forget(CustomPickup pickup)
            {
                Forgets++;
            }

            public void Move(CustomPickup pickup, CVector position)
            {
                Moves++;
            }

            public void DrawAura(CustomPickup pickup)
            {
                Draws++;
            }

            public void ApplyEffect(CustomPickup pickup)
            {
                Effects++;
            }

            public bool EffectIsUseful(CustomPickup pickup)
            {
                return Useful;
            }
        }

        private static int GetGameGeneration()
        {
            FieldInfo field = typeof(GameEvents).GetField("_gameGeneration",
                BindingFlags.NonPublic | BindingFlags.Static);
            return (int)field.GetValue(null);
        }

        private static void SetGameGeneration(int value)
        {
            typeof(GameEvents).GetField("_gameGeneration", BindingFlags.NonPublic | BindingFlags.Static)
                .SetValue(null, value);
        }

        [Fact]
        public void OptionsRejectBadRadiusAndRespawn()
        {
            Assert.Throws<GameplayException>(() =>
                new PickupOptions { Radius = 0f }.Validate());
            Assert.Throws<GameplayException>(() =>
                new PickupOptions { Radius = 101f }.Validate());
            Assert.Throws<GameplayException>(() =>
                new PickupOptions { Respawn = TimeSpan.Zero }.Validate());
            Assert.Throws<GameplayException>(() =>
                new PickupOptions { Respawn = TimeSpan.FromDays(2) }.Validate());
            Assert.Throws<GameplayException>(() =>
                new PickupOptions { AuraSize = 0f }.Validate());

            new PickupOptions { Radius = 2f }.Validate();
            new PickupOptions { Respawn = TimeSpan.FromSeconds(30) }.Validate();
        }

        [Fact]
        public void OptionsRejectBadKindsAndTextKey()
        {
            Assert.Throws<GameplayException>(() =>
                new PickupOptions { Kind = PickupKind.Weapon(eWeaponType.WEAPONTYPE_M4, 0) }.Validate());
            Assert.Throws<GameplayException>(() =>
                new PickupOptions { Kind = PickupKind.Money(0) }.Validate());
            Assert.Throws<GameplayException>(() =>
                new PickupOptions { TextKey = "12345678" }.Validate());

            new PickupOptions { TextKey = "PICKUP1" }.Validate();
        }

        [Fact]
        public void OptionsCloneIsIndependent()
        {
            PickupOptions original = new PickupOptions
            {
                Radius = 3f,
                Kind = PickupKind.Money(50),
                Respawn = TimeSpan.FromSeconds(5),
            };

            PickupOptions copy = original.Clone();
            copy.Radius = 9f;

            Assert.Equal(3f, original.Radius);
            Assert.Equal(9f, copy.Radius);
            Assert.Equal(original.Kind.ToString(), copy.Kind.ToString());
        }

        [Fact]
        public void ManagerCollectsInsideRadiusAndRunsTheCallback()
        {
            FakeBackend backend = new FakeBackend();
            PickupManager manager = new PickupManager(backend);
            int callbacks = 0;
            CustomPickup pickup = CustomPickup.Create(manager, new PickupOptions
            {
                Radius = 2f,
                OnCollected = p => callbacks++,
            });

            Assert.True(pickup.IsAlive);
            Assert.Equal(1, backend.Spawns);

            backend.Player = new CVector(100f, 0f, 0f);
            manager.Tick(1000);
            Assert.True(pickup.IsAlive);
            Assert.Equal(1, backend.Draws);
            Assert.Equal(0, backend.Effects);

            backend.Player = new CVector(1f, 0f, 0f);
            manager.Tick(1016);

            Assert.False(pickup.IsAlive);
            Assert.True(pickup.IsRemoved);
            Assert.True(pickup.HasBeenCollected);
            Assert.Equal(1, backend.Despawns);
            Assert.Equal(1, backend.Effects);
            Assert.Equal(1, callbacks);
        }

        [Fact]
        public void NativeRequirementKeepsThePickupWhenTheEffectIsNotUseful()
        {
            FakeBackend backend = new FakeBackend { Useful = false };
            PickupManager manager = new PickupManager(backend);
            CustomPickup pickup = CustomPickup.Create(manager, new PickupOptions { Radius = 2f });

            manager.Tick(1000);

            Assert.True(pickup.IsAlive);
            Assert.Equal(0, backend.Despawns);
            Assert.Equal(0, backend.Effects);
            Assert.Equal(1, backend.Draws);

            backend.Useful = true;
            manager.Tick(1016);

            Assert.False(pickup.IsAlive);
            Assert.Equal(1, backend.Effects);
        }

        [Fact]
        public void CustomConditionOverridesTheNativeRequirement()
        {
            FakeBackend backend = new FakeBackend();
            PickupManager manager = new PickupManager(backend);
            int asked = 0;
            CustomPickup pickup = CustomPickup.Create(manager, new PickupOptions
            {
                Radius = 2f,
                CanCollect = p =>
                {
                    asked++;
                    return asked >= 2;
                },
            });

            manager.Tick(1000);
            Assert.True(pickup.IsAlive);
            Assert.Equal(1, asked);

            manager.Tick(1016);
            Assert.False(pickup.IsAlive);
            Assert.Equal(2, asked);
        }

        [Fact]
        public void ThrowingConditionLeavesThePickupInTheWorld()
        {
            FakeBackend backend = new FakeBackend();
            PickupManager manager = new PickupManager(backend);
            CustomPickup pickup = CustomPickup.Create(manager, new PickupOptions
            {
                Radius = 1f,
                CanCollect = p => throw new InvalidOperationException("boom"),
            });

            manager.Tick(1000);

            Assert.True(pickup.IsAlive);
            Assert.Equal(0, backend.Effects);
        }

        [Fact]
        public void RespawnWaitsForItsTimerAndNeverDoesNot()
        {
            FakeBackend backend = new FakeBackend();
            PickupManager manager = new PickupManager(backend);
            CustomPickup pickup = CustomPickup.Create(manager, new PickupOptions
            {
                Radius = 1f,
                Respawn = TimeSpan.FromMilliseconds(500),
            });

            manager.Tick(1000);
            Assert.True(pickup.IsCollected);
            Assert.Equal(1, backend.Spawns);

            manager.Tick(1499);
            Assert.True(pickup.IsCollected);

            manager.Tick(1500);
            Assert.True(pickup.IsAlive);
            Assert.Equal(2, backend.Spawns);

            CustomPickup never = CustomPickup.Create(manager, new PickupOptions { Radius = 1f });
            manager.Tick(2000);
            Assert.True(never.IsRemoved);
            Assert.False(never.IsCollected);
        }

        [Fact]
        public void RemoveIsIdempotentAndRespawnNowRevives()
        {
            FakeBackend backend = new FakeBackend();
            PickupManager manager = new PickupManager(backend);
            CustomPickup pickup = CustomPickup.Create(manager, new PickupOptions { Radius = 1f });

            pickup.Remove();
            pickup.Remove();
            Assert.True(pickup.IsRemoved);
            Assert.Equal(1, backend.Despawns);

            // A removed pickup is purged by the next tick; RespawnNow must register it again.
            manager.Tick(500);
            pickup.RespawnNow();
            Assert.True(pickup.IsAlive);
            Assert.Equal(2, backend.Spawns);
        }

        [Fact]
        public void PickupCollectedEventReportsEveryCollection()
        {
            FakeBackend backend = new FakeBackend();
            PickupManager manager = new PickupManager(backend);
            CustomPickup seen = null;
            Action<CustomPickup> handler = p => seen = p;

            CustomPickup.PickupCollected += handler;
            try
            {
                CustomPickup pickup = CustomPickup.Create(manager, new PickupOptions { Radius = 1f });
                manager.Tick(1000);
                Assert.Same(pickup, seen);
            }
            finally
            {
                CustomPickup.PickupCollected -= handler;
            }
        }

        [Fact]
        public void CoroutineHandlerRunsThroughWait()
        {
            FakeBackend backend = new FakeBackend();
            PickupManager manager = new PickupManager(backend);
            bool ran = false;
            CustomPickup pickup = CustomPickup.Create(manager, new PickupOptions
            {
                Radius = 1f,
                OnCollectedRoutine = delegate
                {
                    return Routine();
                },
            });

            IEnumerator Routine()
            {
                yield return Wait.Frames(1);
                ran = true;
            }

            manager.Tick(1000);
            Assert.True(pickup.HasBeenCollected);
            Assert.False(ran);

            manager.Tick(1001);
            Assert.True(ran);
        }

        [Fact]
        public void PersistentPickupIsRecreatedAfterAWorldChange()
        {
            FakeBackend backend = new FakeBackend();
            PickupManager manager = new PickupManager(backend);

            CustomPickup persistent = CustomPickup.Create(manager, new PickupOptions
            {
                Radius = 1f,
                Persistent = true,
            });
            CustomPickup transient = CustomPickup.Create(manager, new PickupOptions
            {
                Radius = 1f,
                Persistent = false,
            });

            Assert.Equal(2, backend.Spawns);

            int generation = GetGameGeneration();
            try
            {
                SetGameGeneration(generation + 1);
                manager.Tick(2000);

                Assert.True(persistent.IsAlive);
                Assert.True(persistent.Persistent);
                Assert.True(transient.IsRemoved);
                Assert.Equal(3, backend.Spawns);
            }
            finally
            {
                SetGameGeneration(generation);
            }
        }

        [Fact]
        public void PositionAndRadiusAreValidated()
        {
            FakeBackend backend = new FakeBackend();
            PickupManager manager = new PickupManager(backend);
            CustomPickup pickup = CustomPickup.Create(manager, new PickupOptions { Radius = 1f });

            Assert.Throws<GameplayException>(() => pickup.Radius = 0f);
            Assert.Throws<GameplayException>(() => pickup.Radius = float.NaN);
            Assert.Throws<GameplayException>(() =>
                pickup.Position = new CVector(float.NaN, 0f, 0f));

            pickup.Position = new CVector(5f, 6f, 7f);
            Assert.Equal(1, backend.Moves);
            Assert.Equal(5f, pickup.Position.X);
        }

        [Fact]
        public void KindHasReadableText()
        {
            Assert.Equal("Money(250)", PickupKind.Money(250).ToString());
            Assert.Equal("Health", PickupKind.Health.ToString());
            Assert.Equal("Weapon(WEAPONTYPE_M4, 200)",
                PickupKind.Weapon(eWeaponType.WEAPONTYPE_M4, 200).ToString());
        }

        [Fact]
        public void PickupSlotLookupIsBoundsChecked()
        {
            CPickup pickup;
            Assert.False(CPickups.TryGet(-1, out pickup));
            Assert.False(CPickups.TryGet(CPickups.MaxPickUps, out pickup));
            Assert.False(CPickups.TryGetActive(-1, out pickup));
        }
    }
}
