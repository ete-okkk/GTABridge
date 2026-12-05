using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// Weapon metadata (CLEO's <c>Weapon</c> class). It reads the game's <c>aWeaponInfo</c>
    /// table; it does not give or remove weapons. Use <see cref="Ped.GiveWeapon(WeaponType, int)"/>
    /// for that.
    /// </summary>
    public static partial class Weapon
    {
        /// <summary>Model that represents a weapon type in the world/hand.</summary>
        public static Model GetModel(WeaponType weaponType)
        {
            GameplayRuntime.EnsureGameThread();
            if (!IsRealWeapon(weaponType))
                return default(Model);
            CWeaponInfo info = CWeaponInfo.GetWeaponInfo((eWeaponType)(int)weaponType);
            return info == null ? default(Model) : Model.FromId(info.ModelId);
        }

        /// <summary>
        /// Weapon type whose model is <paramref name="modelId"/> (CLEO's
        /// <c>GET_WEAPONTYPE_FOR_MODEL</c>). Returns <c>WeaponType.Unarmed</c> when the model
        /// does not belong to any weapon.
        /// </summary>
        public static WeaponType GetTypeForModel(Model modelId)
        {
            GameplayRuntime.EnsureGameThread();
            if (!modelId.IsValid)
                return WeaponType.Unarmed;

            for (int i = 0; i < 37; i++)
            {
                CWeaponInfo info = CWeaponInfo.GetByIndex(i);
                if (info != null && info.ModelId == modelId.Id)
                    return (WeaponType)i;
            }

            return WeaponType.Unarmed;
        }

        /// <summary>Zero-based weapon slot (0..9) from <c>aWeaponInfo</c>.</summary>
        public static int GetSlot(WeaponType weaponType)
        {
            GameplayRuntime.EnsureGameThread();
            if (!IsRealWeapon(weaponType))
                return -1;
            CWeaponInfo info = CWeaponInfo.GetWeaponInfo((eWeaponType)(int)weaponType);
            return info == null ? -1 : (int)info.WeaponSlot;
        }

        // aWeaponInfo only has entries 0..36 (Camera is the last one). Health, armour and the
        // damage sources share the enum in Sanny but are not weapons in the table.
        private static bool IsRealWeapon(WeaponType weaponType)
        {
            return (int)weaponType >= 0 && (int)weaponType <= 36;
        }
    }
}
