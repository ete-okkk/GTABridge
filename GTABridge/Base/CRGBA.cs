using System.Runtime.InteropServices;

namespace GTABridge
{
    /// <summary>
    /// CRGBA (Vice City 1.0 EN). 4 bytes: <c>r @0x0</c>, <c>g @0x1</c>, <c>b @0x2</c>, <c>a @0x3</c>.
    /// Es el mismo layout que <c>RwRGBA</c> (plugin-sdk shared/game/CRGBA.h).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct CRGBA
    {
        public byte r;
        public byte g;
        public byte b;
        public byte a;

        public CRGBA(byte red, byte green, byte blue)
        {
            r = red;
            g = green;
            b = blue;
            a = 255;
        }

        public CRGBA(byte red, byte green, byte blue, byte alpha)
        {
            r = red;
            g = green;
            b = blue;
            a = alpha;
        }

        /// <summary>Desde un entero little-endian (<c>r | g&lt;&lt;8 | b&lt;&lt;16 | a&lt;&lt;24</c>).</summary>
        public CRGBA(uint intValue)
        {
            r = (byte)(intValue & 0xFF);
            g = (byte)((intValue >> 8) & 0xFF);
            b = (byte)((intValue >> 16) & 0xFF);
            a = (byte)((intValue >> 24) & 0xFF);
        }

        public void Set(byte red, byte green, byte blue)
        {
            r = red;
            g = green;
            b = blue;
            a = 255;
        }

        public void Set(byte red, byte green, byte blue, byte alpha)
        {
            r = red;
            g = green;
            b = blue;
            a = alpha;
        }

        public void Set(uint intValue)
        {
            r = (byte)(intValue & 0xFF);
            g = (byte)((intValue >> 8) & 0xFF);
            b = (byte)((intValue >> 16) & 0xFF);
            a = (byte)((intValue >> 24) & 0xFF);
        }

        public void Set(CRGBA rhs)
        {
            r = rhs.r;
            g = rhs.g;
            b = rhs.b;
            a = rhs.a;
        }

        /// <summary>ARGB de 32 bits (<c>a&lt;&lt;24 | r&lt;&lt;16 | g&lt;&lt;8 | b</c>).</summary>
        public void FromARGB(uint intValue)
        {
            a = (byte)((intValue >> 24) & 0xFF);
            r = (byte)((intValue >> 16) & 0xFF);
            g = (byte)((intValue >> 8) & 0xFF);
            b = (byte)(intValue & 0xFF);
        }

        /// <summary>Empaqueta como little-endian RGBA (r en el byte bajo).</summary>
        public uint ToInt() => (uint)(r | (g << 8) | (b << 16) | (a << 24));

        /// <summary>Empaqueta como ARGB de 32 bits (a en el byte alto).</summary>
        public uint ToIntARGB() => (uint)((a << 24) | (r << 16) | (g << 8) | b);

        public static readonly CRGBA White = new CRGBA(255, 255, 255, 255);
        public static readonly CRGBA Black = new CRGBA(0, 0, 0, 255);
        public static readonly CRGBA Red = new CRGBA(255, 0, 0, 255);
        public static readonly CRGBA Green = new CRGBA(0, 255, 0, 255);
        public static readonly CRGBA Blue = new CRGBA(0, 0, 255, 255);

        public override string ToString() => "rgba(" + r + "," + g + "," + b + "," + a + ")";
    }
}
