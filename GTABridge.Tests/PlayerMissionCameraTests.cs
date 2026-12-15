using GTABridge;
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
        public void CameraWeaponModesAndAimDefaultsArePinned()
        {
            Assert.Equal(7, (int)CameraMode.Sniper);
            Assert.Equal(8, (int)CameraMode.RocketLauncher);
            Assert.Equal(16, (int)CameraMode.FirstPerson);
            Assert.Equal(34, (int)CameraMode.M16FirstPerson);
            Assert.Equal(45, (int)CameraMode.HelicannonFirstPerson);
            Assert.Equal(46, (int)CameraMode.Camera);

            Assert.True(Camera.IsWeaponMode(CameraMode.Sniper));
            Assert.True(Camera.IsWeaponMode(CameraMode.RocketLauncher));
            Assert.True(Camera.IsWeaponMode(CameraMode.FirstPerson));
            Assert.True(Camera.IsWeaponMode(CameraMode.M16FirstPerson));
            Assert.True(Camera.IsWeaponMode(CameraMode.HelicannonFirstPerson));
            Assert.True(Camera.IsWeaponMode(CameraMode.Camera));
            Assert.False(Camera.IsWeaponMode(CameraMode.FollowPed));
            Assert.False(Camera.IsWeaponMode(CameraMode.Fixed));

            Assert.Equal(20f, Camera.MinFieldOfView);
            Assert.Equal(150f, Camera.MaxFieldOfView);
            Assert.Equal(0.53f, Camera.DefaultAimPointX);
            Assert.Equal(0.40f, Camera.DefaultAimPointY);
        }

        [Fact]
        public void CameraGuardsRejectBadValuesBeforeTouchingTheGame()
        {
            Assert.Throws<GameplayException>(() => Camera.FieldOfView = 19.9f);
            Assert.Throws<GameplayException>(() => Camera.FieldOfView = 150.1f);
            Assert.Throws<GameplayException>(() => Camera.FieldOfView = float.NaN);
            Assert.Throws<GameplayException>(() => Camera.FieldOfView = float.PositiveInfinity);

            Assert.Throws<GameplayException>(() => Camera.AimPoint = new CVector2D(-0.1f, 0.5f));
            Assert.Throws<GameplayException>(() => Camera.AimPoint = new CVector2D(0.5f, 1.1f));
            Assert.Throws<GameplayException>(() => Camera.AimPoint = new CVector2D(float.NaN, 0.5f));
            Assert.Throws<GameplayException>(() => Camera.SetWeaponMode(CameraMode.FollowPed));
            Assert.Throws<GameplayException>(() => Camera.SetWeaponMode((CameraMode)999));

            CVector source, target;
            Assert.Throws<GameplayException>(() => Camera.GetAimRay(0f,
                new CVector(1f, 2f, 3f), out source, out target));
            Assert.Throws<GameplayException>(() => Camera.GetAimRay(-5f,
                new CVector(1f, 2f, 3f), out source, out target));
            Assert.Throws<GameplayException>(() => Camera.GetAimRay(float.NaN,
                new CVector(1f, 2f, 3f), out source, out target));
            Assert.Throws<GameplayException>(() => Camera.GetAimRay(float.PositiveInfinity,
                new CVector(1f, 2f, 3f), out source, out target));
            Assert.Throws<GameplayException>(() => Camera.GetAimRay(100f,
                new CVector(float.NaN, 2f, 3f), out source, out target));
            Assert.Throws<GameplayException>(() => Camera.GetAimRay(100f,
                new CVector(1f, float.PositiveInfinity, 3f), out source, out target));
            Assert.Throws<GameplayException>(() => Camera.GetAimRay(100f,
                new CVector(1f, 2f, float.NegativeInfinity), out source, out target));

            // The pure validators accept the boundary values.
            Camera.ValidateFieldOfView(20f, "test");
            Camera.ValidateFieldOfView(150f, "test");
            Camera.ValidateAimPoint(0f, 0f, "test");
            Camera.ValidateAimPoint(1f, 1f, "test");
            Camera.ValidateAimRay(0.1f, new CVector(1f, 2f, 3f), "test");
            Camera.ValidateAimRay(100f, default(CVector), "test");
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
