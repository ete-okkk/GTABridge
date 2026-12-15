using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CSprite2d wrapper (Vice City 1.0 EN). Size: <b>0x4</b> (<c>m_pTexture @0x0</c>).
    /// Addresses verified against plugin-sdk (CSprite2d.cpp).
    /// The <c>CRGBA const&amp;</c> are pointers → <c>ref CRGBA</c> (same as in CFont).
    /// </summary>
    public class CSprite2d
    {
        public const uint _Size = 0x4;

        public int BaseAddress;

        public CSprite2d(IntPtr address) => BaseAddress = address.ToInt32();
        public CSprite2d(int address) => BaseAddress = address;

        // --- Static globals ---
        /// <summary>RwIm2DVertex* maVertices @ 0x7D4040.</summary>
        public const int VerticesAddress = 0x7D4040;
        /// <summary>float RecipNearClip @ 0x94DB54.</summary>
        public const int RecipNearClipAddress = 0x94DB54;
        /// <summary>float NearScreenZ @ 0x97F05C.</summary>
        public const int NearScreenZAddress = 0x97F05C;
        /// <summary>uint nextBufferIndex @ 0x97F214.</summary>
        public const int NextBufferIndexAddress = 0x97F214;
        /// <summary>uint nextBufferVertex @ 0xA0CFF0.</summary>
        public const int NextBufferVertexAddress = 0xA0CFF0;

        public static IntPtr Vertices => (IntPtr)Memory.ReadInt32(VerticesAddress);

        public static float RecipNearClip
        {
            get => Memory.ReadFloat(RecipNearClipAddress);
            set => Memory.WriteFloat(RecipNearClipAddress, value);
        }

        public static float NearScreenZ
        {
            get => Memory.ReadFloat(NearScreenZAddress);
            set => Memory.WriteFloat(NearScreenZAddress, value);
        }

        public static uint NextBufferIndex
        {
            get => Memory.ReadUInt32(NextBufferIndexAddress);
            set => Memory.WriteUInt32(NextBufferIndexAddress, value);
        }

        public static uint NextBufferVertex
        {
            get => Memory.ReadUInt32(NextBufferVertexAddress);
            set => Memory.WriteUInt32(NextBufferVertexAddress, value);
        }

        /// <summary>RwTexture* @ 0x0.</summary>
        public IntPtr Texture
        {
            get => (IntPtr)Memory.ReadInt32(BaseAddress + 0x0);
            set => Memory.WriteInt32(BaseAddress + 0x0, value.ToInt32());
        }

        #region cdecl (static)
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _DrawAnyRectFn(float x1, float y1, float x2, float y2, float x3, float y3, float x4, float y4,
            ref CRGBA c1, ref CRGBA c2, ref CRGBA c3, ref CRGBA c4);
        /// <summary>
        /// Draws a quad of 4 arbitrary points. <b>WARNING:</b> internally it is a <b>triangle
        /// strip</b> of 4 vertices and its 2nd triangle is formed as <c>(v2,v1,v3)</c>, so passing
        /// the points in <b>perimeter order</b> (e.g. SW→SE→NE→NW) produces a <b>"bowtie"</b>: one
        /// triangle comes out inverted → one zone becomes transparent and the opposite one gets double alpha.
        /// For single quads/triangles use <see cref="DrawQuad"/>/<see cref="DrawTriangle"/>, which
        /// avoid the problem.
        /// </summary>
        public static void DrawAnyRect(float x1, float y1, float x2, float y2, float x3, float y3, float x4, float y4,
            ref CRGBA c1, ref CRGBA c2, ref CRGBA c3, ref CRGBA c4)
            => Memory.CallFunction<_DrawAnyRectFn>(0x5779B0)(x1, y1, x2, y2, x3, y3, x4, y4, ref c1, ref c2, ref c3, ref c4);

        /// <summary>
        /// Draws a solid <b>triangle</b> of colour <paramref name="color"/>. It avoids the "bowtie"
        /// of <see cref="DrawAnyRect"/> by passing the 4th vertex repeated (the strip paints exactly
        /// one triangle).
        /// </summary>
        public static void DrawTriangle(float x1, float y1, float x2, float y2, float x3, float y3, ref CRGBA color)
            => DrawAnyRect(x1, y1, x2, y2, x3, y3, x3, y3, ref color, ref color, ref color, ref color);

        /// <summary>
        /// Draws a <b>convex quad</b> with perimeter <c>p1→p2→p3→p4</c> as 2 exact triangles
        /// (it avoids the "bowtie" of <see cref="DrawAnyRect"/>). See <see cref="DrawTriangle"/>.
        /// </summary>
        public static void DrawQuad(float x1, float y1, float x2, float y2, float x3, float y3, float x4, float y4, ref CRGBA color)
        {
            DrawTriangle(x1, y1, x2, y2, x3, y3, ref color);
            DrawTriangle(x1, y1, x3, y3, x4, y4, ref color);
        }

        /// <summary>Fills a convex polygon (points in any order) as a triangle fan from its centroid. The vertices are reordered by angle around the centroid before triangulating, so it is robust and never produces a "bowtie".</summary>
        public static void DrawConvexPolygon(CVector2D[] points, ref CRGBA color)
        {
            if (points == null || points.Length < 3)
                return;

            int n = points.Length;
            float cx = 0f, cy = 0f;
            for (int i = 0; i < n; i++) { cx += points[i].X; cy += points[i].Y; }
            cx /= n; cy /= n;

            var pts = new CVector2D[n];
            Array.Copy(points, pts, n);
            Array.Sort(pts, delegate (CVector2D a, CVector2D b)
            {
                return Math.Atan2(a.Y - cy, a.X - cx).CompareTo(Math.Atan2(b.Y - cy, b.X - cx));
            });

            for (int i = 0; i < n; i++)
            {
                CVector2D a = pts[i];
                CVector2D b = pts[(i + 1) % n];
                DrawTriangle(cx, cy, a.X, a.Y, b.X, b.Y, ref color);
            }
        }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _DrawRect4Fn(ref CRect rect, ref CRGBA c1, ref CRGBA c2, ref CRGBA c3, ref CRGBA c4);
        public static void DrawRect(ref CRect rect, ref CRGBA c1, ref CRGBA c2, ref CRGBA c3, ref CRGBA c4)
            => Memory.CallFunction<_DrawRect4Fn>(0x577A80)(ref rect, ref c1, ref c2, ref c3, ref c4);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _DrawRect1Fn(ref CRect rect, ref CRGBA color);
        public static void DrawRect(ref CRect rect, ref CRGBA color)
            => Memory.CallFunction<_DrawRect1Fn>(0x577B00)(ref rect, ref color);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _Draw2DPolygonFn(float x1, float y1, float x2, float y2, float x3, float y3, float x4, float y4, ref CRGBA color);
        public static void Draw2DPolygon(float x1, float y1, float x2, float y2, float x3, float y3, float x4, float y4, ref CRGBA color)
            => Memory.CallFunction<_Draw2DPolygonFn>(0x578520)(x1, y1, x2, y2, x3, y3, x4, y4, ref color);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VoidFn();
        public static void RenderVertexBuffer() => Memory.CallFunction<_VoidFn>(0x5787E0)();
        public static void InitPerFrame() => Memory.CallFunction<_VoidFn>(0x578930)();
        public static void SetRecipNearClip() => Memory.CallFunction<_VoidFn>(0x578A10)();
        #endregion

        #region thiscall (instance)
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisVoidFn(IntPtr _this);
        public void SetRenderState() => Memory.CallFunction<_ThisVoidFn>(0x577B90)((IntPtr)BaseAddress);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _Draw4PtsFn(IntPtr _this, float x1, float y1, float x2, float y2, float x3, float y3, float x4, float y4, ref CRGBA color);
        public void Draw(float x1, float y1, float x2, float y2, float x3, float y3, float x4, float y4, ref CRGBA color)
            => Memory.CallFunction<_Draw4PtsFn>(0x5785D0)((IntPtr)BaseAddress, x1, y1, x2, y2, x3, y3, x4, y4, ref color);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _DrawWHFn(IntPtr _this, float x, float y, float w, float h, ref CRGBA color);
        public void Draw(float x, float y, float w, float h, ref CRGBA color)
            => Memory.CallFunction<_DrawWHFn>(0x578760)((IntPtr)BaseAddress, x, y, w, h, ref color);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _DrawRectInstFn(IntPtr _this, ref CRect rect, ref CRGBA color);
        public void Draw(ref CRect rect, ref CRGBA color)
            => Memory.CallFunction<_DrawRectInstFn>(0x578710)((IntPtr)BaseAddress, ref rect, ref color);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _DrawRectUvFn(IntPtr _this, ref CRect rect, ref CRGBA color,
            float u1, float v1, float u2, float v2, float u3, float v3, float u4, float v4);
        /// <summary>
        /// Draws the sprite over <paramref name="rect"/> with explicit texture coordinates
        /// (0x5786A0, <c>CSprite2d::Draw(CRect const&amp;, CRGBA const&amp;, float, float, ...)</c>).
        /// The HUD crosshair routine uses this overload.
        /// </summary>
        public void Draw(ref CRect rect, ref CRGBA color,
            float u1, float v1, float u2, float v2, float u3, float v3, float u4, float v4)
            => Memory.CallFunction<_DrawRectUvFn>(0x5786A0)((IntPtr)BaseAddress, ref rect, ref color,
                u1, v1, u2, v2, u3, v3, u4, v4);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _SetTextureFn(IntPtr _this, [MarshalAs(UnmanagedType.LPStr)] string name);
        public void SetTexture(string name) => Memory.CallFunction<_SetTextureFn>(0x5789E0)((IntPtr)BaseAddress, name);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _SetTextureMaskFn(IntPtr _this, [MarshalAs(UnmanagedType.LPStr)] string name, [MarshalAs(UnmanagedType.LPStr)] string maskName);
        public void SetTexture(string name, string maskName) => Memory.CallFunction<_SetTextureMaskFn>(0x5789B0)((IntPtr)BaseAddress, name, maskName);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _SetAddressingFn(IntPtr _this, int mode);
        public void SetAddressing(int mode) => Memory.CallFunction<_SetAddressingFn>(0x578970)((IntPtr)BaseAddress, mode);

        public void Delete() => Memory.CallFunction<_ThisVoidFn>(0x578A20)((IntPtr)BaseAddress);
        #endregion
    }
}
