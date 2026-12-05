using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CWaterLevel wrapper (Vice City 1.0 EN). Solo las consultas de nivel de agua; la
    /// malla, las olas y el render siguen en el juego.
    /// Direcciones verificadas contra plugin-sdk / gtamods (VC 1.0 EN).
    /// </summary>
    /// <remarks>
    /// La tabla interna del juego es un grid de 128×128 sectores de 32×32 unidades que cubre
    /// <c>x ∈ [-2448, 1648)</c> e <c>y ∈ [-2048, 2048)</c> (el eje X va desplazado por
    /// <see cref="WaterXOffset"/>). El binario de VC 1.0 <b>no</b> comprueba los índices: un
    /// punto fuera de ese rango lee fuera de la tabla. Esta clase valida el punto antes de
    /// llamar a la función nativa.
    /// </remarks>
    public static class CWaterLevel
    {
        #region Constantes de la tabla
        /// <summary>Tamaño de un sector de la tabla de agua.</summary>
        public const float SmallSectorSize = 32.0f;

        /// <summary>Número de sectores por eje (<c>MAX_SMALL_SECTORS</c>).</summary>
        public const int NumSmallSectors = 128;

        /// <summary>Desplazamiento del eje X de la tabla (<c>WATER_X_OFFSET</c>).</summary>
        public const float WaterXOffset = 400.0f;

        /// <summary>Altura a la que se crea una entidad flotante (<c>WATER_Z_OFFSET</c>).</summary>
        public const float WaterZOffset = 0.5f;

        /// <summary>Valor de <c>aWaterFineBlockList</c> para un sector sin agua.</summary>
        public const sbyte NoWater = -128;

        /// <summary>Primer X con sector válido (y + <see cref="WaterXOffset"/>).</summary>
        public const float QueryMinX = -2448.0f;

        /// <summary>Primer X fuera de la tabla.</summary>
        public const float QueryMaxX = 1648.0f;

        /// <summary>Primer Y con sector válido.</summary>
        public const float QueryMinY = -2048.0f;

        /// <summary>Primer Y fuera de la tabla.</summary>
        public const float QueryMaxY = 2048.0f;
        #endregion

        #region Delegados nativos
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _GetWaterLevelFn(float x, float y, float z, IntPtr outLevel, bool dontCheckZ);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _GetWaterLevelNoWavesFn(float x, float y, float z, IntPtr outLevel);
        #endregion

        /// <summary>
        /// True si <paramref name="x"/>,<paramref name="y"/> cae dentro de la tabla de agua.
        /// Fuera de este rectángulo las funciones nativas leen fuera de límites.
        /// </summary>
        public static bool IsInWaterTable(float x, float y) =>
            x >= QueryMinX && x < QueryMaxX && y >= QueryMinY && y < QueryMaxY;

        /// <summary>
        /// Nivel de agua con olas en el punto (<c>CWaterLevel::GetWaterLevel</c>, 0x5C2C80).
        /// </summary>
        /// <param name="dontCheckZ">
        /// Si es <c>false</c>, devuelve <c>false</c> cuando el agua está más de 3 m por
        /// encima de <paramref name="z"/> (el punto queda muy por debajo de la superficie).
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

        /// <summary>Nivel de agua con olas y comprobación de Z (comportamiento del opcode).</summary>
        public static bool GetWaterLevel(float x, float y, float z, out float level) =>
            GetWaterLevel(x, y, z, out level, false);

        /// <summary>
        /// Nivel de agua sin olas (<c>CWaterLevel::GetWaterLevelNoWaves</c>, 0x5C2BE0).
        /// Es el valor estable de la tabla e ignora la Z: úsalo para saber si un punto es
        /// agua y a qué altura está la superficie.
        /// </summary>
        public static bool GetWaterLevelNoWaves(float x, float y, out float level) =>
            GetWaterLevelNoWaves(x, y, 0f, out level);

        /// <summary>
        /// Nivel de agua sin olas con la firma nativa completa (incluye <paramref name="z"/>,
        /// que la función ignora).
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

        /// <summary>True si la tabla marca agua en <paramref name="x"/>,<paramref name="y"/>.</summary>
        public static bool IsWaterAt(float x, float y)
        {
            float level;
            return GetWaterLevelNoWaves(x, y, out level);
        }
    }
}
