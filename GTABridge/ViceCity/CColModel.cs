using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CColModel wrapper (Vice City 1.0 EN). Size: 0x4C.
    /// Offsets y direcciones verificados contra plugin-sdk (CColModel.h/.cpp) y el
    /// desensamblado (ctor 0x417120; carga desde fichero 0x48A3A0).
    /// <para>
    /// Nota: el <c>m_boundSphere</c> embebido es un <see cref="CSphere"/> (0x10), NO un
    /// <see cref="CColSphere"/> (0x14); el desensamblado lo confirma (radius@0xC, centro@0x0
    /// y <c>m_boundBox</c> justo en 0x10).
    /// </para>
    /// </summary>
    public class CColModel
    {
        public int BaseAddress;

        public CColModel(IntPtr address) => BaseAddress = address.ToInt32();
        public CColModel(int address) => BaseAddress = address;

        private const int m_boundSphereOffset = 0x0;
        private const int m_boundBoxOffset = 0x10;
        private const int m_nNumSpheresOffset = 0x28;
        private const int m_nNumBoxesOffset = 0x2A;
        private const int m_nNumTrianglesOffset = 0x2C;
        private const int m_nNumLinesOffset = 0x2E;
        private const int m_nColStoreIndexOffset = 0x2F;
        private const int m_bLoadedOffset = 0x30;
        private const int m_pSpheresOffset = 0x34;
        private const int m_pLinesOffset = 0x38;
        private const int m_pBoxesOffset = 0x3C;
        private const int m_pVerticesOffset = 0x40;
        private const int m_pTrianglesOffset = 0x44;
        private const int m_pTrianglePlanesOffset = 0x48;

        /// <summary>Esfera envolvente (CSphere, 0x10).</summary>
        public CSphere BoundSphere
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadStruct<CSphere>(BaseAddress + m_boundSphereOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteStruct(BaseAddress + m_boundSphereOffset, value);
        }

        /// <summary>Caja envolvente (CBox, 0x18).</summary>
        public CBox BoundBox
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadStruct<CBox>(BaseAddress + m_boundBoxOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteStruct(BaseAddress + m_boundBoxOffset, value);
        }

        public ushort NumSpheres
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt16(BaseAddress + m_nNumSpheresOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt16(BaseAddress + m_nNumSpheresOffset, value);
        }

        public ushort NumBoxes
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt16(BaseAddress + m_nNumBoxesOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt16(BaseAddress + m_nNumBoxesOffset, value);
        }

        public ushort NumTriangles
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt16(BaseAddress + m_nNumTrianglesOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt16(BaseAddress + m_nNumTrianglesOffset, value);
        }

        public byte NumLines
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + m_nNumLinesOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + m_nNumLinesOffset, value);
        }

        public byte ColStoreIndex
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + m_nColStoreIndexOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + m_nColStoreIndexOffset, value);
        }

        public bool Loaded
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + m_bLoadedOffset) != 0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + m_bLoadedOffset, (byte)(value ? 1 : 0));
        }

        public IntPtr SpheresPtr => (IntPtr)Memory.ReadInt32(BaseAddress + m_pSpheresOffset);
        public IntPtr LinesPtr => (IntPtr)Memory.ReadInt32(BaseAddress + m_pLinesOffset);
        public IntPtr BoxesPtr => (IntPtr)Memory.ReadInt32(BaseAddress + m_pBoxesOffset);
        public IntPtr VerticesPtr => (IntPtr)Memory.ReadInt32(BaseAddress + m_pVerticesOffset);
        public IntPtr TrianglesPtr => (IntPtr)Memory.ReadInt32(BaseAddress + m_pTrianglesOffset);
        public IntPtr TrianglePlanesPtr => (IntPtr)Memory.ReadInt32(BaseAddress + m_pTrianglePlanesOffset);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _Ctor(IntPtr _this);

        /// <summary>CColModel::CColModel() — VC 1.0 EN: 0x417120 (thiscall).</summary>
        public CColModel(int address, bool runCtor) : this(address)
        {
            if (runCtor)
                Memory.CallFunction<_Ctor>(0x417120)((IntPtr)BaseAddress);
        }

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _VoidThis(IntPtr _this);

        /// <summary>CColModel::CalculateTrianglePlanes() — 0x416AE0.</summary>
        public void CalculateTrianglePlanes()
            => Memory.CallFunction<_VoidThis>(0x416AE0)((IntPtr)BaseAddress);

        /// <summary>CColModel::RemoveCollisionVolumes() — 0x4169B0.</summary>
        public void RemoveCollisionVolumes()
            => Memory.CallFunction<_VoidThis>(0x4169B0)((IntPtr)BaseAddress);

        /// <summary>CColModel::RemoveTrianglePlanes() — 0x416AB0.</summary>
        public void RemoveTrianglePlanes()
            => Memory.CallFunction<_VoidThis>(0x416AB0)((IntPtr)BaseAddress);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate int _IntThis(IntPtr _this);

        /// <summary>
        /// CColModel::GetLinkPtr() — 0x416A70.
        /// <para>
        /// <b>PELIGROSO</b>: el original <b>desreferencia</b> <c>m_pTrianglePlanes</c> (0x48)
        /// —&gt; <c>((char*)planes + numTriangles*0x14 + 3) &amp; ~3</c> y lee un dword. Si
        /// <c>m_pTrianglePlanes</c> es null devuelve AV en dirección 0, que en .NET 4 <b>NO</b>
        /// es capturable por <c>try/catch</c> (corrupted state exception) y tumba el juego.
        /// Comprueba <see cref="TrianglePlanesPtr"/> antes de llamar.
        /// </para>
        /// </summary>
        public int GetLinkPtr()
            => Memory.CallFunction<_IntThis>(0x416A70)((IntPtr)BaseAddress);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate int _GetTrianglePoint(IntPtr _this, ref CVector point, int index);

        /// <summary>CColModel::GetTrianglePoint(CVector&amp;, int) — 0x416B40.</summary>
        public int GetTrianglePoint(ref CVector point, int index)
            => Memory.CallFunction<_GetTrianglePoint>(0x416B40)((IntPtr)BaseAddress, ref point, index);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _New(uint size);

        /// <summary>CColModel::operator new(uint) — 0x417100 (cdecl).</summary>
        public static IntPtr New(uint size)
            => Memory.CallFunction<_New>(0x417100)(size);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _Delete(IntPtr data);

        /// <summary>CColModel::operator delete(void*) — 0x4170E0 (cdecl).</summary>
        public static void Delete(IntPtr data)
            => Memory.CallFunction<_Delete>(0x4170E0)(data);
    }
}
