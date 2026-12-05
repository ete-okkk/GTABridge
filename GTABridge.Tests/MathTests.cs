using System;
using System.Runtime.InteropServices;
using GTABridge;
using GTABridge.ViceCity;
using Xunit;

namespace GTABridge.Tests
{
    /// <summary>
    /// The managed math types. A copy/paste bug once made every component of CVector's
    /// operators use <c>l.X</c>; these tests pin each component independently.
    /// </summary>
    public class MathTests
    {
        [Fact]
        public void VectorOperatorsWorkComponentByComponent()
        {
            var a = new CVector(1, 2, 3);
            var b = new CVector(10, 20, 30);

            CVector sum = a + b;
            Assert.Equal(11f, sum.X);
            Assert.Equal(22f, sum.Y);
            Assert.Equal(33f, sum.Z);

            CVector difference = b - a;
            Assert.Equal(9f, difference.X);
            Assert.Equal(18f, difference.Y);
            Assert.Equal(27f, difference.Z);

            CVector product = a * b;
            Assert.Equal(10f, product.X);
            Assert.Equal(40f, product.Y);
            Assert.Equal(90f, product.Z);

            CVector quotient = b / a;
            Assert.Equal(10f, quotient.X);
            Assert.Equal(10f, quotient.Y);
            Assert.Equal(10f, quotient.Z);

            CVector scaled = a * 2f;
            Assert.Equal(2f, scaled.X);
            Assert.Equal(4f, scaled.Y);
            Assert.Equal(6f, scaled.Z);

            CVector divided = b / 10f;
            Assert.Equal(1f, divided.X);
            Assert.Equal(2f, divided.Y);
            Assert.Equal(3f, divided.Z);
        }

        [Fact]
        public void VectorMagnitudesAndDotProduct()
        {
            var v = new CVector(3, 4, 0);
            Assert.Equal(5f, v.Magnitude(), 5);
            Assert.Equal(5f, v.Magnitude2D(), 5);
            Assert.Equal(25f, v.MagnitudeSqr(), 5);

            Assert.Equal(14f, CVector.Dot(new CVector(1, 2, 3), new CVector(1, 2, 3)));
            Assert.Equal(5f, CVector.DistanceBetweenPoints(new CVector(0, 0, 0), new CVector(3, 4, 0)), 5);
            Assert.Equal(25f, CVector.DistanceBetweenPointsSqr(new CVector(0, 0, 0), new CVector(3, 4, 0)), 5);

            var n = new CVector(0, 3, 0);
            n.Normalize();
            Assert.Equal(1f, n.Magnitude(), 5);
        }

        [Fact]
        public void ColourPackingMatchesRenderWare()
        {
            var c = new CRGBA(0x11, 0x22, 0x33, 0x44);

            // RwRGBA is r,g,b,a in memory; ToInt packs it little endian (0xAABBGGRR).
            Assert.Equal(0x44332211u, c.ToInt());
            Assert.Equal(0x44112233u, c.ToIntARGB());

            Assert.Equal(c, new CRGBA(0x44332211u));

            CRGBA parsed = default(CRGBA);
            parsed.FromARGB(0x11223344u);
            Assert.Equal(0x11, parsed.a);
            Assert.Equal(0x22, parsed.r);
            Assert.Equal(0x33, parsed.g);
            Assert.Equal(0x44, parsed.b);
        }

        [Fact]
        public void MatrixFieldsReadAndWriteTheirOwnVector()
        {
            IntPtr buffer = Marshal.AllocHGlobal(0x48);
            try
            {
                for (int i = 0; i < 0x48; i++)
                    Marshal.WriteByte(buffer, i, 0);

                var matrix = new CMatrix { BaseAddress = buffer.ToInt32() };

                matrix.right = new CVector(1, 0, 0);
                matrix.up = new CVector(0, 1, 0);
                matrix.at = new CVector(0, 0, 1);
                matrix.pos = new CVector(12, 34, 56);

                Assert.Equal(1f, matrix.right.X);
                Assert.Equal(1f, matrix.up.Y);
                Assert.Equal(1f, matrix.at.Z);
                Assert.Equal(12f, matrix.pos.X);
                Assert.Equal(34f, matrix.pos.Y);
                Assert.Equal(56f, matrix.pos.Z);

                // Each one lives in its own 0x10 slot (right 0x0, at 0x10, up 0x20, pos 0x30).
                Assert.Equal(12f, Memory.ReadFloat(buffer.ToInt32() + 0x30));
                Assert.Equal(1f, Memory.ReadFloat(buffer.ToInt32() + 0x10 + 0x08));
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        // NOTE: there is deliberately no CQuaternion test here. Every type whose static
        // fields bind native delegates (CQuaternion, CWheel, C2dEffect...) runs
        // Marshal.GetDelegateForFunctionPointer(0x4DFD30...) on first use, and outside
        // gta-vc.exe that address is unmapped: the call fails with 0xC0000005, a native
        // fault that try/catch cannot see. Layouts are checked through the constants
        // instead (LayoutTests), which never initialise the type.
    }
}
