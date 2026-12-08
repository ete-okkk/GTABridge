using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CRestart wrapper (Vice City 1.0 EN). Everything is static (cdecl).
    /// Respawn points (hospital/police). Addresses verified against plugin-sdk (CRestart.h/.cpp)
    /// and the binary (<c>Initialise</c> 0x443060 sets <c>HospitalRestartPoints</c>@0x94B930 to 0;
    /// <c>AddPoliceRestartPoint</c> reads <c>NumberOfPoliceRestarts</c>@0xA10970).
    /// </summary>
    public static class CRestart
    {
        // ---- Hospital ----
        public const int HospitalRestartPointsAddress = 0x94B930;   // CVector[8]
        public const int HospitalRestartHeadingsAddress = 0x7DD740; // float[8]
        public const int NumberOfHospitalRestartsAddress = 0xA10972;
        public const int FadeInAfterNextDeathAddress = 0xA10B61;

        // ---- Police ----
        public const int PoliceRestartPointsAddress = 0x933B00;     // CVector[8]
        public const int PoliceRestartHeadingsAddress = 0x7DD720;   // float[8]
        public const int NumberOfPoliceRestartsAddress = 0xA10970;
        public const int FadeInAfterNextArrestAddress = 0xA10B18;

        // ---- Override ----
        public const int OverridePositionAddress = 0x975344;        // CVector
        public const int OverrideHeadingAddress = 0x978E54;
        public const int OverrideRestartAddress = 0xA10AF8;
        public const int OverrideHospitalLevelAddress = 0xA10AE6;
        public const int OverridePoliceStationLevelAddress = 0xA10AEA;

        public static CVector GetHospitalRestartPoint(int i) => Memory.ReadVector(HospitalRestartPointsAddress + i * 0xC);
        public static float GetHospitalRestartHeading(int i) => Memory.ReadFloat(HospitalRestartHeadingsAddress + i * 4);
        public static ushort NumberOfHospitalRestarts { get => Memory.ReadUInt16(NumberOfHospitalRestartsAddress); set => Memory.WriteUInt16(NumberOfHospitalRestartsAddress, value); }
        public static bool FadeInAfterNextDeath { get => Memory.Read1bBool(FadeInAfterNextDeathAddress); set => Memory.Write1bBool(FadeInAfterNextDeathAddress, value); }

        public static CVector GetPoliceRestartPoint(int i) => Memory.ReadVector(PoliceRestartPointsAddress + i * 0xC);
        public static float GetPoliceRestartHeading(int i) => Memory.ReadFloat(PoliceRestartHeadingsAddress + i * 4);
        public static ushort NumberOfPoliceRestarts { get => Memory.ReadUInt16(NumberOfPoliceRestartsAddress); set => Memory.WriteUInt16(NumberOfPoliceRestartsAddress, value); }
        public static bool FadeInAfterNextArrest { get => Memory.Read1bBool(FadeInAfterNextArrestAddress); set => Memory.Write1bBool(FadeInAfterNextArrestAddress, value); }

        public static CVector OverridePosition { get => Memory.ReadVector(OverridePositionAddress); set => Memory.WriteVector(OverridePositionAddress, value); }
        public static float OverrideHeading { get => Memory.ReadFloat(OverrideHeadingAddress); set => Memory.WriteFloat(OverrideHeadingAddress, value); }
        public static bool OverrideRestart { get => Memory.Read1bBool(OverrideRestartAddress); set => Memory.Write1bBool(OverrideRestartAddress, value); }
        public static byte OverrideHospitalLevel { get => Memory.ReadByte(OverrideHospitalLevelAddress); set => Memory.WriteByte(OverrideHospitalLevelAddress, value); }
        public static byte OverridePoliceStationLevel { get => Memory.ReadByte(OverridePoliceStationLevelAddress); set => Memory.WriteByte(OverridePoliceStationLevelAddress, value); }

        // ---- Methods (cdecl) ----
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VoidFn();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _BufUIntFn(IntPtr buffer, uint structSize);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _BufUIntPtrFn(IntPtr buffer, IntPtr structSize);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VecFloatFn(ref CVector point, float angle);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _FindClosestFn(ref CVector point, IntPtr storedPoint, IntPtr storedAngle);

        /// <summary>CRestart::LoadAllRestartPoints — 0x4421D0.</summary>
        public static void LoadAllRestartPoints(IntPtr buffer, uint structSize) => Memory.CallFunction<_BufUIntFn>(0x4421D0)(buffer, structSize);
        /// <summary>CRestart::SaveAllRestartPoints — 0x4425B0.</summary>
        public static void SaveAllRestartPoints(IntPtr buffer, IntPtr structSize) => Memory.CallFunction<_BufUIntPtrFn>(0x4425B0)(buffer, structSize);
        /// <summary>CRestart::CancelOverrideRestart — 0x4429D0.</summary>
        public static void CancelOverrideRestart() => Memory.CallFunction<_VoidFn>(0x4429D0)();
        /// <summary>CRestart::OverrideNextRestart — 0x4429E0 (<c>CVector const&amp;</c> = pointer).</summary>
        public static void OverrideNextRestart(ref CVector point, float angle) => Memory.CallFunction<_VecFloatFn>(0x4429E0)(ref point, angle);
        /// <summary>CRestart::FindClosestPoliceRestartPoint — 0x442A10.</summary>
        public static void FindClosestPoliceRestartPoint(ref CVector point, IntPtr storedPoint, IntPtr storedAngle) => Memory.CallFunction<_FindClosestFn>(0x442A10)(ref point, storedPoint, storedAngle);
        /// <summary>CRestart::FindClosestHospitalRestartPoint — 0x442CD0.</summary>
        public static void FindClosestHospitalRestartPoint(ref CVector point, IntPtr storedPoint, IntPtr storedAngle) => Memory.CallFunction<_FindClosestFn>(0x442CD0)(ref point, storedPoint, storedAngle);
        /// <summary>CRestart::AddPoliceRestartPoint — 0x442FC0.</summary>
        public static void AddPoliceRestartPoint(ref CVector point, float angle) => Memory.CallFunction<_VecFloatFn>(0x442FC0)(ref point, angle);
        /// <summary>CRestart::AddHospitalRestartPoint — 0x443010.</summary>
        public static void AddHospitalRestartPoint(ref CVector point, float angle) => Memory.CallFunction<_VecFloatFn>(0x443010)(ref point, angle);
        /// <summary>CRestart::Initialise — 0x443060.</summary>
        public static void Initialise() => Memory.CallFunction<_VoidFn>(0x443060)();
    }
}
