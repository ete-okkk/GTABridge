using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CGeneral wrapper (Vice City 1.0 EN): stateless math helpers.
    /// Addresses from plugin-sdk (plugin_vc/game_vc/CGeneral.cpp); all cdecl.
    /// </summary>
    public static class CGeneral
    {
        private const int GetATanOfXYAddr = 0x4A55E0;
        private const int GetAngleBetweenPointsAddr = 0x4A59D0;
        private const int GetNodeHeadingFromVectorAddr = 0x4A5450;
        private const int GetRadianAngleBetweenPointsAddr = 0x4A58E0;
        private const int LimitAngleAddr = 0x4A5890;
        private const int LimitRadianAngleAddr = 0x4A57F0;
        private const int SolveQuadraticAddr = 0x4A53D0;

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate float _FFn(float x, float y);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate float _FFFFFn(float x1, float y1, float x2, float y2);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int _IntFFFn(float x, float y);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate float _FFn2(float angle);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate byte _SolveQuadraticFn(float a, float b, float c, ref float x1, ref float x2);

        private static _FFn _GetATanOfXYStorage;
        private static _FFn _GetATanOfXY =>
            _GetATanOfXYStorage ?? (_GetATanOfXYStorage = Memory.CallFunction<_FFn>(GetATanOfXYAddr));
        private static _FFFFFn _GetAngleBetweenPointsStorage;
        private static _FFFFFn _GetAngleBetweenPoints =>
            _GetAngleBetweenPointsStorage ?? (_GetAngleBetweenPointsStorage = Memory.CallFunction<_FFFFFn>(GetAngleBetweenPointsAddr));
        private static _IntFFFn _GetNodeHeadingFromVectorStorage;
        private static _IntFFFn _GetNodeHeadingFromVector =>
            _GetNodeHeadingFromVectorStorage ?? (_GetNodeHeadingFromVectorStorage = Memory.CallFunction<_IntFFFn>(GetNodeHeadingFromVectorAddr));
        private static _FFFFFn _GetRadianAngleBetweenPointsStorage;
        private static _FFFFFn _GetRadianAngleBetweenPoints =>
            _GetRadianAngleBetweenPointsStorage ?? (_GetRadianAngleBetweenPointsStorage = Memory.CallFunction<_FFFFFn>(GetRadianAngleBetweenPointsAddr));
        private static _FFn2 _LimitAngleStorage;
        private static _FFn2 _LimitAngle =>
            _LimitAngleStorage ?? (_LimitAngleStorage = Memory.CallFunction<_FFn2>(LimitAngleAddr));
        private static _FFn2 _LimitRadianAngleStorage;
        private static _FFn2 _LimitRadianAngle =>
            _LimitRadianAngleStorage ?? (_LimitRadianAngleStorage = Memory.CallFunction<_FFn2>(LimitRadianAngleAddr));
        private static _SolveQuadraticFn _SolveQuadraticStorage;
        private static _SolveQuadraticFn _SolveQuadratic =>
            _SolveQuadraticStorage ?? (_SolveQuadraticStorage = Memory.CallFunction<_SolveQuadraticFn>(SolveQuadraticAddr));

        /// <summary>Arctangent for the specified X/Y coords.</summary>
        public static float GetATanOfXY(float x, float y) => _GetATanOfXY(x, y);

        /// <summary>Angle between two points, in degrees.</summary>
        public static float GetAngleBetweenPoints(float x1, float y1, float x2, float y2)
            => _GetAngleBetweenPoints(x1, y1, x2, y2);

        /// <summary>Angle between two points, in radians.</summary>
        public static float GetRadianAngleBetweenPoints(float x1, float y1, float x2, float y2)
            => _GetRadianAngleBetweenPoints(x1, y1, x2, y2);

        /// <summary>Integer direction (1..9) of a 2D vector.</summary>
        public static int GetNodeHeadingFromVector(float x, float y) => _GetNodeHeadingFromVector(x, y);

        /// <summary>Normalises an angle in degrees.</summary>
        public static float LimitAngle(float angle) => _LimitAngle(angle);

        /// <summary>Normalises an angle in radians.</summary>
        public static float LimitRadianAngle(float angle) => _LimitRadianAngle(angle);

        /// <summary>
        /// Solves <c>a*x^2 + b*x + c = 0</c>. Returns the number of solutions (0, 1 or 2)
        /// and writes the roots into <paramref name="x1"/>/<paramref name="x2"/>.
        /// </summary>
        public static byte SolveQuadratic(float a, float b, float c, ref float x1, ref float x2)
            => _SolveQuadratic(a, b, c, ref x1, ref x2);
    }
}
