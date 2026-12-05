using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CPlayerInfo wrapper (Vice City 1.0 EN). Size: 0x170.
    /// Array de 8 jugadores en CWorld::Players @ 0x94AD28.
    /// Offsets verificados contra plugin-sdk (CPlayerInfo.h).
    /// </summary>
    public class CPlayerInfo
    {
        /// <summary>Dirección base del array CPlayerInfo[8] (CWorld::Players).</summary>
        private const int PlayersArrayAddr = 0x94AD28;
        private const int PlayerInfoSize = 0x170;

        private static CPlayerInfo[] _playersCache;

        // --- Cambio de modelo/skin del jugador (VC 1.0 EN) ---
        // CPlayerInfo::SetPlayerSkin(char const*) 0x4BBB70 (thiscall)
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _SetPlayerSkinFn(IntPtr _this, IntPtr skinName);
        private static readonly _SetPlayerSkinFn _SetPlayerSkin = Memory.CallFunction<_SetPlayerSkinFn>(0x4BBB70);

        // CPlayerInfo::LoadPlayerSkin() 0x4BBB30 / DeletePlayerSkin() 0x4BBB10
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisVoidFn(IntPtr _this);
        private static readonly _ThisVoidFn _LoadPlayerSkin = Memory.CallFunction<_ThisVoidFn>(0x4BBB30);
        private static readonly _ThisVoidFn _DeletePlayerSkin = Memory.CallFunction<_ThisVoidFn>(0x4BBB10);

        // Buffer nativo persistente para el nombre (la funcion guarda el puntero, regla 10).
        private static IntPtr _skinNameBuffer;

        /// <summary>Obtiene un jugador por índice (0-7).</summary>
        public static CPlayerInfo GetPlayer(int index)
        {
            if (index < 0 || index >= 8) throw new ArgumentOutOfRangeException(nameof(index), "0..7");
            return new CPlayerInfo((IntPtr)(PlayersArrayAddr + index * PlayerInfoSize));
        }

        /// <summary>Jugador 1 (principal).</summary>
        public static CPlayerInfo Player1 => GetPlayer(0);

        /// <summary>Los 8 slots de jugador.</summary>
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

        // --- Offsets de campos (VALIDATE_OFFSET, VC 1.0 EN) ---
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

        /// <summary>Ped del jugador.</summary>
        public CPlayerPed Ped
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new CPlayerPed((IntPtr)Memory.ReadInt32(BaseAddress + m_pPedOffset));
        }

        /// <summary>Vehículo remoto (coche teledirigido, etc.).</summary>
        public CVehicle RemoteVehicle
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new CVehicle((IntPtr)Memory.ReadInt32(BaseAddress + m_pRemoteVehicleOffset));
        }

        /// <summary>Nombre del jugador.</summary>
        public string PlayerName
        {
            get => Memory.ReadString(BaseAddress + m_aszPlayerNameOffset, 70);
            set => Memory.WriteString(BaseAddress + m_aszPlayerNameOffset, value, 70);
        }

        /// <summary>Dinero (real).</summary>
        public int Money
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt32(BaseAddress + m_nMoneyOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + m_nMoneyOffset, value);
        }

        /// <summary>Dinero mostrado en el HUD.</summary>
        public int DisplayMoney
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt32(BaseAddress + m_nDisplayMoneyOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + m_nDisplayMoneyOffset, value);
        }

        /// <summary>Coleccionables recogidos.</summary>
        public int CollectablesCollected
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt32(BaseAddress + m_nCollectablesCollectedOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + m_nCollectablesCollectedOffset, value);
        }

        /// <summary>Total de coleccionables.</summary>
        public int CollectablesTotal
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt32(BaseAddress + m_nCollectablesTotalOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + m_nCollectablesTotalOffset, value);
        }

        /// <summary>Temporizador de taxi.</summary>
        public uint TaxiTimer
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nTaxiTimerOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nTaxiTimerOffset, value);
        }

        /// <summary>Puntuación de taxi activa.</summary>
        public bool TaxiTimerScore
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.Read1bBool(BaseAddress + m_bTaxiTimerScoreOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.Write1bBool(BaseAddress + m_bTaxiTimerScoreOffset, value);
        }

        /// <summary>Temporizador de prostituta.</summary>
        public int HookerTimer
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt32(BaseAddress + m_nHookerTimerOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + m_nHookerTimerOffset, value);
        }

        /// <summary>Prostituta asociada.</summary>
        public CPed Hooker
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new CPed((IntPtr)Memory.ReadInt32(BaseAddress + m_pHookerOffset));
        }

        /// <summary>Estado del jugador.</summary>
        public ePlayerState PlayerState
        {
            get => (ePlayerState)Memory.ReadByte(BaseAddress + m_nPlayerStateOffset);
            set => Memory.WriteByte(BaseAddress + m_nPlayerStateOffset, (byte)value);
        }

        /// <summary>Temporizador de fundido de muerte.</summary>
        public uint DeathFadeTimer
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nDeathFadeTimerOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nDeathFadeTimerOffset, value);
        }

        /// <summary>Última vez arrestado.</summary>
        public uint LastTimeArrested
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nLastTimeArrestedOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nLastTimeArrestedOffset, value);
        }

        /// <summary>Última vez sin energía.</summary>
        public uint LastTimeEnergyLost
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nLastTimeEnergyLostOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nLastTimeEnergyLostOffset, value);
        }

        /// <summary>Última vez sin armadura.</summary>
        public uint LastTimeArmourLost
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nLastTimeArmourLostOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nLastTimeArmourLostOffset, value);
        }

        /// <summary>Última vez disparada arma grande.</summary>
        public uint LastTimeBigGunFired
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nLastTimeBigGunFiredOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nLastTimeBigGunFiredOffset, value);
        }

        /// <summary>Veces boca abajo seguidas.</summary>
        public uint TimesUpsideDownInARow
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nTimesUpsideDownInARowOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nTimesUpsideDownInARowOffset, value);
        }

        /// <summary>Veces atascado seguidas.</summary>
        public uint TimesStuckInARow
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nTimesStuckInARowOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nTimesStuckInARowOffset, value);
        }

        /// <summary>Tiempo del vehículo sobre dos ruedas.</summary>
        public uint VehicleTimeOnTwoWheels
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nVehicleTimeOnTwoWheelsOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nVehicleTimeOnTwoWheelsOffset, value);
        }

        /// <summary>Distancia del vehículo sobre dos ruedas.</summary>
        public float VehicleDistanceOnTwoWheels
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fVehicleDistanceOnTwoWheelsOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fVehicleDistanceOnTwoWheelsOffset, value);
        }

        /// <summary>Tiempo del vehículo en el aire.</summary>
        public uint VehicleTimeInAir
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nVehicleTimeInAirOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nVehicleTimeInAirOffset, value);
        }

        /// <summary>Densidad de coches para la zona actual.</summary>
        public short CarDensityForCurrentZone
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt16(BaseAddress + m_nCarDensityForCurrentZoneOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt16(BaseAddress + m_nCarDensityForCurrentZoneOffset, value);
        }

        /// <summary>Densidad de tráfico alrededor del jugador.</summary>
        public float RoadDensityAroundPlayer
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fRoadDensityAroundPlayerOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fRoadDensityAroundPlayerOffset, value);
        }

        /// <summary>Momento de la última explosión de coche causada.</summary>
        public int TimeOfLastCarExplosionCaused
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt32(BaseAddress + m_nTimeOfLastCarExplosionCausedOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + m_nTimeOfLastCarExplosionCausedOffset, value);
        }

        /// <summary>Multiplicador de explosión.</summary>
        public int ExplosionMultiplier
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt32(BaseAddress + m_nExplosionMultiplierOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + m_nExplosionMultiplierOffset, value);
        }

        /// <summary>Truco de sprint infinito activo.</summary>
        public bool InfiniteSprint
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.Read1bBool(BaseAddress + m_bInfiniteSprintOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.Write1bBool(BaseAddress + m_bInfiniteSprintOffset, value);
        }

        /// <summary>Truco de recarga rápida activo.</summary>
        public bool FastReload
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.Read1bBool(BaseAddress + m_bFastReloadOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.Write1bBool(BaseAddress + m_bFastReloadOffset, value);
        }

        /// <summary>Truco de inmunidad al fuego activo.</summary>
        public bool FireProof
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.Read1bBool(BaseAddress + m_bFireProofOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.Write1bBool(BaseAddress + m_bFireProofOffset, value);
        }

        /// <summary>Salud máxima (0-255).</summary>
        public byte MaxHealth
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + m_nMaxHealthOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + m_nMaxHealthOffset, value);
        }

        /// <summary>Armadura máxima (0-255).</summary>
        public byte MaxArmour
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + m_nMaxArmourOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + m_nMaxArmourOffset, value);
        }

        /// <summary>No pierde dinero/armas al ser arrestado.</summary>
        public bool GetOutOfJailFree
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.Read1bBool(BaseAddress + m_bGetOutOfJailFreeOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.Write1bBool(BaseAddress + m_bGetOutOfJailFreeOffset, value);
        }

        /// <summary>No pierde dinero al ser curado.</summary>
        public bool GetOutOfHospitalFree
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.Read1bBool(BaseAddress + m_bGetOutOfHospitalFreeOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.Write1bBool(BaseAddress + m_bGetOutOfHospitalFreeOffset, value);
        }

        /// <summary>Puede hacer drive-by.</summary>
        public bool CanDoDriveBy
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.Read1bBool(BaseAddress + m_bCanDoDriveByOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.Write1bBool(BaseAddress + m_bCanDoDriveByOffset, value);
        }

        /// <summary>Nombre del skin.</summary>
        public string SkinName
        {
            get => Memory.ReadString(BaseAddress + m_szSkinNameOffset, 32);
            set => Memory.WriteString(BaseAddress + m_szSkinNameOffset, value, 32);
        }

        /// <summary>Posición del jugador (desde el ped).</summary>
        public CVector GetPos()
        {
            var ped = Ped;
            if (ped == null || ped.BaseAddress == 0) return default;
            return ped.Placement.pos;
        }

        /// <summary>¿El jugador está vivo y jugando?</summary>
        public bool IsPlaying => PlayerState == ePlayerState.PLAYERSTATE_PLAYING;

        /// <summary>¿El jugador ha muerto?</summary>
        public bool HasDied => PlayerState == ePlayerState.PLAYERSTATE_HASDIED;

        /// <summary>¿El jugador ha sido arrestado?</summary>
        public bool HasBeenArrested => PlayerState == ePlayerState.PLAYERSTATE_HASBEENARRESTED;

        /// <summary>
        /// Cambia el modelo/skin del jugador por NOMBRE (llama a <c>CPlayerInfo::SetPlayerSkin</c> 0x4BBB70).
        /// El modelo debe estar cargado antes (p. ej. con <see cref="CStreaming.RequestSpecialChar"/> /
        /// el opcode <c>023C LOAD_SPECIAL_CHARACTER</c>). Es la via correcta: <c>CEntity.SetModelIndex</c>
        /// a pelo deja el clump del jugador inconsistente y el juego se cae.
        /// </summary>
        public void SetPlayerSkin(string skinName)
        {
            if (_skinNameBuffer == IntPtr.Zero) _skinNameBuffer = Memory.Allocate(32);
            Memory.WriteString(_skinNameBuffer.ToInt32(), skinName, 32);
            _SetPlayerSkin((IntPtr)BaseAddress, _skinNameBuffer);
        }

        /// <summary>Carga la skin actual del jugador (<c>CPlayerInfo::LoadPlayerSkin</c> 0x4BBB30).</summary>
        public void LoadPlayerSkin() => _LoadPlayerSkin((IntPtr)BaseAddress);

        /// <summary>Elimina la skin actual del jugador (<c>CPlayerInfo::DeletePlayerSkin</c> 0x4BBB10).</summary>
        public void DeletePlayerSkin() => _DeletePlayerSkin((IntPtr)BaseAddress);
    }

    /// <summary>Estado del jugador (from plugin-sdk ePlayerState).</summary>
    public enum ePlayerState : byte
    {
        PLAYERSTATE_PLAYING = 0,
        PLAYERSTATE_HASDIED = 1,
        PLAYERSTATE_HASBEENARRESTED = 2,
        PLAYERSTATE_FAILEDMISSION = 3,
        PLAYERSTATE_LEFTGAME = 4
    }
}
