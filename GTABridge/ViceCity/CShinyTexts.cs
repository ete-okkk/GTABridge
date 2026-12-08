using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>RenderWare texture coordinates (RwTexCoords): 2 floats @0x0/@0x4.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct RwTexCoords
    {
        public float U;
        public float V;
    }

    /// <summary>
    /// CRegisteredShinyText wrapper (Vice City 1.0 EN). Size: <b>0x58</b>.
    /// Layout verified against plugin-sdk (CShinyTexts.h) and the binary
    /// (<c>CRegisteredShinyText::CRegisteredShinyText</c> 0x575130 is trivial: <c>mov eax,ecx; ret</c>).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct CRegisteredShinyText
    {
        public const uint _Size = 0x58;

        public CVector CornerAA;        // 0x0
        public CVector CornerAB;        // 0xC
        public CVector CornerBA;        // 0x18
        public CVector CornerBB;        // 0x24
        public RwTexCoords TexCoordsAA; // 0x30
        public RwTexCoords TexCoordsAB; // 0x38
        public RwTexCoords TexCoordsBA; // 0x40
        public RwTexCoords TexCoordsBB; // 0x48
        public float DistanceToCamera;  // 0x50
        public CRGBA Color;             // 0x54
    }

    /// <summary>
    /// CShinyTexts wrapper (Vice City 1.0 EN). Everything is static (cdecl).
    /// Global <c>aShinyTexts</c> @ <b>0x94A218</b>, <c>NumShinyTexts</c> @ <b>0x978618</b> (verified in the binary:
    /// <c>CShinyTexts::Render</c> 0x571240 compares <c>[0x978618]</c>).
    /// </summary>
    public static class CShinyTexts
    {
        public const int ShinyTextsAddress = 0x94A218;
        public const int NumShinyTextsAddress = 0x978618;
        public const int MaxShinyTexts = 32;

        public static int NumShinyTexts
        {
            get => Memory.ReadInt32(NumShinyTextsAddress);
            set => Memory.WriteInt32(NumShinyTextsAddress, value);
        }

        public static CRegisteredShinyText GetShinyText(int i)
            => Memory.ReadStruct<CRegisteredShinyText>(ShinyTextsAddress + i * (int)CRegisteredShinyText._Size);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VoidFn();

        /// <summary>CShinyTexts::Render — 0x571240.</summary>
        public static void Render() => Memory.CallFunction<_VoidFn>(0x571240)();
    }
}
