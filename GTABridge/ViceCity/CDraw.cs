using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CDraw wrapper (Vice City 1.0 EN). Everything is static (cdecl).
    /// Projection/fade parameters. Addresses verified against plugin-sdk (CDraw.h/.cpp)
    /// and the binary (<c>SetFOV</c> 0x54A2E0 writes <c>ms_fFOV</c>@0x696658).
    /// </summary>
    public static class CDraw
    {
        public const int FOVAddress = 0x696658;
        public const int AspectRatioAddress = 0x94DD38;
        public const int FarClipZAddress = 0xA10678;
        public const int NearClipZAddress = 0x978534;
        public const int LODDistanceAddress = 0x97F274;
        public const int FadeRedAddress = 0xA10B4B;
        public const int FadeGreenAddress = 0xA10B21;
        public const int FadeBlueAddress = 0xA10AED;
        public const int FadeValueAddress = 0xA10B16;

        public static float FOV { get => Memory.ReadFloat(FOVAddress); set => Memory.WriteFloat(FOVAddress, value); }
        public static float AspectRatio { get => Memory.ReadFloat(AspectRatioAddress); set => Memory.WriteFloat(AspectRatioAddress, value); }
        public static float FarClipZ { get => Memory.ReadFloat(FarClipZAddress); set => Memory.WriteFloat(FarClipZAddress, value); }
        public static float NearClipZ { get => Memory.ReadFloat(NearClipZAddress); set => Memory.WriteFloat(NearClipZAddress, value); }
        public static float LODDistance { get => Memory.ReadFloat(LODDistanceAddress); set => Memory.WriteFloat(LODDistanceAddress, value); }
        public static byte FadeRed { get => Memory.ReadByte(FadeRedAddress); set => Memory.WriteByte(FadeRedAddress, value); }
        public static byte FadeGreen { get => Memory.ReadByte(FadeGreenAddress); set => Memory.WriteByte(FadeGreenAddress, value); }
        public static byte FadeBlue { get => Memory.ReadByte(FadeBlueAddress); set => Memory.WriteByte(FadeBlueAddress, value); }
        public static byte FadeValue { get => Memory.ReadByte(FadeValueAddress); set => Memory.WriteByte(FadeValueAddress, value); }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VoidFn();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _FloatFn(float fov);

        /// <summary>CDraw::CalculateAspectRatio — 0x54A270.</summary>
        public static void CalculateAspectRatio() => Memory.CallFunction<_VoidFn>(0x54A270)();
        /// <summary>CDraw::SetFOV — 0x54A2E0.</summary>
        public static void SetFOV(float fov) => Memory.CallFunction<_FloatFn>(0x54A2E0)(fov);
    }
}
