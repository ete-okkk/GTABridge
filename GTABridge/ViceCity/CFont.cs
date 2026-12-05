using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>Alineación de texto (plugin-sdk CFont.h).</summary>
    public enum eFontAlignment : byte
    {
        ALIGN_CENTER = 0,
        ALIGN_LEFT = 1,
        ALIGN_RIGHT = 2
    }

    /// <summary>Estilo de fuente (plugin-sdk CFont.h).</summary>
    public enum eFontStyle : byte
    {
        FONT_BANK = 0,
        FONT_STANDARD = 1,
        FONT_HEADING = 2
    }

    /// <summary>
    /// CFontDetails (Vice City 1.0 EN). Size: <b>0x54</b>. Instancia global
    /// <c>CFont::Details</c> @ <b>0x97F820</b> (confirmado: <c>CFont::SetColor</c> 0x550170
    /// escribe r/g/b/a en 0x97F820..0x97F823).
    /// </summary>
    public class CFontDetails
    {
        public const uint _Size = 0x54;
        public const int DefaultAddress = 0x97F820;

        public int BaseAddress;

        public CFontDetails(IntPtr address) => BaseAddress = address.ToInt32();
        public CFontDetails(int address) => BaseAddress = address;

        public CRGBA Color
        {
            get => Memory.ReadStruct<CRGBA>(BaseAddress + 0x0);
            set => Memory.WriteStruct<CRGBA>(BaseAddress + 0x0, value);
        }

        public CVector2D Scale
        {
            get => Memory.ReadVector2D(BaseAddress + 0x4);
            set => Memory.WriteVector2D(BaseAddress + 0x4, value);
        }

        public float Slant
        {
            get => Memory.ReadFloat(BaseAddress + 0xC);
            set => Memory.WriteFloat(BaseAddress + 0xC, value);
        }

        public CVector2D SlantRefPoint
        {
            get => Memory.ReadVector2D(BaseAddress + 0x10);
            set => Memory.WriteVector2D(BaseAddress + 0x10, value);
        }

        public bool Justify
        {
            get => Memory.Read1bBool(BaseAddress + 0x18);
            set => Memory.Write1bBool(BaseAddress + 0x18, value);
        }

        public bool Centre
        {
            get => Memory.Read1bBool(BaseAddress + 0x19);
            set => Memory.Write1bBool(BaseAddress + 0x19, value);
        }

        public bool RightJustify
        {
            get => Memory.Read1bBool(BaseAddress + 0x1A);
            set => Memory.Write1bBool(BaseAddress + 0x1A, value);
        }

        public bool Background
        {
            get => Memory.Read1bBool(BaseAddress + 0x1B);
            set => Memory.Write1bBool(BaseAddress + 0x1B, value);
        }

        public bool BackGroundOnlyText
        {
            get => Memory.Read1bBool(BaseAddress + 0x1C);
            set => Memory.Write1bBool(BaseAddress + 0x1C, value);
        }

        public bool PropOn
        {
            get => Memory.Read1bBool(BaseAddress + 0x1D);
            set => Memory.Write1bBool(BaseAddress + 0x1D, value);
        }

        public bool ForcedColor
        {
            get => Memory.Read1bBool(BaseAddress + 0x1E);
            set => Memory.Write1bBool(BaseAddress + 0x1E, value);
        }

        public float Alpha
        {
            get => Memory.ReadFloat(BaseAddress + 0x24);
            set => Memory.WriteFloat(BaseAddress + 0x24, value);
        }

        public CRGBA BackgroundColor
        {
            get => Memory.ReadStruct<CRGBA>(BaseAddress + 0x28);
            set => Memory.WriteStruct<CRGBA>(BaseAddress + 0x28, value);
        }

        public float WrapX
        {
            get => Memory.ReadFloat(BaseAddress + 0x2C);
            set => Memory.WriteFloat(BaseAddress + 0x2C, value);
        }

        public float CentreSize
        {
            get => Memory.ReadFloat(BaseAddress + 0x30);
            set => Memory.WriteFloat(BaseAddress + 0x30, value);
        }

        public float RightJustifyWrap
        {
            get => Memory.ReadFloat(BaseAddress + 0x34);
            set => Memory.WriteFloat(BaseAddress + 0x34, value);
        }

        public short FontStyle
        {
            get => Memory.ReadInt16(BaseAddress + 0x38);
            set => Memory.WriteInt16(BaseAddress + 0x38, value);
        }

        public bool FontHalfTexture
        {
            get => Memory.Read1bBool(BaseAddress + 0x3A);
            set => Memory.Write1bBool(BaseAddress + 0x3A, value);
        }

        public short ShadowPos
        {
            get => Memory.ReadInt16(BaseAddress + 0x40);
            set => Memory.WriteInt16(BaseAddress + 0x40, value);
        }

        public CRGBA DropColor
        {
            get => Memory.ReadStruct<CRGBA>(BaseAddress + 0x42);
            set => Memory.WriteStruct<CRGBA>(BaseAddress + 0x42, value);
        }
    }

    /// <summary>
    /// CFontRenderState (Vice City 1.0 EN). Size: <b>0x30</b>. Instancia global
    /// <c>CFont::RenderState</c> @ <b>0x94B8F8</b>.
    /// </summary>
    public class CFontRenderState
    {
        public const uint _Size = 0x30;
        public const int DefaultAddress = 0x94B8F8;

        public int BaseAddress;

        public CFontRenderState(IntPtr address) => BaseAddress = address.ToInt32();
        public CFontRenderState(int address) => BaseAddress = address;

        public uint Anonymous0 => Memory.ReadUInt32(BaseAddress + 0x0);

        public float TextPosX
        {
            get => Memory.ReadFloat(BaseAddress + 0x4);
            set => Memory.WriteFloat(BaseAddress + 0x4, value);
        }

        public float TextPosY
        {
            get => Memory.ReadFloat(BaseAddress + 0x8);
            set => Memory.WriteFloat(BaseAddress + 0x8, value);
        }

        public float TextSizeX
        {
            get => Memory.ReadFloat(BaseAddress + 0xC);
            set => Memory.WriteFloat(BaseAddress + 0xC, value);
        }

        public float TextSizeY
        {
            get => Memory.ReadFloat(BaseAddress + 0x10);
            set => Memory.WriteFloat(BaseAddress + 0x10, value);
        }

        public CRGBA Color
        {
            get => Memory.ReadStruct<CRGBA>(BaseAddress + 0x14);
            set => Memory.WriteStruct<CRGBA>(BaseAddress + 0x14, value);
        }

        public float ExtraSpace
        {
            get => Memory.ReadFloat(BaseAddress + 0x18);
            set => Memory.WriteFloat(BaseAddress + 0x18, value);
        }

        public float Slant
        {
            get => Memory.ReadFloat(BaseAddress + 0x1C);
            set => Memory.WriteFloat(BaseAddress + 0x1C, value);
        }

        public float SlantRefPointX
        {
            get => Memory.ReadFloat(BaseAddress + 0x20);
            set => Memory.WriteFloat(BaseAddress + 0x20, value);
        }

        public float SlantRefPointY
        {
            get => Memory.ReadFloat(BaseAddress + 0x24);
            set => Memory.WriteFloat(BaseAddress + 0x24, value);
        }

        public bool IsShadow
        {
            get => Memory.Read1bBool(BaseAddress + 0x28);
            set => Memory.Write1bBool(BaseAddress + 0x28, value);
        }

        public bool FontHalfTexture
        {
            get => Memory.Read1bBool(BaseAddress + 0x29);
            set => Memory.Write1bBool(BaseAddress + 0x29, value);
        }

        public bool Prop
        {
            get => Memory.Read1bBool(BaseAddress + 0x2A);
            set => Memory.Write1bBool(BaseAddress + 0x2A, value);
        }

        public short FontStyle
        {
            get => Memory.ReadInt16(BaseAddress + 0x2C);
            set => Memory.WriteInt16(BaseAddress + 0x2C, value);
        }
    }

    /// <summary>
    /// CFont wrapper (Vice City 1.0 EN). Todo estático (cdecl salvo los constructores).
    /// Direcciones verificadas contra plugin-sdk (CFont.cpp) y contra el desensamblado:
    /// 0x550230 SetScale, 0x550170 SetColor, 0x551040 PrintString, 0x550650 GetStringWidth.
    /// Los setters de color reciben un <b>puntero a CRGBA</b> (el binario hace
    /// <c>mov ebx,[esp+18h]; mov dl,[ebx]</c>) → de ahí <c>ref CRGBA</c>.
    /// </summary>
    public static class CFont
    {
        public const int DetailsAddress = 0x97F820;
        public const int RenderStateAddress = 0x94B8F8;
        /// <summary>CFont::Sprite @ 0xA108B4 (CSprite2d[3], 4 bytes cada uno).</summary>
        public const int SpriteAddress = 0xA108B4;

        private static readonly CFontDetails _details = new CFontDetails(DetailsAddress);
        private static readonly CFontRenderState _renderState = new CFontRenderState(RenderStateAddress);

        public static CFontDetails Details => _details;
        public static CFontRenderState RenderState => _renderState;
        public static CSprite2d GetSprite(int index) => new CSprite2d(SpriteAddress + index * (int)CSprite2d._Size);

        #region character_code / FindNewCharacter
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate short _CharacterCodeFn(byte character);
        public static short CharacterCode(byte character) => Memory.CallFunction<_CharacterCodeFn>(0x54FE50)(character);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int _FindNewCharacterFn(short character);
        public static int FindNewCharacter(short character) => Memory.CallFunction<_FindNewCharacterFn>(0x54FE70)(character);
        #endregion

        #region Setters simples
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _ShortVoidFn(short a);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _FloatVoidFn(float a);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _FFVoidFn(float a, float b);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VoidFn();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _ColorVoidFn(ref CRGBA color);

        public static void SetDropShadowPosition(short position) => Memory.CallFunction<_ShortVoidFn>(0x54FF20)(position);
        public static void SetAlphaFade(float fade) => Memory.CallFunction<_FloatVoidFn>(0x54FFC0)(fade);
        public static void SetRightJustifyWrap(float wrap) => Memory.CallFunction<_FloatVoidFn>(0x54FFD0)(wrap);
        public static void SetFontStyle(short style) => Memory.CallFunction<_ShortVoidFn>(0x54FFE0)(style);
        public static void SetPropOn() => Memory.CallFunction<_VoidFn>(0x550020)();
        public static void SetPropOff() => Memory.CallFunction<_VoidFn>(0x550030)();
        public static void SetRightJustifyOff() => Memory.CallFunction<_VoidFn>(0x550040)();
        public static void SetRightJustifyOn() => Memory.CallFunction<_VoidFn>(0x550060)();
        public static void SetBackGroundOnlyTextOff() => Memory.CallFunction<_VoidFn>(0x550080)();
        public static void SetBackGroundOnlyTextOn() => Memory.CallFunction<_VoidFn>(0x550090)();
        public static void SetBackgroundOff() => Memory.CallFunction<_VoidFn>(0x5500D0)();
        public static void SetBackgroundOn() => Memory.CallFunction<_VoidFn>(0x5500E0)();
        public static void SetCentreSize(float size) => Memory.CallFunction<_FloatVoidFn>(0x5500F0)(size);
        public static void SetWrapx(float wrap) => Memory.CallFunction<_FloatVoidFn>(0x550100)(wrap);
        public static void SetCentreOff() => Memory.CallFunction<_VoidFn>(0x550110)();
        public static void SetCentreOn() => Memory.CallFunction<_VoidFn>(0x550120)();
        public static void SetJustifyOff() => Memory.CallFunction<_VoidFn>(0x550140)();
        public static void SetJustifyOn() => Memory.CallFunction<_VoidFn>(0x550150)();
        public static void SetSlant(float slant) => Memory.CallFunction<_FloatVoidFn>(0x550200)(slant);
        public static void SetSlantRefPoint(float x, float y) => Memory.CallFunction<_FFVoidFn>(0x550210)(x, y);
        public static void SetScale(float width, float height) => Memory.CallFunction<_FFVoidFn>(0x550230)(width, height);
        public static void SetDropColor(ref CRGBA color) => Memory.CallFunction<_ColorVoidFn>(0x54FF30)(ref color);
        public static void SetBackgroundColor(ref CRGBA color) => Memory.CallFunction<_ColorVoidFn>(0x5500A0)(ref color);
        public static void SetColor(ref CRGBA color) => Memory.CallFunction<_ColorVoidFn>(0x550170)(ref color);
        #endregion

        #region Render / input de texto
        public static void DrawFonts() => Memory.CallFunction<_VoidFn>(0x550250)();
        public static void RenderFontBuffer() => Memory.CallFunction<_VoidFn>(0x551A30)();
        public static void InitPerFrame() => Memory.CallFunction<_VoidFn>(0x5522B0)();
        public static void Shutdown() => Memory.CallFunction<_VoidFn>(0x5522E0)();
        public static void Initialise() => Memory.CallFunction<_VoidFn>(0x552310)();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _PrintStringFn(float x, float y, [MarshalAs(UnmanagedType.LPWStr)] string text);
        public static void PrintString(float x, float y, string text) => Memory.CallFunction<_PrintStringFn>(0x551040)(x, y, text);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _PrintStringFromBottomFn(float x, float y, [MarshalAs(UnmanagedType.LPWStr)] string text);
        public static void PrintStringFromBottom(float x, float y, string text) => Memory.CallFunction<_PrintStringFromBottomFn>(0x551620)(x, y, text);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _PrintStringArgsFn(float x, float y, uint arg2, IntPtr arg3, IntPtr arg4, float arg5);
        /// <summary>Variante con argumentos (0x5516C0): dos punteros a texto UTF-16.</summary>
        public static void PrintString(float x, float y, uint arg2, IntPtr arg3, IntPtr arg4, float arg5)
            => Memory.CallFunction<_PrintStringArgsFn>(0x5516C0)(x, y, arg2, arg3, arg4, arg5);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _PrintCharFn(float x, float y, short character);
        public static void PrintChar(float x, float y, short character) => Memory.CallFunction<_PrintCharFn>(0x551E70)(x, y, character);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate float _GetStringWidthFn(IntPtr text, bool sentence);
        public static float GetStringWidth(IntPtr text, bool sentence) => Memory.CallFunction<_GetStringWidthFn>(0x550650)(text, sentence);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate float _GetStringWidthStrFn([MarshalAs(UnmanagedType.LPWStr)] string text, bool sentence);
        public static float GetStringWidth(string text, bool sentence) => Memory.CallFunction<_GetStringWidthStrFn>(0x550650)(text, sentence);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _GetTextRectFn(IntPtr rectOut, float x, float y, IntPtr text);
        public static void GetTextRect(IntPtr rectOut, float x, float y, IntPtr text) => Memory.CallFunction<_GetTextRectFn>(0x550720)(rectOut, x, y, text);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int _GetNumberLinesFn(float x, float y, IntPtr text);
        public static int GetNumberLines(float x, float y, IntPtr text) => Memory.CallFunction<_GetNumberLinesFn>(0x550C70)(x, y, text);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _FilterTokensFn(IntPtr str);
        public static void FilterOutTokensFromString(IntPtr str) => Memory.CallFunction<_FilterTokensFn>(0x550260)(str);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _ParseTokenFn(IntPtr str);
        public static IntPtr ParseToken(IntPtr str) => Memory.CallFunction<_ParseTokenFn>(0x5502D0)(str);

        // OJO: los bool& nativos son de 1 byte -> ref byte, no ref bool (regla dura 14).
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _ParseTokenFullFn(IntPtr str, ref CRGBA color, ref byte flashing, ref byte bold);
        public static IntPtr ParseToken(IntPtr str, ref CRGBA color, ref byte flashing, ref byte bold)
            => Memory.CallFunction<_ParseTokenFullFn>(0x550510)(str, ref color, ref flashing, ref bold);
        #endregion

        #region Utilidades Unicode libres
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _UnicodeMakeUpperCaseFn(IntPtr strOut, IntPtr strIn);
        public static void UnicodeMakeUpperCase(IntPtr strOut, IntPtr strIn) => Memory.CallFunction<_UnicodeMakeUpperCaseFn>(0x552470)(strOut, strIn);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int _UnicodeStrlenFn(IntPtr str);
        public static int UnicodeStrlen(IntPtr str) => Memory.CallFunction<_UnicodeStrlenFn>(0x5524B0)(str);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _AsciiToUnicodeFn([MarshalAs(UnmanagedType.LPStr)] string ascii, IntPtr unicode);
        public static void AsciiToUnicode(string ascii, IntPtr unicode) => Memory.CallFunction<_AsciiToUnicodeFn>(0x552500)(ascii, unicode);
        #endregion

        /// <summary>Atajo: fija la orientación (SetCentreOn/SetJustifyOn/SetRightJustifyOn).</summary>
        public static void SetOrientation(eFontAlignment alignment)
        {
            if (alignment == eFontAlignment.ALIGN_CENTER) SetCentreOn();
            else if (alignment == eFontAlignment.ALIGN_LEFT) SetJustifyOn();
            else if (alignment == eFontAlignment.ALIGN_RIGHT) SetRightJustifyOn();
        }

        public static void SetProportional(bool on)
        {
            if (on) SetPropOn();
            else SetPropOff();
        }

        public static void SetBackground(bool on)
        {
            if (on) SetBackgroundOn();
            else SetBackgroundOff();
        }
    }
}
