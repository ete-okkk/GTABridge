using System;
using System.Runtime.CompilerServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CCam - instancia individual de cámara (Vice City 1.0 EN).
    /// Parte de <see cref="CCamera"/> (m_asCams[3]).
    /// Offsets verificados contra plugin-sdk (plugin_vc/game_vc/CCam.h).
    /// </summary>
    public class CCam
    {
        /// <summary>sizeof(CCam) nativo.</summary>
        public const int Size = 0x1CC;

        public int BaseAddress;

        public CCam(IntPtr address) => BaseAddress = address.ToInt32();

        public CCam(int address) => BaseAddress = address;

        // --- Banderas bool (byte) ---
        private const int m_bBelowMinDistOffset = 0x0;
        private const int m_bBehindPlayerDesiredOffset = 0x1;
        private const int m_bCamLookingAtVectorOffset = 0x2;
        private const int m_bCollisionChecksOnOffset = 0x3;
        private const int m_bFixingBetaOffset = 0x4;
        private const int m_bTheHeightFixerVehicleIsATrainOffset = 0x5;
        private const int m_bLookBehindCamWasInFrontOffset = 0x6;
        private const int m_bLookingBehindOffset = 0x7;
        private const int m_bLookingLeftOffset = 0x8;
        private const int m_bLookingRightOffset = 0x9;
        private const int m_bResetStaticsOffset = 0xA;
        private const int m_bRotatingOffset = 0xB;

        // --- Ints ---
        private const int m_nCamModeOffset = 0xC;   // short
        private const int m_nFinishTimeOffset = 0x10;
        private const int m_nDoCollisionChecksOnFrameNumOffset = 0x14;
        private const int m_nDoCollisionCheckEveryNumOfFramesOffset = 0x18;
        private const int m_nFrameNumWereAtOffset = 0x1C;
        private const int m_nRunningVectorArrayPosOffset = 0x20;
        private const int m_nRunningVectorCounterOffset = 0x24;
        private const int DirectionWasLookingOffset = 0x28;

        // --- Floats ---
        private const int m_fMaxRoleAngleOffset = 0x2C;
        private const int m_fRollOffset = 0x30;
        private const int m_fRollSpeedOffset = 0x34;
        private const int m_fSyphonModeTargetZOffSetOffset = 0x38;
        private const int m_fAmountFractionObscuredOffset = 0x3C;
        private const int m_fAlphaSpeedOverOneFrameOffset = 0x40;
        private const int m_fBetaSpeedOverOneFrameOffset = 0x44;
        private const int m_fBufferedTargetBetaOffset = 0x48;
        private const int m_fBufferedTargetOrientationOffset = 0x4C;
        private const int m_fBufferedTargetOrientationSpeedOffset = 0x50;
        private const int m_fCamBufferedHeightOffset = 0x54;
        private const int m_fCamBufferedHeightSpeedOffset = 0x58;
        private const int m_fCloseInPedHeightOffsetOffset = 0x5C;
        private const int m_fCloseInPedHeightOffsetSpeedOffset = 0x60;
        private const int m_fCloseInCarHeightOffsetOffset = 0x64;
        private const int m_fCloseInCarHeightOffsetSpeedOffset = 0x68;
        private const int m_fDimensionOfHighestNearCarOffset = 0x6C;
        private const int m_fDistanceBeforeChangesOffset = 0x70;
        private const int m_fFovSpeedOverOneFrameOffset = 0x74;
        private const int m_fMinDistAwayFromCamWhenInterPolatingOffset = 0x78;
        private const int m_fPedBetweenCameraHeightOffsetOffset = 0x7C;
        private const int m_fPlayerInFrontSyphonAngleOffSetOffset = 0x80;
        private const int m_fRadiusForDeadOffset = 0x84;
        private const int m_fRealGroundDistOffset = 0x88;
        private const int m_fTargetBetaOffset = 0x8C;
        private const int m_fTimeElapsedFloatOffset = 0x90;
        private const int m_fTiltOffset = 0x94;
        private const int m_fTiltSpeedOffset = 0x98;
        private const int m_fTransitionBetaOffset = 0x9C;
        private const int m_fTrueBetaOffset = 0xA0;
        private const int m_fTrueAlphaOffset = 0xA4;
        private const int m_fInitialPlayerOrientationOffset = 0xA8;
        private const int m_fVerticalAngleOffset = 0xAC;
        private const int m_fAlphaSpeedOffset = 0xB0;
        private const int m_fFOVOffset = 0xB4;
        private const int m_fFOVSpeedOffset = 0xB8;
        private const int m_fHorizontalAngleOffset = 0xBC;
        private const int m_fBetaSpeedOffset = 0xC0;
        private const int m_fDistanceOffset = 0xC4;
        private const int m_fDistanceSpeedOffset = 0xC8;
        private const int m_fCA_MIN_DISTANCEOffset = 0xCC;
        private const int m_fCA_MAX_DISTANCEOffset = 0xD0;
        private const int m_fSpeedVarOffset = 0xD4;
        private const int m_fTargetZoomGroundOneOffset = 0xD8;
        private const int m_fTargetZoomGroundTwoOffset = 0xDC;
        private const int m_fTargetZoomGroundThreeOffset = 0xE0;
        private const int m_fTargetZoomOneZExtraOffset = 0xE4;
        private const int m_fTargetZoomTwoZExtraOffset = 0xE8;
        private const int m_fTargetZoomThreeZExtraOffset = 0xEC;
        private const int m_fTargetZoomZCloseInOffset = 0xF0;
        private const int m_fMinRealGroundDistOffset = 0xF4;
        private const int m_fTargetCloseInDistOffset = 0xF8;

        // --- Vectores ---
        private const int m_vecSourceSpeedOverOneFrameOffset = 0xFC;
        private const int m_vecTargetSpeedOverOneFrameOffset = 0x108;
        private const int m_vecUpOverOneFrameOffset = 0x114;
        private const int m_vecTargetCoorsForFudgeInterOffset = 0x120;
        private const int m_vecCamFixedModeVectorOffset = 0x12C;
        private const int m_vecCamFixedModeSourceOffset = 0x138;
        private const int m_vecCamFixedModeUpOffSetOffset = 0x144;
        private const int m_vecLastAboveWaterCamPositionOffset = 0x150;
        private const int m_vecBufferedPlayerBodyOffsetOffset = 0x15C;
        private const int m_vecFrontOffset = 0x168;
        private const int m_vecSourceOffset = 0x174;
        private const int m_vecSourceBeforeLookBehindOffset = 0x180;
        private const int m_vecUpOffset = 0x18C;
        private const int m_arrPreviousVectorsOffset = 0x198;   // CVector[2]
        private const int m_pCamTargetEntityOffset = 0x1B0;
        private const int m_fCameraDistanceOffset = 0x1B4;
        private const int m_fIdealAlphaOffset = 0x1B8;
        private const int m_fPlayerVelocityOffset = 0x1BC;
        private const int m_pLastCarEnteredOffset = 0x1C0;
        private const int m_pLastPedLookedAtOffset = 0x1C4;
        private const int m_bFirstPersonRunAboutActiveOffset = 0x1C8;

        // --- Propiedades ---

        /// <summary>Modo de cámara actual (eCamMode).</summary>
        public short CamMode
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt16(BaseAddress + m_nCamModeOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt16(BaseAddress + m_nCamModeOffset, value);
        }

        /// <summary>Tiempo en que el modo termina.</summary>
        public uint FinishTime
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nFinishTimeOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nFinishTimeOffset, value);
        }

        public float Roll
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fRollOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fRollOffset, value);
        }

        public float RollSpeed
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fRollSpeedOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fRollSpeedOffset, value);
        }

        public float FOV
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fFOVOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fFOVOffset, value);
        }

        public float Distance
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fDistanceOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fDistanceOffset, value);
        }

        public float HorizontalAngle
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fHorizontalAngleOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fHorizontalAngleOffset, value);
        }

        public float VerticalAngle
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fVerticalAngleOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fVerticalAngleOffset, value);
        }

        /// <summary>Vector "front" (dirección de vista).</summary>
        public CVector Front
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadVector(BaseAddress + m_vecFrontOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteVector(BaseAddress + m_vecFrontOffset, value);
        }

        /// <summary>Vector "source" (posición de la cámara en el mundo).</summary>
        public CVector Source
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadVector(BaseAddress + m_vecSourceOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteVector(BaseAddress + m_vecSourceOffset, value);
        }

        public CVector SourceBeforeLookBehind
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadVector(BaseAddress + m_vecSourceBeforeLookBehindOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteVector(BaseAddress + m_vecSourceBeforeLookBehindOffset, value);
        }

        /// <summary>Vector "up".</summary>
        public CVector Up
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadVector(BaseAddress + m_vecUpOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteVector(BaseAddress + m_vecUpOffset, value);
        }

        /// <summary>Entidad objetivo de la cámara.</summary>
        public CEntity CamTargetEntity
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new CEntity((IntPtr)Memory.ReadInt32(BaseAddress + m_pCamTargetEntityOffset));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + m_pCamTargetEntityOffset, value?.BaseAddress ?? 0);
        }

        public float CameraDistance
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fCameraDistanceOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fCameraDistanceOffset, value);
        }

        public float IdealAlpha
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fIdealAlphaOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fIdealAlphaOffset, value);
        }

        public float PlayerVelocity
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fPlayerVelocityOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fPlayerVelocityOffset, value);
        }
    }
}
