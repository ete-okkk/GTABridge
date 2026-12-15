using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace GTABridge.ViceCity
{
    public partial class CPed
    {
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _FindPlayerPed();
        public static CPed FindPlayerPed()
        {
            IntPtr ptr = Memory.CallFunction<_FindPlayerPed>(0x4BC120)();
            return new CPed(ptr);
        }

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void CPed__AnswerMobile(IntPtr _this);
        public void AnswerMobile()
        {
            Memory.CallFunction<CPed__AnswerMobile>(0x4F5710)((IntPtr)BaseAddress);
        }

        // CPed::RemoveWeaponModel(int modelIndex) 0x4FFD80 (thiscall). A model index of -1
        // means "the current weapon model", which is the call CPed::Undress makes before it
        // destroys the clump. The atomic at m_pCurWeaponAtomic (0x1F0) lives inside that
        // clump, so it must be released first or the next render/AI pass follows a stale
        // pointer into freed memory.
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void CPed__RemoveWeaponModel(IntPtr _this, int modelIndex);
        private static CPed__RemoveWeaponModel _RemoveWeaponModelStorage;
        private static CPed__RemoveWeaponModel _RemoveWeaponModel =>
            _RemoveWeaponModelStorage ?? (_RemoveWeaponModelStorage = Memory.CallFunction<CPed__RemoveWeaponModel>(0x4FFD80));

        /// <summary>
        /// Releases the ped's current weapon model (<c>CPed::RemoveWeaponModel</c>, 0x4FFD80).
        /// <paramref name="modelIndex"/> is a weapon model id, or <c>-1</c> for the one the ped
        /// is holding. The weapon slot itself (type and ammo) is not changed.
        /// </summary>
        public void RemoveWeaponModel(int modelIndex)
        {
            _RemoveWeaponModel((IntPtr)BaseAddress, modelIndex);
        }
    }
}
