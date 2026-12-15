using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>Remaining static helpers of <see cref="CWeaponInfo"/> (Vice City 1.0 EN).</summary>
    public partial class CWeaponInfo
    {
        private const int FindWeaponFireTypeAddr = 0x5D5170;

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate eWeaponFire _FindWeaponFireTypeFn(IntPtr name);

        private static readonly object NameLock = new object();
        private static IntPtr _nameBuffer;

        /// <summary>
        /// <c>CWeaponInfo::FindWeaponFireType(char*)</c> (0x5D5170): maps a weapon.dat fire-type
        /// name to <see cref="eWeaponFire"/>. Uses a persistent ANSI buffer so the native
        /// char* argument never points at a marshaler temporary.
        /// </summary>
        public static eWeaponFire FindWeaponFireType(string name)
        {
            if (string.IsNullOrEmpty(name))
                return eWeaponFire.WEAPON_FIRE_MELEE;

            lock (NameLock)
            {
                if (_nameBuffer == IntPtr.Zero)
                    _nameBuffer = Memory.AllocateZeroed(64);
                Memory.ZeroMemory(_nameBuffer, 64);
                int length = name.Length > 63 ? 63 : name.Length;
                for (int i = 0; i < length; i++)
                    Marshal.WriteByte(_nameBuffer, i, (byte)name[i]);
                return Memory.CallFunction<_FindWeaponFireTypeFn>(FindWeaponFireTypeAddr)(_nameBuffer);
            }
        }
    }
}
