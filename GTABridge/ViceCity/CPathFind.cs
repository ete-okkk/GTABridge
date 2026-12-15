using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CPathFind wrapper (Vice City 1.0 EN). Global instance <c>ThePaths</c> @ 0x9B6E5C.
    /// Contains the static node array (<c>nodes[9650]</c>).
    /// Offsets and addresses verified against plugin-sdk (CPathFind.h/.cpp).
    /// </summary>
    public class CPathFind
    {
        /// <summary>Address of the global instance <c>ThePaths</c>.</summary>
        public const int ThePathsAddress = 0x9B6E5C;

        /// <summary>Number of nodes (<c>CPathNode nodes[9650]</c>).</summary>
        public const int NodeCount = 9650;

        /// <summary>Size of a node.</summary>
        public const int NodeSize = (int)CPathNode._Size;

        public int BaseAddress;

        public CPathFind(IntPtr address) => BaseAddress = address.ToInt32();
        public CPathFind(int address) => BaseAddress = address;

        /// <summary>Global instance of the pathfinding system.</summary>
        public static CPathFind ThePaths => new CPathFind(ThePathsAddress);

        /// <summary>Reads node <paramref name="index"/> from the static array.</summary>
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

        /// <summary>CPathFind::GeneratePedCreationCoors(...) — 0x437B10. (Not tested in game.)</summary>
        public bool GeneratePedCreationCoors(float a1, float a2, float a3, float a4, float a5, float a6,
            IntPtr outCoors, IntPtr outI1, IntPtr outI2, IntPtr outF, IntPtr matrix)
            => Memory.CallFunction<_GeneratePedCreationCoors>(0x437B10)((IntPtr)BaseAddress, a1, a2, a3, a4, a5, a6, outCoors, outI1, outI2, outF, matrix);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _GenerateCarCreationCoors(IntPtr _this, float a1, float a2, float a3, float a4,
            float a5, float a6, bool b, IntPtr outCoors, IntPtr outI1, IntPtr outI2, IntPtr outF, bool b2);

        /// <summary>CPathFind::GenerateCarCreationCoors(...) - 0x4382B0. (Not tested in-game.)</summary>
        public bool GenerateCarCreationCoors(float a1, float a2, float a3, float a4, float a5, float a6, bool b,
            IntPtr outCoors, IntPtr outI1, IntPtr outI2, IntPtr outF, bool b2)
            => Memory.CallFunction<_GenerateCarCreationCoors>(0x4382B0)((IntPtr)BaseAddress, a1, a2, a3, a4, a5, a6, b, outCoors, outI1, outI2, outF, b2);

        // --- Route queries (CPathFind::DoPathSearch, 0x439070) ---
        /// <summary>Path-type byte for car route searches (the type the vehicle AI passes).</summary>
        public const byte PathTypeCar = 0;
        /// <summary>Path-type byte for pedestrian route searches (CPed passes 1).</summary>
        public const byte PathTypePed = 1;
        /// <summary>Default distance limit passed by the game (0x68707c = 100000.0f).</summary>
        public const float DefaultDistanceLimit = 100000f;

        private const int DoPathSearchAddr = 0x439070;

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _DoPathSearchFn(IntPtr _this, byte type, CVector start, int startNodeId,
            CVector target, IntPtr nodes, ref short numNodes, short maxNumNodes, IntPtr vehicle,
            ref float dist, float distLimit, int forcedTargetNode);

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private static bool IsFinite(CVector value)
        {
            return IsFinite(value.X) && IsFinite(value.Y) && IsFinite(value.Z);
        }

        /// <summary>
        /// Low-level <c>CPathFind::DoPathSearch</c> (0x439070):
        /// <c>void (uchar type, CVector start, int startNodeId, CVector target, CPathNode** nodes,
        /// short* numNodes, short maxNumNodes, CVehicle* vehicle, float* dist, float distLimit,
        /// int forcedTargetNode)</c>. <paramref name="nodeArray"/> must point to at least
        /// <paramref name="maxNumNodes"/> pointers (4 bytes each); the native writes
        /// <c>CPathNode*</c> pointers into it. Returns true when at least one node was produced.
        /// </summary>
        public bool DoPathSearch(byte type, CVector start, int startNodeId, CVector target,
            IntPtr nodeArray, out short numNodes, short maxNumNodes, CVehicle vehicle,
            out float distance, float distLimit, int forcedTargetNode)
        {
            numNodes = 0;
            distance = 0f;
            if (!Memory.IsViceCityImage() || BaseAddress == 0 || !Memory.IsReadable(BaseAddress, 4))
                return false;
            if (nodeArray == IntPtr.Zero || maxNumNodes <= 0 || maxNumNodes > 1024 ||
                !IsFinite(start) || !IsFinite(target) || !IsFinite(distLimit) || distLimit <= 0f ||
                !Memory.IsReadable(nodeArray, maxNumNodes * 4))
                return false;

            short count = 0;
            float dist = 0f;
            IntPtr vehiclePointer = vehicle != null && vehicle.IsValid ? (IntPtr)vehicle.BaseAddress : IntPtr.Zero;
            Memory.CallFunction<_DoPathSearchFn>(DoPathSearchAddr)((IntPtr)BaseAddress, type,
                start, startNodeId, target, nodeArray, ref count, maxNumNodes, vehiclePointer,
                ref dist, distLimit, forcedTargetNode);
            if (count < 0)
                count = 0;
            if (count > maxNumNodes)
                count = maxNumNodes;
            numNodes = count;
            distance = dist;
            return count > 0;
        }

        /// <summary>
        /// Typed route query over <c>CPathFind::DoPathSearch</c> (0x439070). Allocates the native
        /// pointer array, copies the produced <see cref="CPathNode"/> values and returns them in
        /// order (empty on an invalid request, no game or no route). <paramref name="type"/> is
        /// <see cref="PathTypeCar"/> (0) or <see cref="PathTypePed"/> (1).
        /// </summary>
        public CPathNode[] DoPathSearch(byte type, CVector start, int startNodeId, CVector target,
            short maxNumNodes, CVehicle vehicle, out float distance,
            float distLimit = DefaultDistanceLimit, int forcedTargetNode = -1)
        {
            distance = 0f;
            if (maxNumNodes <= 0 || maxNumNodes > 64)
                return new CPathNode[0];
            IntPtr nodeArray = Memory.Allocate((uint)(maxNumNodes * 4));
            try
            {
                Memory.ZeroMemory(nodeArray, (uint)(maxNumNodes * 4));
                short count;
                if (!DoPathSearch(type, start, startNodeId, target, nodeArray, out count,
                    maxNumNodes, vehicle, out distance, distLimit, forcedTargetNode) || count == 0)
                    return new CPathNode[0];

                CPathNode[] result = new CPathNode[count];
                int written = 0;
                for (int i = 0; i < count; i++)
                {
                    int pointer = Memory.ReadInt32(nodeArray.ToInt32() + i * 4);
                    if (pointer == 0 || !Memory.IsReadable(pointer, (int)CPathNode._Size))
                        continue;
                    result[written++] = Memory.ReadStruct<CPathNode>(pointer);
                }
                if (written != result.Length)
                    Array.Resize(ref result, written);
                return result;
            }
            finally
            {
                Marshal.FreeHGlobal(nodeArray);
            }
        }

        /// <summary>Managed-friendly overload with the standard start/forced-target defaults.</summary>
        public CPathNode[] DoPathSearch(byte type, CVector start, CVector target, short maxNumNodes = 8,
            CVehicle vehicle = null, float distLimit = DefaultDistanceLimit, int forcedTargetNode = -1)
        {
            float distance;
            return DoPathSearch(type, start, -1, target, maxNumNodes, vehicle, out distance,
                distLimit, forcedTargetNode);
        }
    }
}
