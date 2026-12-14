using System;
using System.Runtime.CompilerServices;
using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// Generic combat helpers built on the <c>CWeapon</c> fire methods. They operate on the
    /// weapon the ped already holds (select it with <see cref="Ped.SetCurrentWeapon(WeaponType)"/>)
    /// and return the native result: <c>true</c> when the shot was actually fired.
    ///
    /// <code>
    /// Player.Local.SetProtected(true);                 // keep the test shots harmless
    /// Combat.Fire(Player.Local.Ped);                   // on-foot shot with the weapon in hand
    /// Combat.FireFromCar(Player.Local.Ped, false, true); // drive-by shot to the right
    /// </code>
    ///
    /// <para>
    /// The methods do not load weapon models or give weapons: like the rest of the easy layer,
    /// the mod streams the model and equips the ped first. A stale handle, an unarmed ped or a
    /// ped that is not in a vehicle gives a <see cref="GameplayException"/> with the fix.
    /// </para>
    /// </summary>
    public static class Combat
    {
        /// <summary>
        /// Fires the weapon in the ped's hand with <c>CWeapon::Fire</c> (0x5D45E0), letting the
        /// game compute the muzzle position from the ped. The weapon dispatch follows its type
        /// (instant hit, shotgun, projectile, area effect or melee).
        /// </summary>
        public static bool Fire(Ped shooter)
        {
            CWeapon weapon = ActiveWeapon(shooter, "Combat.Fire");
            return FireNative(weapon, shooter.Raw);
        }

        /// <summary>
        /// Fires the weapon in the ped's hand from an explicit world position
        /// (<c>CWeapon::Fire</c>, 0x5D45E0).
        /// </summary>
        public static bool Fire(Ped shooter, CVector sourcePosition)
        {
            ValidatePosition(sourcePosition, "Combat.Fire");
            CWeapon weapon = ActiveWeapon(shooter, "Combat.Fire");
            return FireNative(weapon, shooter.Raw, sourcePosition);
        }

        /// <summary>
        /// Fires a drive-by shot from the vehicle the ped is sitting in (<c>CWeapon::FireFromCar</c>,
        /// 0x5D44E0): <paramref name="lookLeft"/> and <paramref name="lookRight"/> select the side
        /// the shot aims at. The native drive-by auto-aim picks a nearby target in that direction.
        /// </summary>
        public static bool FireFromCar(Ped shooter, bool lookLeft = false, bool lookRight = false)
        {
            CWeapon weapon = ActiveWeapon(shooter, "Combat.FireFromCar");
            CVehicle vehicle = shooter.Raw.Vehicle;
            if (vehicle == null || !vehicle.IsValid)
            {
                throw new GameplayException(
                    "Combat.FireFromCar: the ped is not inside a vehicle.\n" +
                    "        Put the ped in a car first (Ped.WarpIntoCar or Player.WarpIntoCar) and " +
                    "call this once per frame while driving.");
            }

            return FireFromCarNative(weapon, vehicle, lookLeft, lookRight);
        }

        private static CWeapon ActiveWeapon(Ped shooter, string action)
        {
            GameplayRuntime.EnsureGameThread();
            if (!shooter.Exists || shooter.Raw == null)
                throw GameplayException.Stale("ped", action);

            int slot = shooter.Raw.ActiveWeaponSlot;
            if (slot < 0 || slot >= CPed.WeaponSlots)
            {
                throw new GameplayException(
                    action + ": the active weapon slot is " + slot + ", outside 0.." +
                    (CPed.WeaponSlots - 1) + ".\n" +
                    "        Select a weapon with Ped.SetCurrentWeapon(WeaponType...).");
            }

            CWeapon weapon = shooter.Raw.GetWeapon(slot);
            int type = (int)weapon.WeaponType;
            if (type <= (int)eWeaponType.WEAPONTYPE_UNARMED || type > 36)
            {
                throw new GameplayException(
                    action + ": the ped has no usable weapon in hand (slot " + slot +
                    ", type " + type + ").\n" +
                    "        Give it one with Ped.GiveWeapon(WeaponType..., ammo), load the weapon " +
                    "model and call Ped.SetCurrentWeapon.");
            }

            return weapon;
        }

        // Kept out of line so the guards above throw outside the game without the JIT touching
        // the native weapon wrapper.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static bool FireNative(CWeapon weapon, CPed shooter)
        {
            return weapon.Fire(shooter);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static bool FireNative(CWeapon weapon, CPed shooter, CVector sourcePosition)
        {
            return weapon.Fire(shooter, ref sourcePosition);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static bool FireFromCarNative(CWeapon weapon, CVehicle vehicle, bool lookLeft, bool lookRight)
        {
            return weapon.FireFromCar(vehicle, lookLeft, lookRight);
        }

        private static void ValidatePosition(CVector position, string operation)
        {
            if (!IsFinite(position.X) || !IsFinite(position.Y) || !IsFinite(position.Z))
            {
                throw new GameplayException(
                    operation + ": the source position contains NaN or infinity.\n" +
                    "        Pass finite world coordinates.");
            }
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }

    /// <summary>
    /// The game's 3D weapon crosshair/target marker (<c>CWeaponEffects</c>, the global
    /// <c>gCrossHair</c> at 0x9786EC). <see cref="Show"/> marks a world position with a colour
    /// and size; the engine's <c>CWeaponEffects::Render</c> draws it every frame while active.
    /// Call <see cref="Clear"/> when the target is lost, or call <see cref="Show"/> again each
    /// frame while it must stay visible.
    /// </summary>
    public static class Crosshair
    {
        /// <summary>True while the marker is active (<c>CWeaponEffects::m_bActive</c>).</summary>
        public static bool Visible
        {
            get
            {
                GameplayRuntime.EnsureGameThread();
                return CWeaponEffects.Global.Active;
            }
        }

        /// <summary>World position the marker is drawn at.</summary>
        public static CVector Position
        {
            get
            {
                GameplayRuntime.EnsureGameThread();
                return CWeaponEffects.Global.Position;
            }
            set
            {
                GameplayRuntime.EnsureGameThread();
                CWeaponEffects.Global.Position = value;
            }
        }

        /// <summary>Marker colour. Set before <see cref="Show"/>; <see cref="Show(CVector,CRGBA,float)"/> does it for you.</summary>
        public static CRGBA Color
        {
            get
            {
                GameplayRuntime.EnsureGameThread();
                return CWeaponEffects.Global.Color;
            }
            set
            {
                GameplayRuntime.EnsureGameThread();
                CWeaponEffects.Global.Color = value;
            }
        }

        /// <summary>Marker size in world units. <see cref="Show"/> rejects non-positive or non-finite values.</summary>
        public static float Size
        {
            get
            {
                GameplayRuntime.EnsureGameThread();
                return CWeaponEffects.Global.Size;
            }
            set
            {
                ValidateSize(value, "Crosshair.Size");
                GameplayRuntime.EnsureGameThread();
                CWeaponEffects.Global.Size = value;
            }
        }

        /// <summary>Marker rotation in radians (<c>CWeaponEffects::m_fRotation</c>).</summary>
        public static float Rotation
        {
            get
            {
                GameplayRuntime.EnsureGameThread();
                return CWeaponEffects.Global.Rotation;
            }
            set
            {
                GameplayRuntime.EnsureGameThread();
                CWeaponEffects.Global.Rotation = value;
            }
        }

        /// <summary>
        /// Shows the crosshair at <paramref name="position"/> with <paramref name="color"/> and
        /// <paramref name="size"/> through <c>CWeaponEffects::MarkTarget</c> (0x5D5060). The
        /// engine's <c>Render</c> draws it while active; call <see cref="Clear"/> to hide it.
        /// </summary>
        public static void Show(CVector position, CRGBA color, float size = 1f)
        {
            ValidateSize(size, "Crosshair.Show");
            GameplayRuntime.EnsureGameThread();
            ShowNative(position, color, size);
        }

        /// <summary>Shows the crosshair with the default red colour.</summary>
        public static void Show(CVector position, float size = 1f)
        {
            Show(position, CRGBA.Red, size);
        }

        /// <summary>Hides the crosshair (<c>CWeaponEffects::ClearCrossHair</c>, 0x5D5050).</summary>
        public static void Clear()
        {
            GameplayRuntime.EnsureGameThread();
            CWeaponEffects.ClearCrossHair();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void ShowNative(CVector position, CRGBA color, float size)
        {
            CWeaponEffects.Global.Color = color;
            CWeaponEffects.MarkTarget(position, color.r, color.g, color.b, color.a, size);
        }

        internal static void ValidateSize(float size, string operation)
        {
            if (float.IsNaN(size) || float.IsInfinity(size) || size <= 0f)
            {
                throw new GameplayException(
                    operation + ": size " + size + " must be a finite positive number.\n" +
                    "        Use a value such as 1.0 or 1.5 world units.");
            }
        }
    }
}
