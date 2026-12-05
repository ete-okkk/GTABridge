using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CPathFind wrapper (Vice City 1.0 EN). Instancia global <c>ThePaths</c> @ 0x9B6E5C.
    /// Contiene el array estático de nodos (<c>nodes[9650]</c>).
    /// Offsets y direcciones verificados contra plugin-sdk (CPathFind.h/.cpp).
    /// </summary>
    public class CPathFind
    {
        /// <summary>Dirección de la instancia global <c>ThePaths</c>.</summary>
        public const int ThePathsAddress = 0x9B6E5C;

        /// <summary>Número de nodos (<c>CPathNode nodes[9650]</c>).</summary>
        public const int NodeCount = 9650;

        /// <summary>Tamaño de un nodo.</summary>
        public const int NodeSize = (int)CPathNode._Size;

        public int BaseAddress;

        public CPathFind(IntPtr address) => BaseAddress = address.ToInt32();
        public CPathFind(int address) => BaseAddress = address;

        /// <summary>Instancia global del sistema de pathfinding.</summary>
        public static CPathFind ThePaths => new CPathFind(ThePathsAddress);

        /// <summary>Lee el nodo <paramref name="index"/> del array estático.</summary>
        public CPathNode GetNode(int index)
        {
            if (index < 0 || index >= NodeCount) return default;
            return Memory.ReadStruct<CPathNode>(BaseAddress + index * NodeSize);
        }

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate int _FindNodeClosestToCoors(IntPtr _this, CVector position, byte type, float dist, bool b1, bool b2, bool b3, bool b4);

        /// <summary>
        /// CPathFind::FindNodeClosestToCoors(CVector, uchar, float, bool, bool, bool, bool) — 0x437150.
        /// </summary>
        public int FindNodeClosestToCoors(CVector position, byte type, float dist,
            bool b1, bool b2, bool b3, bool b4)
            => Memory.CallFunction<_FindNodeClosestToCoors>(0x437150)((IntPtr)BaseAddress, position, type, dist, b1, b2, b3, b4);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _GeneratePedCreationCoors(IntPtr _this, float a1, float a2, float a3, float a4,
            float a5, float a6, IntPtr outCoors, IntPtr outI1, IntPtr outI2, IntPtr outF, IntPtr matrix);

        /// <summary>CPathFind::GeneratePedCreationCoors(...) — 0x437B10. (No probado en partida.)</summary>
        public bool GeneratePedCreationCoors(float a1, float a2, float a3, float a4, float a5, float a6,
            IntPtr outCoors, IntPtr outI1, IntPtr outI2, IntPtr outF, IntPtr matrix)
            => Memory.CallFunction<_GeneratePedCreationCoors>(0x437B10)((IntPtr)BaseAddress, a1, a2, a3, a4, a5, a6, outCoors, outI1, outI2, outF, matrix);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _GenerateCarCreationCoors(IntPtr _this, float a1, float a2, float a3, float a4,
            float a5, float a6, bool b, IntPtr outCoors, IntPtr outI1, IntPtr outI2, IntPtr outF, bool b2);

        /// <summary>CPathFind::GenerateCarCreationCoors(...) — 0x4382B0. (No probado en partida.)</summary>
        public bool GenerateCarCreationCoors(float a1, float a2, float a3, float a4, float a5, float a6, bool b,
            IntPtr outCoors, IntPtr outI1, IntPtr outI2, IntPtr outF, bool b2)
            => Memory.CallFunction<_GenerateCarCreationCoors>(0x4382B0)((IntPtr)BaseAddress, a1, a2, a3, a4, a5, a6, b, outCoors, outI1, outI2, outF, b2);
    }
}
