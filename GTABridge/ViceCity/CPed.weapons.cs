namespace GTABridge.ViceCity
{
    public partial class CPed
    {
        /// <summary><c>CPed::m_aWeapons</c> (CWeapon[10], 0x408).</summary>
        private const int m_aWeaponsOffset = 0x408;

        /// <summary>Weapon slots the ped carries (<c>TOTAL_WEAPON_SLOTS</c>).</summary>
        public const int WeaponSlots = 10;

        /// <summary>
        /// Weapon in a slot of <c>m_aWeapons</c> (0..9). It is the storage the engine uses;
        /// changing <see cref="CWeapon.WeaponType"/> here edits the inventory directly, while the
        /// script opcodes do the bookkeeping (ammo, model, HUD).
        /// </summary>
        public CWeapon GetWeapon(int slot)
        {
            if (slot < 0 || slot >= WeaponSlots)
                throw new System.ArgumentOutOfRangeException(nameof(slot), "0..9 (CPed.WeaponSlots)");

            return new CWeapon(BaseAddress + m_aWeaponsOffset + slot * CWeapon.Size);
        }

        /// <summary>
        /// Slot of the weapon in hand (<c>CPed::m_currentWeapon</c>, 0x504). It is the index
        /// <see cref="GetWeapon"/> takes, not the 1-based <see cref="WeaponSlot"/> the opcodes use.
        /// </summary>
        public int ActiveWeaponSlot
        {
            get => byteWepSlot;
            set => byteWepSlot = (byte)value;
        }
    }
}
