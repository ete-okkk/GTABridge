using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CWaterLevel wrapper (Vice City 1.0 EN). Water-level queries only; the
    /// mesh, the waves and the render stay in the game.
    /// Addresses verified against plugin-sdk / gtamods (VC 1.0 EN).
    /// </summary>
    /// <remarks>
    /// The game's internal table is a grid of 128×128 sectors of 32×32 units that covers
    /// <c>x ∈ [-2448, 1648)</c> and <c>y ∈ [-2048, 2048)</c> (the X axis is offset by
    /// <see cref="WaterXOffset"/>). The VC 1.0 binary <b>does not</b> check the indices: a
    /// point outside that range reads outside the table. This class validates the point before
    /// calling the native function.
    /// </remarks>
    public static class CWaterLevel
    {
        #region Table constants
        /// <summary>Size of a sector of the water table.</summary>
        public const float SmallSectorSize = 32.0f;

        /// <summary>Number of sectors per axis (<c>MAX_SMALL_SECTORS</c>).</summary>
        public const int NumSmallSectors = 128;

        /// <summary>X-axis offset of the table (<c>WATER_X_OFFSET</c>).</summary>
        public const float WaterXOffset = 400.0f;

        /// <summary>Height at which a floating entity is created (<c>WATER_Z_OFFSET</c>).</summary>
        public const float WaterZOffset = 0.5f;

        /// <summary>Value of <c>aWaterFineBlockList</c> for a sector without water.</summary>
        public const sbyte NoWater = -128;

        /// <summary>First X with a valid sector (y + <see cref="WaterXOffset"/>).</summary>
        public const float QueryMinX = -2448.0f;

        /// <summary>First X outside the table.</summary>
        public const float QueryMaxX = 1648.0f;

        /// <summary>First Y with a valid sector.</summary>
        public const float QueryMinY = -2048.0f;

        /// <summary>First Y outside the table.</summary>
        public const float QueryMaxY = 2048.0f;
        #endregion

        #region Native delegates
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _GetWaterLevelFn(float x, float y, float z, IntPtr outLevel, bool dontCheckZ);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _GetWaterLevelNoWavesFn(float x, float y, float z, IntPtr outLevel);
        #endregion

        /// <summary>
        /// True if <paramref name="x"/>,<paramref name="y"/> falls inside the water table.
        /// Outside this rectangle the native functions read out of bounds.
        /// </summary>
        public static bool IsInWaterTable(float x, float y) =>
            x >= QueryMinX && x < QueryMaxX && y >= QueryMinY && y < QueryMaxY;

        /// <summary>
        /// Water level with waves at the point (<c>CWaterLevel::GetWaterLevel</c>, 0x5C2C80).
        /// </summary>
        /// <param name="dontCheckZ">
        /// If it is <c>false</c>, returns <c>false</c> when the water is more than 3 m
        /// above <paramref name="z"/> (the point is well below the surface).
        /// </param>
        public static bool GetWaterLevel(float x, float y, float z, out float level, bool dontCheckZ)
        {
            if (!IsInWaterTable(x, y))
            {
                level = 0f;
                return false;
            }

            IntPtr buffer = Marshal.AllocHGlobal(4);
            try
            {
                Memory.WriteFloat(buffer.ToInt32(), 0f);
                bool hasWater = Memory.CallFunction<_GetWaterLevelFn>(0x5C2C80)(
                    x, y, z, buffer, dontCheckZ);
                level = Memory.ReadFloat(buffer.ToInt32());
                return hasWater;
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        /// <summary>Water level with waves and Z check (the opcode's behaviour).</summary>
        public static bool GetWaterLevel(float x, float y, float z, out float level) =>
            GetWaterLevel(x, y, z, out level, false);

        /// <summary>
        /// Water level without waves (<c>CWaterLevel::GetWaterLevelNoWaves</c>, 0x5C2BE0).
        /// It is the stable value from the table and ignores Z: use it to know whether a point is
        /// water and at what height the surface is.
        /// </summary>
        public static bool GetWaterLevelNoWaves(float x, float y, out float level) =>
            GetWaterLevelNoWaves(x, y, 0f, out level);

        /// <summary>
        /// Water level without waves with the full native signature (it includes <paramref name="z"/>,
        /// which the function ignores).
        /// </summary>
        public static bool GetWaterLevelNoWaves(float x, float y, float z, out float level)
        {
            if (!IsInWaterTable(x, y))
            {
                level = 0f;
                return false;
            }

            IntPtr buffer = Marshal.AllocHGlobal(4);
            try
            {
                Memory.WriteFloat(buffer.ToInt32(), 0f);
                bool hasWater = Memory.CallFunction<_GetWaterLevelNoWavesFn>(0x5C2BE0)(
                    x, y, z, buffer);
                level = Memory.ReadFloat(buffer.ToInt32());
                return hasWater;
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        /// <summary>True if the table marks water at <paramref name="x"/>,<paramref name="y"/>.</summary>
        public static bool IsWaterAt(float x, float y)
        {
            float level;
            return GetWaterLevelNoWaves(x, y, out level);
        }
    }
}
