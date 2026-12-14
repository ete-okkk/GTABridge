using System;
using GTABridge.Gameplay;
using Xunit;

namespace GTABridge.Tests
{
    /// <summary>
    /// The pure part of the ped readable state: enum values, the invalid slot guard and the
    /// fact that a <c>default</c> ped never reaches game memory. The getters themselves are
    /// exercised in game (they read the engine fields).
    /// </summary>
    public class PedStateTests
    {
        [Fact]
        public void PedProofsAreOneBitEach()
        {
            Assert.Equal(0, (int)PedProofs.None);
            Assert.Equal(1, (int)PedProofs.Bullet);
            Assert.Equal(2, (int)PedProofs.Fire);
            Assert.Equal(4, (int)PedProofs.Explosion);
            Assert.Equal(8, (int)PedProofs.Collision);
            Assert.Equal(16, (int)PedProofs.Melee);
            Assert.Equal(31, (int)PedProofs.All);
        }

        [Fact]
        public void PedThreatMatchesTheEngineMasks()
        {
            Assert.Equal(1 << 4, (int)PedThreat.CivilianMale);
            Assert.Equal(1 << 7, (int)PedThreat.Gang1);
            Assert.Equal(1 << 19, (int)PedThreat.Special);
            Assert.Equal(1 << 20, (int)PedThreat.Gun);
            Assert.Equal(1 << 25, (int)PedThreat.DeadPeds);
            Assert.Equal(0xFFFFF, (int)PedThreat.AllPedTypes);
            Assert.Equal(0x3F00000, (int)PedThreat.AllThreats);
            Assert.Equal(0x3FFFFFF, (int)PedThreat.All);
            Assert.Equal(0x3FFFFFF, (int)(PedThreat.AllPedTypes | PedThreat.AllThreats));
        }

        [Fact]
        public void DefaultPedStateIsEmptyAndDoesNotTouchThePool()
        {
            Ped ped = default(Ped);

            Assert.False(ped.IsFrozen);
            Assert.False(ped.IsVisible);
            Assert.False(ped.IsBleeding);
            Assert.False(ped.IsInAir);
            Assert.False(ped.IsLanding);
            Assert.False(ped.IsRunning);
            Assert.False(ped.IsAimingGun);
            Assert.False(ped.IsPointingGunAt);
            Assert.False(ped.IsLooking);
            Assert.False(ped.IsTalking);
            Assert.False(ped.IsFiringWeapon);
            Assert.False(ped.HeedsThreats);
            Assert.False(ped.StaysInSamePlace);
            Assert.False(ped.CantBeDraggedOut);
            Assert.False(ped.KnockedUpIntoAir);
            Assert.False(ped.HasFallenDown);
            Assert.False(ped.HasMoneyFromScript);
            Assert.False(ped.DrownsInWater);
            Assert.False(ped.CanBeShotInVehicle);
            Assert.False(ped.StaysInCarWhenJacked);
            Assert.False(ped.NeverTargeted);
            Assert.False(ped.IsOnlyDamagedByPlayer);

            Assert.Equal(PedProofs.None, ped.Proofs);
            Assert.Equal(0, ped.Money);
            Assert.Equal(0, ped.Accuracy);
            Assert.Equal(0, (int)ped.AnimGroup);
            Assert.Null(ped.Personality);
            Assert.Equal(PedThreat.None, ped.ThreatSearch);
        }

        [Fact]
        public void GetWeaponRejectsASlotOutsideOneToTen()
        {
            GameplayException error = Assert.Throws<GameplayException>(
                () => default(Ped).GetWeapon((WeaponSlot)0));
            Assert.Contains("1..10", error.Message);

            Assert.Throws<GameplayException>(
                () => default(Ped).GetWeapon((WeaponSlot)11));
        }

        [Fact]
        public void GetWeaponWithAValidSlotNeedsALivePed()
        {
            GameplayException error = Assert.Throws<GameplayException>(
                () => default(Ped).GetWeapon(WeaponSlot.Slot1));
            Assert.Contains("Ped.GetWeapon", error.Message);
        }

        [Fact]
        public void SettersStillRejectAStalePed()
        {
            Assert.Throws<GameplayException>(() => default(Ped).SetProofs(PedProofs.None));
            Assert.Throws<GameplayException>(() => default(Ped).SetThreatSearch(PedThreat.None));
        }
    }
}
