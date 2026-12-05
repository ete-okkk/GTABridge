using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CRouteNode wrapper (Vice City 1.0 EN). Size: <b>0x10</b>.
    /// <para>
    /// Punto de una ruta (taxi/autobús). Array global <c>gaRoutes[200]</c> @ <b>0x708018</b>
    /// (stride 0x10). Direcciones verificadas contra plugin-sdk (CRouteNode.h/.cpp) y el binario.
    /// </para>
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct CRouteNode
    {
        public const int _Size = 0x10;

        /// <summary>Índice de la ruta a la que pertenece el punto (0x0).</summary>
        public short Route;

        // 2 bytes de relleno implícitos (alineación de CVector a 4 bytes).

        /// <summary>Posición del punto (0x4).</summary>
        public CVector Position;

        // ---- Global ----
        public const int GaRoutesAddress = 0x708018;
        public const int GaRoutesCount = 200;

        /// <summary>gaRoutes[i] @ 0x708018 + i*0x10.</summary>
        public static CRouteNode GetRouteNode(int index) => Memory.ReadStruct<CRouteNode>(GaRoutesAddress + index * _Size);
        public static void SetRouteNode(int index, CRouteNode node) => Memory.WriteStruct(GaRoutesAddress + index * _Size, node);

        // ---- Estáticos (cdecl) ----
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _ShortVecFn(short route, CVector pos);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VecOutShortFn(ref CVector ret, short point);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate short _ShortShortFn(short v);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VoidFn();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _ShortVoidFn(short v);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate IntPtr _CtorFn(IntPtr _this);

        /// <summary>CRouteNode::AddRoutePoint — 0x52FCA0 (<c>CVector</c> por valor).</summary>
        public static void AddRoutePoint(short route, CVector pos) => Memory.CallFunction<_ShortVecFn>(0x52FCA0)(route, pos);

        /// <summary>CRouteNode::GetPointPosition — 0x52FC60 (retorno oculto <c>CVector*</c>).</summary>
        public static CVector GetPointPosition(short point)
        {
            var ret = new CVector();
            Memory.CallFunction<_VecOutShortFn>(0x52FC60)(ref ret, point);
            return ret;
        }

        /// <summary>CRouteNode::GetRouteStart — 0x52FC80.</summary>
        public static short GetRouteStart(short route) => Memory.CallFunction<_ShortShortFn>(0x52FC80)(route);

        /// <summary>CRouteNode::GetRouteThisPointIsOn — 0x52FC50.</summary>
        public static short GetRouteThisPointIsOn(short point) => Memory.CallFunction<_ShortShortFn>(0x52FC50)(point);

        /// <summary>CRouteNode::Initialise — 0x52FE40.</summary>
        public static void Initialise() => Memory.CallFunction<_VoidFn>(0x52FE40)();

        /// <summary>CRouteNode::RemoveRoute — 0x52FCF0.</summary>
        public static void RemoveRoute(short route) => Memory.CallFunction<_ShortVoidFn>(0x52FCF0)(route);

        /// <summary>CRouteNode::CRouteNode — 0x52FFB0 (thiscall).</summary>
        public static void Construct(IntPtr address) => Memory.CallFunction<_CtorFn>(0x52FFB0)(address);
    }
}
