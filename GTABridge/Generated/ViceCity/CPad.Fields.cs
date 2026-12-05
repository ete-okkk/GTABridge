using System;
using System.Runtime.CompilerServices;

namespace GTABridge.ViceCity
{
    public partial class CPad
    {
        /// <summary>Size of this type in native code, in bytes.</summary>
        public const uint _Size = 0x114U;

        // CControllerState at offset 0x0
        public CControllerState NewState
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)] get => Memory.ReadStruct<CControllerState>(BaseAddress + 0x0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] set => Memory.WriteStruct<CControllerState>(BaseAddress + 0x0, value);
        }

        // CControllerState at offset 0x2A
        public CControllerState OldState
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)] get => Memory.ReadStruct<CControllerState>(BaseAddress + 0x2A);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] set => Memory.WriteStruct<CControllerState>(BaseAddress + 0x2A, value);
        }

        // short[10] at offset 0x54
        /// <summary>One slot of the steering buffer the game averages over frames.</summary>
        public short GetSteeringLeftRightBuffer(int index)
        {
            if (index < 0 || index >= 10)
                throw new ArgumentOutOfRangeException(nameof(index), "SteeringLeftRightBuffer has 10 slots (0..9).");
            return Memory.ReadInt16(BaseAddress + 0x54 + index * 2);
        }

        /// <summary>Writes one slot of the steering buffer (see <see cref="GetSteeringLeftRightBuffer"/>).</summary>
        public void SetSteeringLeftRightBuffer(int index, short value)
        {
            if (index < 0 || index >= 10)
                throw new ArgumentOutOfRangeException(nameof(index), "SteeringLeftRightBuffer has 10 slots (0..9).");
            Memory.WriteInt16(BaseAddress + 0x54 + index * 2, value);
        }

        // int at offset 0x68
        public int DrunkDrivingBufferUsed
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)] get => Memory.ReadInt32(BaseAddress + 0x68);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] set => Memory.WriteInt32(BaseAddress + 0x68, value);
        }

        // CControllerState at offset 0x6C
        public CControllerState PCTempKeyState
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)] get => Memory.ReadStruct<CControllerState>(BaseAddress + 0x6C);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] set => Memory.WriteStruct<CControllerState>(BaseAddress + 0x6C, value);
        }

        // CControllerState at offset 0x96
        public CControllerState PCTempJoyState
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)] get => Memory.ReadStruct<CControllerState>(BaseAddress + 0x96);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] set => Memory.WriteStruct<CControllerState>(BaseAddress + 0x96, value);
        }

        // CControllerState at offset 0xC0
        public CControllerState PCTempMouseState
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)] get => Memory.ReadStruct<CControllerState>(BaseAddress + 0xC0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] set => Memory.WriteStruct<CControllerState>(BaseAddress + 0xC0, value);
        }

        // short at offset 0xEA
        public short FieldEA
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)] get => Memory.ReadInt16(BaseAddress + 0xEA);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] set => Memory.WriteInt16(BaseAddress + 0xEA, value);
        }

        // short at offset 0xEC
        /// <summary>Input mode of the pad (0 = mouse+keys, 1 = joystick…, see the game's frontend).</summary>
        public short Mode
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)] get => Memory.ReadInt16(BaseAddress + 0xEC);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] set => Memory.WriteInt16(BaseAddress + 0xEC, value);
        }

        // short at offset 0xEE
        /// <summary>Remaining duration of the pad shake started by <see cref="StartShake"/>.</summary>
        public short ShakeDur
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)] get => Memory.ReadInt16(BaseAddress + 0xEE);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] set => Memory.WriteInt16(BaseAddress + 0xEE, value);
        }

        // short at offset 0xF0
        /// <summary>Non-zero while the player controls are disabled by the game.</summary>
        public short DisablePlayerControls
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)] get => Memory.ReadInt16(BaseAddress + 0xF0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] set => Memory.WriteInt16(BaseAddress + 0xF0, value);
        }

        // unsigned char at offset 0xF2
        public byte ShakeFreq
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)] get => Memory.ReadByte(BaseAddress + 0xF2);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] set => Memory.WriteByte(BaseAddress + 0xF2, value);
        }

        // char[5] at offset 0xF3 — history of horn presses, used by the game logic.
        /// <summary>One byte of the horn history (0..4).</summary>
        public byte GetHornHistory(int index)
        {
            if (index < 0 || index >= 5)
                throw new ArgumentOutOfRangeException(nameof(index), "bHornHistory has 5 slots (0..4).");
            return Memory.ReadByte(BaseAddress + 0xF3 + index);
        }

        // unsigned char at offset 0xF8
        public byte CurrHornHistory
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)] get => Memory.ReadByte(BaseAddress + 0xF8);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] set => Memory.WriteByte(BaseAddress + 0xF8, value);
        }

        // unsigned char at offset 0xF9
        public byte JustOutOfFrontEnd
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)] get => Memory.ReadByte(BaseAddress + 0xF9);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] set => Memory.WriteByte(BaseAddress + 0xF9, value);
        }

        // unsigned char at offset 0xFA
        public byte ApplyBrakes
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)] get => Memory.ReadByte(BaseAddress + 0xFA);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] set => Memory.WriteByte(BaseAddress + 0xFA, value);
        }

        // char[12] at offset 0xFB and pad byte at 0x107 (unused by the SDK)

        // int at offset 0x108
        /// <summary>Timestamp of the last input, used by <see cref="InputHowLongAgo"/>.</summary>
        public int LastTimeTouched
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)] get => Memory.ReadInt32(BaseAddress + 0x108);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] set => Memory.WriteInt32(BaseAddress + 0x108, value);
        }

        // int at offset 0x10C
        /// <summary>Average weapon recently used, smoothed by <see cref="ResetAverageWeapon"/>.</summary>
        public int AverageWeapon
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)] get => Memory.ReadInt32(BaseAddress + 0x10C);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] set => Memory.WriteInt32(BaseAddress + 0x10C, value);
        }

        // int at offset 0x110
        public int AverageEntries
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)] get => Memory.ReadInt32(BaseAddress + 0x110);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] set => Memory.WriteInt32(BaseAddress + 0x110, value);
        }
    }
}
