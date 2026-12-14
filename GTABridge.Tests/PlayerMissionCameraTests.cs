using GTABridge.Gameplay;
using GTABridge.ViceCity;
using Xunit;

namespace GTABridge.Tests
{
    /// <summary>
    /// Pure checks of the 10.6 surface: the typed enums agree with the engine values the
    /// wrappers store, and the weapon layout the new readers assume still matches
    /// <see cref="CWeapon.Size"/>. The state readers themselves run in game
    /// (`10.6-player-mission-camera`).
    /// </summary>
    public class PlayerMissionCameraTests
    {
        [Fact]
        public void WeaponTypeMatchesTheEngineWeaponValues()
        {
            Assert.Equal((int)eWeaponType.WEAPONTYPE_UNARMED, (int)WeaponType.Unarmed);
            Assert.Equal((int)eWeaponType.WEAPONTYPE_PISTOL, (int)WeaponType.Pistol);
            Assert.Equal((int)eWeaponType.WEAPONTYPE_M4, (int)WeaponType.M4);
            Assert.Equal((int)eWeaponType.WEAPONTYPE_CAMERA, (int)WeaponType.Camera);
            Assert.Equal((int)eWeaponType.WEAPONTYPE_ANYWEAPON, (int)WeaponType.AnyWeapon);
        }

        [Fact]
        public void CameraConstantsMatchTheTypedEnums()
        {
            Assert.Equal((int)CameraMode.FollowPed, Camera.ModeFollowPed);
            Assert.Equal((int)CameraMode.Fixed, Camera.ModeFixed);
            Assert.Equal((int)CameraMode.CamOnAString, Camera.ModeCamOnAString);
            Assert.Equal((int)CameraMode.BehindBoat, Camera.ModeBehindBoat);
            Assert.Equal((int)SwitchType.Interpolation, Camera.SwitchSmooth);
            Assert.Equal((int)SwitchType.JumpCut, Camera.SwitchJumpCut);
        }

        [Fact]
        public void PedWeaponLayoutMatchesTheWeaponStructSize()
        {
            // m_aWeapons is CWeapon[10] at 0x408; the next field (m_storedWeapon) starts right
            // after the array, so the size and the slot count cannot drift apart silently.
            Assert.Equal(10, CPed.WeaponSlots);
            Assert.Equal(0x18, CWeapon.Size);
            Assert.Equal(0xF0, CPed.WeaponSlots * CWeapon.Size);
        }

        [Fact]
        public void UnboundPlayerStaysInert()
        {
            // A default handle has no game behind it: the new getters must short-circuit on
            // Exists and never touch game memory outside the game.
            Player player = default(Player);

            Assert.False(player.Exists);
            Assert.Equal(WeaponType.Unarmed, player.CurrentWeapon);
            Assert.Equal(0, player.MaxHealth);
            Assert.Equal(0, player.MaxArmour);
            Assert.False(player.Vehicle.Exists);
            Assert.False(player.Zone.IsValid);
            Assert.False(player.IsOnMission);
        }
    }
}
