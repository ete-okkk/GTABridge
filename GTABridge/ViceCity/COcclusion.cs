using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// ActiveOccluderLine wrapper (Vice City 1.0 EN). Size: <b>0x14</b>.
    /// Segmento 2D usado por el sistema de oclusión. Layout verificado contra plugin-sdk (COcclusion.h).
    /// </summary>
    public class ActiveOccluderLine
    {
        public const int _Size = 0x14;

        public int BaseAddress;
        public ActiveOccluderLine(IntPtr a) { BaseAddress = a.ToInt32(); }
        public ActiveOccluderLine(int a) { BaseAddress = a; }

        /// <summary>Origen 2D (0x0).</summary>
        public CVector2D Origin
        {
            get => Memory.ReadVector2D(BaseAddress + 0x0);
            set => Memory.WriteVector2D(BaseAddress + 0x0, value);
        }
        /// <summary>Dirección 2D (0x8).</summary>
        public CVector2D Direction
        {
            get => Memory.ReadVector2D(BaseAddress + 0x8);
            set => Memory.WriteVector2D(BaseAddress + 0x8, value);
        }
        /// <summary>Longitud (0x10).</summary>
        public float Length
        {
            get => Memory.ReadFloat(BaseAddress + 0x10);
            set => Memory.WriteFloat(BaseAddress + 0x10, value);
        }
    }

    /// <summary>
    /// CActiveOccluder wrapper (Vice City 1.0 EN). Size: <b>0x80</b>.
    /// Array global <c>aActiveOccluders[48]</c> @ 0x7EE608 (stride 0x80).
    /// </summary>
    public class CActiveOccluder
    {
        public const int _Size = 0x80;
        public const int MaxLines = 6;

        public int BaseAddress;
        public CActiveOccluder(IntPtr a) { BaseAddress = a.ToInt32(); }
        public CActiveOccluder(int a) { BaseAddress = a; }

        /// <summary>m_lines[i] (0x0 + i*0x14).</summary>
        public ActiveOccluderLine GetLine(int i) => new ActiveOccluderLine(BaseAddress + i * ActiveOccluderLine._Size);

        /// <summary>m_nLinesCount (0x78).</summary>
        public int LinesCount
        {
            get => Memory.ReadInt32(BaseAddress + 0x78);
            set => Memory.WriteInt32(BaseAddress + 0x78, value);
        }
        /// <summary>m_fRadius (0x7C).</summary>
        public float Radius
        {
            get => Memory.ReadFloat(BaseAddress + 0x7C);
            set => Memory.WriteFloat(BaseAddress + 0x7C, value);
        }
    }

    /// <summary>
    /// COccluder wrapper (Vice City 1.0 EN). Size: <b>0x10</b>.
    /// Caja de oclusión. Array global <c>aOccluders[350]</c> @ 0x944148 (stride 0x10).
    /// Direcciones verificadas contra plugin-sdk (COcclusion.h/.cpp).
    /// </summary>
    public class COccluder
    {
        public const int _Size = 0x10;

        public int BaseAddress;
        public COccluder(IntPtr a) { BaseAddress = a.ToInt32(); }
        public COccluder(int a) { BaseAddress = a; }

        public short Length { get => Memory.ReadInt16(BaseAddress + 0x0); set => Memory.WriteInt16(BaseAddress + 0x0, value); }
        public short Width { get => Memory.ReadInt16(BaseAddress + 0x2); set => Memory.WriteInt16(BaseAddress + 0x2, value); }
        public short Height { get => Memory.ReadInt16(BaseAddress + 0x4); set => Memory.WriteInt16(BaseAddress + 0x4, value); }
        public short X { get => Memory.ReadInt16(BaseAddress + 0x6); set => Memory.WriteInt16(BaseAddress + 0x6, value); }
        public short Y { get => Memory.ReadInt16(BaseAddress + 0x8); set => Memory.WriteInt16(BaseAddress + 0x8, value); }
        public short Z { get => Memory.ReadInt16(BaseAddress + 0xA); set => Memory.WriteInt16(BaseAddress + 0xA, value); }
        public ushort Angle { get => Memory.ReadUInt16(BaseAddress + 0xC); set => Memory.WriteUInt16(BaseAddress + 0xC, value); }
        public short ListIndex { get => Memory.ReadInt16(BaseAddress + 0xE); set => Memory.WriteInt16(BaseAddress + 0xE, value); }

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _ProcessLineSegmentFn(IntPtr _this, int corner1, int corner2, IntPtr occl);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _ProcessOneOccluderFn(IntPtr _this, IntPtr occl);

        /// <summary>COccluder::ProcessLineSegment — 0x635270 (thiscall).</summary>
        public bool ProcessLineSegment(int corner1, int corner2, CActiveOccluder occl)
            => Memory.CallFunction<_ProcessLineSegmentFn>(0x635270)((IntPtr)BaseAddress, corner1, corner2, occl != null ? (IntPtr)occl.BaseAddress : IntPtr.Zero);

        /// <summary>COccluder::ProcessOneOccluder — 0x6358D0 (thiscall).</summary>
        public bool ProcessOneOccluder(CActiveOccluder occl)
            => Memory.CallFunction<_ProcessOneOccluderFn>(0x6358D0)((IntPtr)BaseAddress, occl != null ? (IntPtr)occl.BaseAddress : IntPtr.Zero);
    }

    /// <summary>
    /// COcclusion wrapper (Vice City 1.0 EN). Todo estático (cdecl).
    /// Direcciones verificadas contra plugin-sdk (COcclusion.h/.cpp) y el binario.
    /// </summary>
    public static class COcclusion
    {
        // ---- Globales ----
        public const int FarAwayListAddress = 0x6DC420;
        public const int NearbyListAddress = 0x6DC424;
        public const int ListWalkThroughFAAddress = 0x6DC428;
        public const int PreviousListWalkThroughFAAddress = 0x6DC42C;
        public const int ActiveOccludersAddress = 0x7EE608;   // CActiveOccluder[48]
        public const int OccludersAddress = 0x944148;         // COccluder[350]
        public const int NumOccludersOnMapAddress = 0x97877C;
        public const int NumActiveOccludersAddress = 0x97F344;

        public static short FarAwayList { get => Memory.ReadInt16(FarAwayListAddress); set => Memory.WriteInt16(FarAwayListAddress, value); }
        public static short NearbyList { get => Memory.ReadInt16(NearbyListAddress); set => Memory.WriteInt16(NearbyListAddress, value); }
        public static short ListWalkThroughFA { get => Memory.ReadInt16(ListWalkThroughFAAddress); set => Memory.WriteInt16(ListWalkThroughFAAddress, value); }
        public static short PreviousListWalkThroughFA { get => Memory.ReadInt16(PreviousListWalkThroughFAAddress); set => Memory.WriteInt16(PreviousListWalkThroughFAAddress, value); }
        public static int NumOccludersOnMap { get => Memory.ReadInt32(NumOccludersOnMapAddress); set => Memory.WriteInt32(NumOccludersOnMapAddress, value); }
        public static int NumActiveOccluders { get => Memory.ReadInt32(NumActiveOccludersAddress); set => Memory.WriteInt32(NumActiveOccludersAddress, value); }

        public static CActiveOccluder GetActiveOccluder(int i) => new CActiveOccluder(ActiveOccludersAddress + i * CActiveOccluder._Size);
        public static COccluder GetOccluder(int i) => new COccluder(OccludersAddress + i * COccluder._Size);

        // ---- Free globals ----
        public const int OccluderCoorsOnScreenAddress = 0x7D1548; // CVector[8]
        public const int OccluderCoorsAddress = 0x933B60;         // CVector[8]
        public const int OccluderCoorsValidAddress = 0x94C030;    // bool[8]
        public const int MaxXInOccluderAddress = 0x9B5F10;
        public const int MinXInOccluderAddress = 0x9B5F14;
        public const int CenterOnScreenAddress = 0x9B6E10;
        public const int MaxYInOccluderAddress = 0xA0DAD0;
        public const int MinYInOccluderAddress = 0xA0DAD4;

        // ---- Métodos (cdecl) ----
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _SevenFloatVoidFn(float x, float y, float z, float width, float length, float height, float angle);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VoidFn();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _VecThreeFloatBoolFn(CVector pos, float a, float b, float c);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _VecFloatBoolFn(CVector pos, float side);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _FourFloatBoolFn(float lineX, float lineY, float lineDX, float lineDY);

        /// <summary>COcclusion::AddOne — 0x636960.</summary>
        public static void AddOne(float x, float y, float z, float width, float length, float height, float angle)
            => Memory.CallFunction<_SevenFloatVoidFn>(0x636960)(x, y, z, width, length, height, angle);

        /// <summary>COcclusion::Init — 0x636B30.</summary>
        public static void Init() => Memory.CallFunction<_VoidFn>(0x636B30)();

        /// <summary>COcclusion::IsAABoxOccluded — 0x634150.</summary>
        public static bool IsAABoxOccluded(CVector pos, float width, float length, float height)
            => Memory.CallFunction<_VecThreeFloatBoolFn>(0x634150)(pos, width, length, height);

        /// <summary>COcclusion::IsPositionOccluded — 0x634930.</summary>
        public static bool IsPositionOccluded(CVector pos, float side)
            => Memory.CallFunction<_VecFloatBoolFn>(0x634930)(pos, side);

        /// <summary>COcclusion::ProcessBeforeRendering — 0x6363E0.</summary>
        public static void ProcessBeforeRendering() => Memory.CallFunction<_VoidFn>(0x6363E0)();

        /// <summary>DoesInfiniteLineTouchScreen — 0x636B60.</summary>
        public static bool DoesInfiniteLineTouchScreen(float lineX, float lineY, float lineDX, float lineDY)
            => Memory.CallFunction<_FourFloatBoolFn>(0x636B60)(lineX, lineY, lineDX, lineDY);
    }
}
