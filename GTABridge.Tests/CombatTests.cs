using System;
using GTABridge;
using GTABridge.Gameplay;
using GTABridge.ViceCity;
using Xunit;

namespace GTABridge.Tests
{
    /// <summary>
    /// Pure checks of the 11.4 combat surface: table sizes, guards that must throw before
    /// touching the game and the inert behaviour of default handles. The live firing, bullets,
    /// projectiles and crosshair run in game (<c>11.4-combat</c>).
    /// </summary>
    public class CombatTests
    {
        [Fact]
        public void CombatTableSizesMatchTheEngineArrays()
        {
            Assert.Equal(32, Projectile.MaxCount);
            Assert.Equal(CProjectileInfo.MaxProjectiles, Projectile.MaxCount);
            Assert.Equal(0x1C, (int)CProjectileInfo._Size);
            Assert.Equal(100, Bullet.MaxCount);
            Assert.Equal(CBulletInfo.MaxBulletInfos, Bullet.MaxCount);
            Assert.Equal(0x2C, (int)CBulletInfo._Size);
            Assert.Equal(0x18, CWeapon.Size);
            Assert.Equal(0x1C, (int)CWeaponEffects._Size);
        }

        [Fact]
        public void DefaultHandlesAreInertAndDoNotTouchGameMemory()
        {
            Projectile projectile = default(Projectile);
            Assert.False(projectile.Exists);
            Assert.Equal(WeaponType.Unarmed, projectile.Weapon);
            Assert.Equal(default(CVector), projectile.Position);
            Assert.Equal(0u, projectile.Timer);
            Assert.False(projectile.Source.IsValid);

            Bullet bullet = default(Bullet);
            Assert.False(bullet.Exists);
            Assert.Equal(WeaponType.Unarmed, bullet.Weapon);
            Assert.Equal(default(CVector), bullet.Position);
            Assert.Equal(default(CVector), bullet.Velocity);
            Assert.Equal(0, bullet.Damage);
            Assert.Equal(0u, bullet.DestroyTime);
            Assert.False(bullet.Creator.IsValid);

            Assert.False(Projectile.At(-1).Exists);
            Assert.False(Projectile.At(Projectile.MaxCount).Exists);
            Assert.False(Bullet.At(-1).Exists);
            Assert.False(Bullet.At(Bullet.MaxCount).Exists);

            Projectile outProjectile;
            Bullet outBullet;
            Assert.False(Projectile.TryGetAt(-1, out outProjectile));
            Assert.False(Projectile.TryGetAt(Projectile.MaxCount, out outProjectile));
            Assert.False(Bullet.TryGetAt(-1, out outBullet));
            Assert.False(Bullet.TryGetAt(Bullet.MaxCount, out outBullet));
        }

        [Fact]
        public void CombatGuardsThrowWithARemedyBeforeTouchingTheGame()
        {
            GameplayException fire = Assert.Throws<GameplayException>(() => Combat.Fire(default(Ped)));
            Assert.Contains("Combat.Fire", fire.Message);
            Assert.Contains("no longer exists", fire.Message);

            GameplayException fireAt = Assert.Throws<GameplayException>(
                () => Combat.Fire(default(Ped), new CVector(float.NaN, 0f, 0f)));
            Assert.Contains("Combat.Fire", fireAt.Message);
            Assert.Contains("finite", fireAt.Message);

            GameplayException driveBy = Assert.Throws<GameplayException>(
                () => Combat.FireFromCar(default(Ped)));
            Assert.Contains("Combat.FireFromCar", driveBy.Message);
            Assert.Contains("no longer exists", driveBy.Message);
        }

        [Fact]
        public void BulletAndProjectileSpawnValidateArgumentsBeforeTheGame()
        {
            GameplayException projectileSource = Assert.Throws<GameplayException>(
                () => Projectile.Spawn(default(Entity), WeaponType.Rocket, default(CVector), 1f));
            Assert.Contains("source entity", projectileSource.Message);

            GameplayException bulletCreator = Assert.Throws<GameplayException>(
                () => Bullet.Spawn(default(Entity), WeaponType.M4, default(CVector), default(CVector)));
            Assert.Contains("creator entity", bulletCreator.Message);

            // A bound entity whose handle is stale is rejected too, without touching native code.
            Ped ped = default(Ped);
            Entity invalid = Entity.FromPed(ped);
            Assert.False(invalid.IsValid);
            Assert.Throws<GameplayException>(
                () => Bullet.Spawn(invalid, WeaponType.M4, default(CVector), default(CVector)));
        }

        [Fact]
        public void CrosshairRejectsBadSizesBeforeTheGame()
        {
            Assert.Throws<GameplayException>(() => Crosshair.Show(new CVector(1f, 2f, 3f), 0f));
            Assert.Throws<GameplayException>(() => Crosshair.Show(new CVector(1f, 2f, 3f), -1f));
            Assert.Throws<GameplayException>(() => Crosshair.Show(new CVector(1f, 2f, 3f), float.NaN));
            Assert.Throws<GameplayException>(() => Crosshair.Show(new CVector(1f, 2f, 3f), float.PositiveInfinity));
            Assert.Throws<GameplayException>(() => Crosshair.ValidateSize(0f, "test"));
            Crosshair.ValidateSize(1f, "test");
            Crosshair.ValidateSize(0.25f, "test");
        }
    }
}
