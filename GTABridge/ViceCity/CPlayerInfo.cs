using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>CPlayerInfo wrapper (Vice City 1.0 EN). Size: 0x170. Array of 8 players at CWorld::Players @ 0x94AD28. Offsets verified against plugin-sdk (CPlayerInfo.h).</summary>
    public partial class CPlayerInfo
    {
        /// <summary>Base address of the CPlayerInfo[8] array (CWorld::Players).</summary>
        private const int PlayersArrayAddr = 0x94AD28;
        private const int PlayerInfoSize = 0x170;

        private static CPlayerInfo[] _playersCache;

        // --- Player model/skin change (VC 1.0 EN) ---
        // CPlayerInfo::SetPlayerSkin(char const*) 0x4BBB70 (thiscall)
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _SetPlayerSkinFn(IntPtr _this, IntPtr skinName);
        private static _SetPlayerSkinFn _SetPlayerSkinStorage;
        private static _SetPlayerSkinFn _SetPlayerSkin =>
            _SetPlayerSkinStorage ?? (_SetPlayerSkinStorage = Memory.CallFunction<_SetPlayerSkinFn>(0x4BBB70));

        // CPlayerInfo::LoadPlayerSkin() 0x4BBB30 / DeletePlayerSkin() 0x4BBB10
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisVoidFn(IntPtr _this);
        private static _ThisVoidFn _LoadPlayerSkinStorage;
        private static _ThisVoidFn _LoadPlayerSkin =>
            _LoadPlayerSkinStorage ?? (_LoadPlayerSkinStorage = Memory.CallFunction<_ThisVoidFn>(0x4BBB30));
        private static _ThisVoidFn _DeletePlayerSkinStorage;
        private static _ThisVoidFn _DeletePlayerSkin =>
            _DeletePlayerSkinStorage ?? (_DeletePlayerSkinStorage = Memory.CallFunction<_ThisVoidFn>(0x4BBB10));

        // Persistent native buffer for the name (the function stores the pointer, rule 10).
        private static IntPtr _skinNameBuffer;

        /// <summary>Gets a player by index (0-7).</summary>
        public static CPlayerInfo GetPlayer(int index)
        {
            if (index < 0 || index >= 8) throw new ArgumentOutOfRangeException(nameof(index), "0..7");
            return new CPlayerInfo((IntPtr)(PlayersArrayAddr + index * PlayerInfoSize));
        }

        /// <summary>Player 1 (main).</summary>
        public static CPlayerInfo Player1 => GetPlayer(0);

        /// <summary>The 8 player slots.</summary>
        public static CPlayerInfo[] AllPlayers
        {
            get
            {
                if (_playersCache == null)
                {
                    _playersCache = new CPlayerInfo[8];
                    for (int i = 0; i < 8; i++)
                        _playersCache[i] = GetPlayer(i);
                }
                return _playersCache;
            }
        }

        public CPlayerInfo(IntPtr address) => BaseAddress = address.ToInt32();

        public CPlayerInfo(int address) => BaseAddress = address;

        public int BaseAddress { get; }

        // --- Field offsets (VALIDATE_OFFSET, VC 1.0 EN) ---
        private const int m_pPedOffset = 0x0;
        private const int m_pRemoteVehicleOffset = 0x4;
        private const int m_ColModelOffset = 0x8;
        private const int m_pVehicleExOffset = 0x54;
        private const int m_aszPlayerNameOffset = 0x58;         // char[70]
        private const int m_nMoneyOffset = 0xA0;
        private const int m_nDisplayMoneyOffset = 0xA4;
        private const int m_nCollectablesCollectedOffset = 0xA8;
        private const int m_nCollectablesTotalOffset = 0xAC;
        private const int field_B0Offset = 0xB0;
        private const int m_nTaxiTimerOffset = 0xB4;
        private const int m_bTaxiTimerScoreOffset = 0xB8;
        private const int m_nHookerTimerOffset = 0xBC;
        private const int m_nHookerMoneyTimerOffset = 0xC0;
        private const int m_nHookerTimeOffset = 0xC4;
        private const int m_pHookerOffset = 0xC8;
        private const int m_nPlayerStateOffset = 0xCC;
        private const int m_nDeathFadeTimerOffset = 0xD0;
        private const int m_bFadeAfterRemoteVehicleExplosionOffset = 0xD4;
        private const int m_nLastTimeArrestedOffset = 0xD8;
        private const int m_nLastTimeEnergyLostOffset = 0xDC;
        private const int m_nLastTimeArmourLostOffset = 0xE0;
        private const int m_nLastTimeBigGunFiredOffset = 0xE4;
        private const int m_nTimesUpsideDownInARowOffset = 0xE8;
        private const int m_nTimesStuckInARowOffset = 0xEC;
        private const int m_nVehicleTimeOnTwoWheelsOffset = 0xF0;
        private const int m_fVehicleDistanceOnTwoWheelsOffset = 0xF4;
        private const int m_nVehicleTimeInAirOffset = 0xF8;
        private const int m_nCarDensityForCurrentZoneOffset = 0x128;
        private const int m_fRoadDensityAroundPlayerOffset = 0x12C;
        private const int m_nTimeOfLastCarExplosionCausedOffset = 0x130;
        private const int m_nExplosionMultiplierOffset = 0x134;
        private const int m_bInfiniteSprintOffset = 0x140;
        private const int m_bFastReloadOffset = 0x141;
        private const int m_bFireProofOffset = 0x142;
        private const int m_nMaxHealthOffset = 0x143;
        private const int m_nMaxArmourOffset = 0x144;
        private const int m_bGetOutOfJailFreeOffset = 0x145;
        private const int m_bGetOutOfHospitalFreeOffset = 0x146;
        private const int m_bCanDoDriveByOffset = 0x147;
        private const int m_nBustedAudioStatusOffset = 0x148;
        private const int m_nLastBustMessageNumberOffset = 0x14A;
        private const int m_szSkinNameOffset = 0x14C;            // char[32]
        private const int m_pSkinTextureOffset = 0x16C;

        /// <summary>Player's ped.</summary>
        public CPlayerPed Ped
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new CPlayerPed((IntPtr)Memory.ReadInt32(BaseAddress + m_pPedOffset));
        }

        /// <summary>Remote vehicle (RC car, etc.).</summary>
        public CVehicle RemoteVehicle
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new CVehicle((IntPtr)Memory.ReadInt32(BaseAddress + m_pRemoteVehicleOffset));
        }

        /// <summary>Player name.</summary>
        public string PlayerName
        {
            get => Memory.ReadString(BaseAddress + m_aszPlayerNameOffset, 70);
            set => Memory.WriteString(BaseAddress + m_aszPlayerNameOffset, value, 70);
        }

        /// <summary>Money (real).</summary>
        public int Money
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt32(BaseAddress + m_nMoneyOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + m_nMoneyOffset, value);
        }

        /// <summary>Money shown in the HUD.</summary>
        public int DisplayMoney
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt32(BaseAddress + m_nDisplayMoneyOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + m_nDisplayMoneyOffset, value);
        }

        /// <summary>Collectables collected.</summary>
        public int CollectablesCollected
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt32(BaseAddress + m_nCollectablesCollectedOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + m_nCollectablesCollectedOffset, value);
        }

        /// <summary>Total collectables.</summary>
        public int CollectablesTotal
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt32(BaseAddress + m_nCollectablesTotalOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + m_nCollectablesTotalOffset, value);
        }

        /// <summary>Taxi timer.</summary>
        public uint TaxiTimer
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nTaxiTimerOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nTaxiTimerOffset, value);
        }

        /// <summary>Taxi score active.</summary>
        public bool TaxiTimerScore
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.Read1bBool(BaseAddress + m_bTaxiTimerScoreOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.Write1bBool(BaseAddress + m_bTaxiTimerScoreOffset, value);
        }

        /// <summary>Hooker timer.</summary>
        public int HookerTimer
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt32(BaseAddress + m_nHookerTimerOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + m_nHookerTimerOffset, value);
        }

        /// <summary>Associated prostitute.</summary>
        public CPed Hooker
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new CPed((IntPtr)Memory.ReadInt32(BaseAddress + m_pHookerOffset));
        }

        /// <summary>Player state.</summary>
        public ePlayerState PlayerState
        {
            get => (ePlayerState)Memory.ReadByte(BaseAddress + m_nPlayerStateOffset);
            set => Memory.WriteByte(BaseAddress + m_nPlayerStateOffset, (byte)value);
        }

        /// <summary>Death fade timer.</summary>
        public uint DeathFadeTimer
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nDeathFadeTimerOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nDeathFadeTimerOffset, value);
        }

        /// <summary>Last time arrested.</summary>
        public uint LastTimeArrested
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nLastTimeArrestedOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nLastTimeArrestedOffset, value);
        }

        /// <summary>Last time without energy.</summary>
        public uint LastTimeEnergyLost
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nLastTimeEnergyLostOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nLastTimeEnergyLostOffset, value);
        }

        /// <summary>Last time without armour.</summary>
        public uint LastTimeArmourLost
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nLastTimeArmourLostOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nLastTimeArmourLostOffset, value);
        }

        /// <summary>Last time a big gun was fired.</summary>
        public uint LastTimeBigGunFired
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nLastTimeBigGunFiredOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nLastTimeBigGunFiredOffset, value);
        }

        /// <summary>Times upside down in a row.</summary>
        public uint TimesUpsideDownInARow
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nTimesUpsideDownInARowOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nTimesUpsideDownInARowOffset, value);
        }

        /// <summary>Times stuck in a row.</summary>
        public uint TimesStuckInARow
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nTimesStuckInARowOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nTimesStuckInARowOffset, value);
        }

        /// <summary>Time the vehicle has been on two wheels.</summary>
        public uint VehicleTimeOnTwoWheels
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nVehicleTimeOnTwoWheelsOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nVehicleTimeOnTwoWheelsOffset, value);
        }

        /// <summary>Distance of the vehicle on two wheels.</summary>
        public float VehicleDistanceOnTwoWheels
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fVehicleDistanceOnTwoWheelsOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fVehicleDistanceOnTwoWheelsOffset, value);
        }

        /// <summary>Time the vehicle has been in the air.</summary>
        public uint VehicleTimeInAir
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nVehicleTimeInAirOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nVehicleTimeInAirOffset, value);
        }

        /// <summary>Car density for the current zone.</summary>
        public short CarDensityForCurrentZone
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt16(BaseAddress + m_nCarDensityForCurrentZoneOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt16(BaseAddress + m_nCarDensityForCurrentZoneOffset, value);
        }

        /// <summary>Traffic density around the player.</summary>
        public float RoadDensityAroundPlayer
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fRoadDensityAroundPlayerOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fRoadDensityAroundPlayerOffset, value);
        }

        /// <summary>Time of the last car explosion caused.</summary>
        public int TimeOfLastCarExplosionCaused
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt32(BaseAddress + m_nTimeOfLastCarExplosionCausedOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + m_nTimeOfLastCarExplosionCausedOffset, value);
        }

        /// <summary>Explosion multiplier.</summary>
        public int ExplosionMultiplier
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt32(BaseAddress + m_nExplosionMultiplierOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + m_nExplosionMultiplierOffset, value);
        }

        /// <summary>Infinite sprint cheat active.</summary>
        public bool InfiniteSprint
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.Read1bBool(BaseAddress + m_bInfiniteSprintOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.Write1bBool(BaseAddress + m_bInfiniteSprintOffset, value);
        }

        /// <summary>Fast reload cheat active.</summary>
        public bool FastReload
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.Read1bBool(BaseAddress + m_bFastReloadOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.Write1bBool(BaseAddress + m_bFastReloadOffset, value);
        }

        /// <summary>Fire immunity cheat active.</summary>
        public bool FireProof
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.Read1bBool(BaseAddress + m_bFireProofOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.Write1bBool(BaseAddress + m_bFireProofOffset, value);
        }

        /// <summary>Maximum health (0-255).</summary>
        public byte MaxHealth
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + m_nMaxHealthOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + m_nMaxHealthOffset, value);
        }

        /// <summary>Maximum armour (0-255).</summary>
        public byte MaxArmour
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + m_nMaxArmourOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + m_nMaxArmourOffset, value);
        }

        /// <summary>Does not lose money/weapons when arrested.</summary>
        public bool GetOutOfJailFree
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.Read1bBool(BaseAddress + m_bGetOutOfJailFreeOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.Write1bBool(BaseAddress + m_bGetOutOfJailFreeOffset, value);
        }

        /// <summary>Does not lose money when healed.</summary>
        public bool GetOutOfHospitalFree
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.Read1bBool(BaseAddress + m_bGetOutOfHospitalFreeOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.Write1bBool(BaseAddress + m_bGetOutOfHospitalFreeOffset, value);
        }

        /// <summary>Can do drive-by.</summary>
        public bool CanDoDriveBy
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.Read1bBool(BaseAddress + m_bCanDoDriveByOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.Write1bBool(BaseAddress + m_bCanDoDriveByOffset, value);
        }

        /// <summary>Skin name.</summary>
        public string SkinName
        {
            get => Memory.ReadString(BaseAddress + m_szSkinNameOffset, 32);
            set => Memory.WriteString(BaseAddress + m_szSkinNameOffset, value, 32);
        }

        /// <summary>Player position (from the ped).</summary>
        public CVector GetPos()
        {
            var ped = Ped;
            if (ped == null || ped.BaseAddress == 0) return default;
            return ped.Placement.pos;
        }

        /// <summary>Is the player alive and playing?</summary>
        public bool IsPlaying => PlayerState == ePlayerState.PLAYERSTATE_PLAYING;

        /// <summary>Has the player died?</summary>
        public bool HasDied => PlayerState == ePlayerState.PLAYERSTATE_HASDIED;

        /// <summary>Has the player been arrested?</summary>
        public bool HasBeenArrested => PlayerState == ePlayerState.PLAYERSTATE_HASBEENARRESTED;

        /// <summary>
        /// Changes the player model/skin by NAME (calls <c>CPlayerInfo::SetPlayerSkin</c> 0x4BBB70).
        /// The model must be loaded first (e.g. with <see cref="CStreaming.RequestSpecialChar"/> /
        /// the <c>023C LOAD_SPECIAL_CHARACTER</c> opcode). This is the right way: <c>CEntity.SetModelIndex</c>
        /// directly leaves the player's clump inconsistent and the game crashes.
        /// </summary>
        public void SetPlayerSkin(string skinName)
        {
            if (_skinNameBuffer == IntPtr.Zero) _skinNameBuffer = Memory.Allocate(32);
            Memory.WriteString(_skinNameBuffer.ToInt32(), skinName, 32);
            _SetPlayerSkin((IntPtr)BaseAddress, _skinNameBuffer);
        }

        /// <summary>Loads the player's current skin (<c>CPlayerInfo::LoadPlayerSkin</c> 0x4BBB30).</summary>
        public void LoadPlayerSkin() => _LoadPlayerSkin((IntPtr)BaseAddress);

        /// <summary>Removes the player's current skin (<c>CPlayerInfo::DeletePlayerSkin</c> 0x4BBB10).</summary>
        public void DeletePlayerSkin() => _DeletePlayerSkin((IntPtr)BaseAddress);
    }

    /// <summary>Player state (from plugin-sdk ePlayerState).</summary>
    public enum ePlayerState : byte
    {
        PLAYERSTATE_PLAYING = 0,
        PLAYERSTATE_HASDIED = 1,
        PLAYERSTATE_HASBEENARRESTED = 2,
        PLAYERSTATE_FAILEDMISSION = 3,
        PLAYERSTATE_LEFTGAME = 4
    }
}
