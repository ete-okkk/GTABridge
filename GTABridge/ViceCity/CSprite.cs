using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CSprite wrapper (Vice City 1.0 EN): stateless sprite helpers.
    /// Addresses from plugin-sdk (plugin_vc/game_vc/CSprite.cpp); both cdecl.
    /// </summary>
    public static class CSprite
    {
        private const int RenderOneXLUSpriteAddr = 0x576FE0;
        private const int CalcScreenCoorsAddr = 0x5778B0;

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _RenderOneXLUSpriteFn(float x, float y, float z, float halfWidth, float halfHeight,
            byte red, byte green, byte blue, short intensity, float rhw, byte alpha);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _CalcScreenCoorsFn(ref CVector posn, out CVector outPos, out float w, out float h, bool checkMaxVisible);

        private static _RenderOneXLUSpriteFn _RenderOneXLUSpriteStorage;
        private static _RenderOneXLUSpriteFn _RenderOneXLUSprite =>
            _RenderOneXLUSpriteStorage ?? (_RenderOneXLUSpriteStorage = Memory.CallFunction<_RenderOneXLUSpriteFn>(RenderOneXLUSpriteAddr));
        private static _CalcScreenCoorsFn _CalcScreenCoorsStorage;
        private static _CalcScreenCoorsFn _CalcScreenCoors =>
            _CalcScreenCoorsStorage ?? (_CalcScreenCoorsStorage = Memory.CallFunction<_CalcScreenCoorsFn>(CalcScreenCoorsAddr));

        /// <summary>Renders a 2D sprite at a 3D position (screen-space, set by rhw).</summary>
        public static void RenderOneXLUSprite(float x, float y, float z, float halfWidth, float halfHeight,
            byte red, byte green, byte blue, short intensity, float rhw, byte alpha)
            => _RenderOneXLUSprite(x, y, z, halfWidth, halfHeight, red, green, blue, intensity, rhw, alpha);

        /// <summary>
        /// Projects a world position to screen coords. Returns false when the point is behind
        /// the camera; <paramref name="w"/>/<paramref name="h"/> receive the screen size factors.
        /// </summary>
        public static bool CalcScreenCoors(ref CVector posn, out CVector outPos, out float w, out float h, bool checkMaxVisible)
            => _CalcScreenCoors(ref posn, out outPos, out w, out h, checkMaxVisible);
    }
}
