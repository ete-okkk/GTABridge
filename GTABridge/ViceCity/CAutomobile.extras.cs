using System;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// Damage manager and doors of a <see cref="CAutomobile"/> (Vice City 1.0 EN).
    /// <see cref="CHeli"/> and <see cref="CPlane"/> derive from it, so they share both; a
    /// <see cref="CBike"/>, <see cref="CBoat"/> or <see cref="CTrain"/> does not have them.
    /// Offsets verified against plugin-sdk (<c>CAutomobile.h</c>).
    /// </summary>
    public partial class CAutomobile
    {
        // VALIDATE_OFFSET(CAutomobile, m_carDamage, 0x2A0); CVehicle itself is 0x2A0 bytes.
        private const int m_carDamageOffset = 0x2A0;

        // VALIDATE_OFFSET(CAutomobile, m_aDoors, 0x2BC); CDoor is 0x24 bytes (plugin-sdk CDoor.h).
        private const int m_aDoorsOffset = 0x2BC;
        private const int CDoorSize = 0x24;

        /// <summary>
        /// Damage manager of the car (<c>CDamageManager m_carDamage</c>, 0x2A0): doors, panels,
        /// wheels, lights and the engine. <see cref="CDamageManager.ResetDamageStatus"/> puts all
        /// of them back to <c>OK</c>, which is what a repair does.
        /// </summary>
        public CDamageManager DamageManager
        {
            get { return new CDamageManager(BaseAddress + m_carDamageOffset); }
        }

        /// <summary>
        /// Door <paramref name="index"/> as the engine keeps it (<c>m_aDoors[6]</c>, 0x2BC).
        /// The order is <see cref="eDoors"/>: bonnet, boot, front-left, front-right, rear-left and
        /// rear-right. <c>nState</c> is only meaningful after the engine has processed the car at
        /// least once (a fresh door starts as 0, <c>SWINGING</c>).
        /// </summary>
        public CDoor GetDoor(int index)
        {
            if (index < 0 || index >= 6)
                throw new ArgumentOutOfRangeException(nameof(index), "0..5");

            return Memory.ReadStruct<CDoor>(BaseAddress + m_aDoorsOffset + index * CDoorSize);
        }
    }
}
