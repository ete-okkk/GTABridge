using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CPhoneInfo wrapper (Vice City 1.0 EN). Size: <b>0xA30</b>.
    /// Gestor de los 50 teléfonos públicos. Direcciones verificadas contra plugin-sdk (CPhoneInfo.h/.cpp)
    /// y el binario (<c>Initialise</c> 0x43CC60 pone <c>pCallBackPed</c>@0x7030F0 a 0).
    /// </summary>
    public class CPhoneInfo
    {
        public const int _Size = 0xA30;
        public const int MaxPhones = 50;

        /// <summary>Singleton <c>gPhoneInfo</c> (verificado en el binario: <c>Update</c> se llama con <c>ecx=0x817CF0</c>).</summary>
        public const int GlobalAddress = 0x817CF0;

        /// <summary><c>gPhoneInfo</c>: la tabla de cabinas que usa el juego.</summary>
        public static CPhoneInfo Instance => new CPhoneInfo(GlobalAddress);

        // ---- Globales ----
        public const int PhoneEnableControlsTimerAddress = 0x7030E0;
        public const int DisplayingPhoneMessageAddress = 0x7030E4;
        public const int PhoneDisplayingMessagesAddress = 0x7030E8;
        public const int PickingUpPhoneAddress = 0x7030EC;
        public const int CallBackPedAddress = 0x7030F0;

        public static int PhoneEnableControlsTimer { get => Memory.ReadInt32(PhoneEnableControlsTimerAddress); set => Memory.WriteInt32(PhoneEnableControlsTimerAddress, value); }
        public static bool DisplayingPhoneMessage { get => Memory.Read1bBool(DisplayingPhoneMessageAddress); set => Memory.Write1bBool(DisplayingPhoneMessageAddress, value); }
        public static bool PickingUpPhone { get => Memory.Read1bBool(PickingUpPhoneAddress); set => Memory.Write1bBool(PickingUpPhoneAddress, value); }

        /// <summary>pPhoneDisplayingMessages (CPhone*) @0x7030E8.</summary>
        public static CPhone PhoneDisplayingMessages
        {
            get { int p = Memory.ReadInt32(PhoneDisplayingMessagesAddress); return p != 0 ? new CPhone(p) : null; }
            set => Memory.WriteInt32(PhoneDisplayingMessagesAddress, value != null ? value.BaseAddress : 0);
        }

        /// <summary>pCallBackPed (CPlayerPed*) @0x7030F0.</summary>
        public static CPlayerPed CallBackPed
        {
            get { int p = Memory.ReadInt32(CallBackPedAddress); return p != 0 ? new CPlayerPed(p) : null; }
            set => Memory.WriteInt32(CallBackPedAddress, value != null ? value.BaseAddress : 0);
        }

        public int BaseAddress;
        public CPhoneInfo(IntPtr a) { BaseAddress = a.ToInt32(); }
        public CPhoneInfo(int a) { BaseAddress = a; }

        public int TotalPhones { get => Memory.ReadInt32(BaseAddress + 0x0); set => Memory.WriteInt32(BaseAddress + 0x0, value); }
        public int FirstFreeIndex { get => Memory.ReadInt32(BaseAddress + 0x4); set => Memory.WriteInt32(BaseAddress + 0x4, value); }

        /// <summary>m_aPhones[i] (0x8, stride 0x34).</summary>
        public CPhone GetPhone(int i) => new CPhone(BaseAddress + 0x8 + i * CPhone._Size);

        // ---- Métodos (thiscall) ----
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate int _FindNearestFreePhoneFn(IntPtr _this, IntPtr point);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate int _GrabPhoneFn(IntPtr _this, float x, float y);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisVoidFn(IntPtr _this);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _LoadFn(IntPtr _this, IntPtr buffer, uint structSize);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _SaveFn(IntPtr _this, IntPtr buffer, IntPtr structSize);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _SetPhoneMessageFn(IntPtr _this, int index, IntPtr t1, IntPtr t2, IntPtr t3, IntPtr t4, IntPtr t5, IntPtr t6);

        /// <summary>CPhoneInfo::FindNearestFreePhone — 0x43CBD0.</summary>
        public int FindNearestFreePhone(IntPtr point) => Memory.CallFunction<_FindNearestFreePhoneFn>(0x43CBD0)((IntPtr)BaseAddress, point);
        /// <summary>CPhoneInfo::GrabPhone — 0x43C490.</summary>
        public int GrabPhone(float x, float y) => Memory.CallFunction<_GrabPhoneFn>(0x43C490)((IntPtr)BaseAddress, x, y);
        /// <summary>CPhoneInfo::Initialise — 0x43CC60.</summary>
        public void Initialise() => Memory.CallFunction<_ThisVoidFn>(0x43CC60)((IntPtr)BaseAddress);
        /// <summary>CPhoneInfo::Load — 0x43C2B0.</summary>
        public void Load(IntPtr buffer, uint structSize) => Memory.CallFunction<_LoadFn>(0x43C2B0)((IntPtr)BaseAddress, buffer, structSize);
        /// <summary>CPhoneInfo::Save — 0x43C370.</summary>
        public void Save(IntPtr buffer, IntPtr structSize) => Memory.CallFunction<_SaveFn>(0x43C370)((IntPtr)BaseAddress, buffer, structSize);
        /// <summary>CPhoneInfo::SetPhoneMessage_JustOnce — 0x43C430 (los wchar_t* se guardan: usar buffer nativo persistente, regla 10).</summary>
        public void SetPhoneMessage_JustOnce(int index, IntPtr t1, IntPtr t2, IntPtr t3, IntPtr t4, IntPtr t5, IntPtr t6)
            => Memory.CallFunction<_SetPhoneMessageFn>(0x43C430)((IntPtr)BaseAddress, index, t1, t2, t3, t4, t5, t6);
        /// <summary>CPhoneInfo::Shutdown — 0x43CC50.</summary>
        public void Shutdown() => Memory.CallFunction<_ThisVoidFn>(0x43CC50)((IntPtr)BaseAddress);
        /// <summary>CPhoneInfo::Update — 0x43C600.</summary>
        public void Update() => Memory.CallFunction<_ThisVoidFn>(0x43C600)((IntPtr)BaseAddress);

        // ---- Free functions (cdecl) ----
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _PhonePutDownCBFn(IntPtr association, IntPtr ped);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _PhonePickUpCBFn(IntPtr association, IntPtr phone);

        /// <summary>PhonePutDownCB — 0x43CD70.</summary>
        public static void PhonePutDownCB(IntPtr association, CPed ped) => Memory.CallFunction<_PhonePutDownCBFn>(0x43CD70)(association, ped != null ? (IntPtr)ped.BaseAddress : IntPtr.Zero);
        /// <summary>PhonePickUpCB — 0x43CDE0.</summary>
        public static void PhonePickUpCB(IntPtr association, CPhone phone) => Memory.CallFunction<_PhonePickUpCBFn>(0x43CDE0)(association, phone != null ? (IntPtr)phone.BaseAddress : IntPtr.Zero);
    }
}
