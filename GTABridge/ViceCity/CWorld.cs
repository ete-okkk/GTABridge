using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>CWorld wrapper (Vice City 1.0 EN). All static (cdecl). The world is an 80×80 grid of 50×50-unit sectors; world origin at (-2400, -2000). Addresses verified against plugin-sdk (CWorld.h/.cpp).</summary>
    public static class CWorld
    {
        #region Grid constants
        public const float SectorSizeX = 50.0f;
        public const float SectorSizeY = 50.0f;
        public const int NumSectorsX = 80;
        public const int NumSectorsY = 80;
        public const float WorldMinX = -2400.0f;
        public const float WorldMinY = -2000.0f;
        public const float WorldMaxX = WorldMinX + NumSectorsX * SectorSizeX;
        public const float WorldMaxY = WorldMinY + NumSectorsY * SectorSizeY;
        public const float MapZLowLimit = -100.0f;
        #endregion

        #region Global variables
        /// <summary>CPlayerInfo* CWorld::Players @ 0x94AD28 (stride 0x170).</summary>
        public const int PlayersAddress = 0x94AD28;
        public const int PlayerInfoSize = 0x170;
        public const int PlayerInFocusAddress = 0xA10AFB;         // uchar
        public const int ListMovingEntityPtrsAddress = 0x9B48A8;  // CPtrList
        public const int BigBuildingsListAddress = 0x9785FC;      // CPtrList[3]
        public const int DoingCarCollisionsAddress = 0x9B6E58;    // bool
        public const int CurrentScanCodeAddress = 0xA1098E;       // short
        public const int IncludeDeadPedsAddress = 0xA10AEE;       // bool
        public const int ProcessCutsceneOnlyAddress = 0xA10B1C;   // bool
        public const int IncludeBikersAddress = 0xA10B48;         // bool
        public const int NoMoreCollisionTorqueAddress = 0xA10B49; // bool
        public const int ForceProcessControlAddress = 0xA10B4A;   // bool
        public const int SecondShiftAddress = 0xA10B70;           // bool
        public const int IncludeCarTyresAddress = 0xA10B96;       // bool
        /// <summary>CSector CWorld::ms_aSectors[6400] @ 0x792D30 (array of 80x80 sectors of 50x50).</summary>
        public const int SectorsAddress = 0x792D30;

        /// <summary>CWorld::ms_aSectors[index] (0..6399).</summary>
        public static CSector GetSector(int index) => new CSector(SectorsAddress + index * CSector._Size);
        /// <summary>CWorld::ms_aSectors[y*80 + x].</summary>
        public static CSector GetSector(int x, int y) => GetSector(y * NumSectorsX + x);
        /// <summary>CWorld::ms_aSectors[GetSectorIndexY(y)*80 + GetSectorIndexX(x)].</summary>
        public static CSector GetSectorForCoors(float wx, float wy) => GetSector(GetSectorIndexX(wx), GetSectorIndexY(wy));

        /// <summary>CWorld::Players[i] (CPlayerInfo).</summary>
        public static CPlayerInfo GetPlayer(int index) => new CPlayerInfo(PlayersAddress + index * PlayerInfoSize);
        /// <summary>CWorld::Players[PlayerInFocus].</summary>
        public static CPlayerInfo Player => GetPlayer(PlayerInFocus);

        public static byte PlayerInFocus
        {
            get => Memory.ReadByte(PlayerInFocusAddress);
            set => Memory.WriteByte(PlayerInFocusAddress, value);
        }

        public static short CurrentScanCode
        {
            get => Memory.ReadInt16(CurrentScanCodeAddress);
            set => Memory.WriteInt16(CurrentScanCodeAddress, value);
        }

        public static bool DoingCarCollisions
        {
            get => Memory.Read1bBool(DoingCarCollisionsAddress);
            set => Memory.Write1bBool(DoingCarCollisionsAddress, value);
        }

        public static bool IncludeDeadPeds
        {
            get => Memory.Read1bBool(IncludeDeadPedsAddress);
            set => Memory.Write1bBool(IncludeDeadPedsAddress, value);
        }

        public static bool ProcessCutsceneOnly
        {
            get => Memory.Read1bBool(ProcessCutsceneOnlyAddress);
            set => Memory.Write1bBool(ProcessCutsceneOnlyAddress, value);
        }

        public static bool IncludeBikers
        {
            get => Memory.Read1bBool(IncludeBikersAddress);
            set => Memory.Write1bBool(IncludeBikersAddress, value);
        }

        public static bool NoMoreCollisionTorque
        {
            get => Memory.Read1bBool(NoMoreCollisionTorqueAddress);
            set => Memory.Write1bBool(NoMoreCollisionTorqueAddress, value);
        }

        public static bool ForceProcessControl
        {
            get => Memory.Read1bBool(ForceProcessControlAddress);
            set => Memory.Write1bBool(ForceProcessControlAddress, value);
        }

        public static bool SecondShift
        {
            get => Memory.Read1bBool(SecondShiftAddress);
            set => Memory.Write1bBool(SecondShiftAddress, value);
        }

        public static bool IncludeCarTyres
        {
            get => Memory.Read1bBool(IncludeCarTyresAddress);
            set => Memory.Write1bBool(IncludeCarTyresAddress, value);
        }
        #endregion

        #region Sector helpers (inline in the plugin-sdk header)
        public static float GetSectorX(float f) => (f - WorldMinX) / SectorSizeX;
        public static float GetSectorY(float f) => (f - WorldMinY) / SectorSizeY;
        public static int GetSectorIndexX(float f) => (int)GetSectorX(f);
        public static int GetSectorIndexY(float f) => (int)GetSectorY(f);
        public static float GetWorldX(int x) => x * SectorSizeX + WorldMinX;
        public static float GetWorldY(int y) => y * SectorSizeY + WorldMinY;

        public static void AdvanceCurrentScanCode()
        {
            if (++CurrentScanCode == 0)
            {
                ClearScanCodes();
                CurrentScanCode = 1;
            }
        }
        #endregion

        #region Delegates
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VoidFn();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _IntVoidFn(int a);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _BoolVoidFn(bool b);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _PtrVoidFn(IntPtr p);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _F4VoidFn(float x1, float y1, float x2, float y2);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _F6VoidFn(float x1, float y1, float z1, float x2, float y2, float z2);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _PtrF8VoidFn(IntPtr list, float x1, float y1, float x2, float y2, float x3, float y3, float a5, float a6);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VecFloatVoidFn(ref CVector point, float radius);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VecFloatByteVoidFn(ref CVector point, float radius, byte bRemoveProjectilesAndShadows);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VecRadiusEntityVoidFn(ref CVector point, float radius, float visibleDistance, IntPtr entity, bool processVehicleBombTimer);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _F3RadiusEntityVoidFn(float x, float y, float z, float radius, IntPtr creator);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate float _FFFloatFn(float x, float y);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate float _FFFIPtrFloatFn(float x, float y, float z, IntPtr outResult);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _LoSFn(ref CVector origin, ref CVector target, bool buildings, bool vehicles, bool peds, bool objects, bool dummies, bool doSeeThroughCheck, bool doCameraIgnoreCheck);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _ProcessLoSFn(ref CVector origin, ref CVector target, ref CColPoint outColPoint, ref IntPtr outEntity,
            bool buildings, bool vehicles, bool peds, bool objects, bool dummies, bool doSeeThroughCheck, bool doCameraIgnoreCheck, bool doShootThroughCheck);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _ProcessVerticalLineFn(ref CVector origin, float targetZ, ref CColPoint outColPoint, ref IntPtr outEntity,
            bool buildings, bool vehicles, bool peds, bool objects, bool dummies, bool doSeeThroughCheck, IntPtr outCollPoly);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _IsWanderPathClearFn(ref CVector origin, ref CVector target, float arg2, int arg3);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _TestSphereWorldFn(CVector sphereCenter, float sphereRadius, IntPtr ignoreEntity, bool buildings, bool vehicles, bool peds, bool objects, bool dummies, bool doSeeThroughCheck);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _TestSphereListFn(IntPtr list, CVector sphereCenter, float sphereRadius, IntPtr ignoreEntity, bool doCameraIgnoreCheck);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _FindObjectsInRangeFn(ref CVector point, float radius, bool b2D, IntPtr outCount, short maxCount, IntPtr outEntities,
            bool buildings, bool vehicles, bool peds, bool objects, bool dummies);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _FindObjectsOfTypeInRangeFn(uint modelId, ref CVector point, float radius, bool b2D, IntPtr outCount, short maxCount, IntPtr outEntities,
            bool buildings, bool vehicles, bool peds, bool objects, bool dummies);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _FindMissionEntitiesCubeFn(ref CVector cornerA, ref CVector cornerB, IntPtr outCount, short maxCount, IntPtr outEntities,
            bool vehicles, bool peds, bool objects);
        #endregion

        #region Methods
        public static void Add(CEntity entity) => Memory.CallFunction<_PtrVoidFn>(0x4DB3F0)((IntPtr)entity.BaseAddress);
        public static void Remove(CEntity entity) => Memory.CallFunction<_PtrVoidFn>(0x4DB310)((IntPtr)entity.BaseAddress);
        public static void AddParticles() => Memory.CallFunction<_VoidFn>(0x4D4BB0)();
        public static void Process() => Memory.CallFunction<_VoidFn>(0x4D7500)();
        public static void Initialise() => Memory.CallFunction<_VoidFn>(0x4DB9A0)();
        public static void ShutDown() => Memory.CallFunction<_VoidFn>(0x4DB590)();
        public static void ClearForRestart() => Memory.CallFunction<_VoidFn>(0x4DB4A0)();
        public static void ClearScanCodes() => Memory.CallFunction<_VoidFn>(0x4D7460)();
        public static void RemoveFallenCars() => Memory.CallFunction<_VoidFn>(0x4D48A0)();
        public static void RemoveFallenPeds() => Memory.CallFunction<_VoidFn>(0x4D4A40)();
        public static void RepositionCertainDynamicObjects() => Memory.CallFunction<_VoidFn>(0x4D4850)();
        public static void StopAllLawEnforcersInTheirTracks() => Memory.CallFunction<_VoidFn>(0x4D25B0)();

        public static void CallOffChaseForArea(float x1, float y1, float x2, float y2) => Memory.CallFunction<_F4VoidFn>(0x4D3200)(x1, y1, x2, y2);
        public static void CallOffChaseForAreaSectorListPeds(IntPtr list, float x1, float y1, float x2, float y2, float a5, float a6, float a7, float a8) => Memory.CallFunction<_PtrF8VoidFn>(0x4D2DF0)(list, x1, y1, x2, y2, a5, a6, a7, a8);
        public static void CallOffChaseForAreaSectorListVehicles(IntPtr list, float x1, float y1, float x2, float y2, float a5, float a6, float a7, float a8) => Memory.CallFunction<_PtrF8VoidFn>(0x4D2F50)(list, x1, y1, x2, y2, a5, a6, a7, a8);

        public static void ClearCarsFromArea(float x1, float y1, float z1, float x2, float y2, float z2) => Memory.CallFunction<_F6VoidFn>(0x4D3700)(x1, y1, z1, x2, y2, z2);
        public static void ClearPedsFromArea(float x1, float y1, float z1, float x2, float y2, float z2) => Memory.CallFunction<_F6VoidFn>(0x4D35C0)(x1, y1, z1, x2, y2, z2);
        public static void ClearExcitingStuffFromArea(ref CVector point, float radius, byte bRemoveProjectilesAndShadows) => Memory.CallFunction<_VecFloatByteVoidFn>(0x4D38F0)(ref point, radius, bRemoveProjectilesAndShadows);
        public static void ExtinguishAllCarFiresInArea(ref CVector point, float radius) => Memory.CallFunction<_VecFloatVoidFn>(0x4D3480)(ref point, radius);

        public static float FindGroundZForCoord(float x, float y) => Memory.CallFunction<_FFFloatFn>(0x4D5540)(x, y);
        public static float FindGroundZFor3DCoord(float x, float y, float z, IntPtr outResult = default(IntPtr)) => Memory.CallFunction<_FFFIPtrFloatFn>(0x4D53A0)(x, y, z, outResult);
        public static float FindRoofZFor3DCoord(float x, float y, float z, IntPtr outResult = default(IntPtr)) => Memory.CallFunction<_FFFIPtrFloatFn>(0x4D51D0)(x, y, z, outResult);

        public static bool GetIsLineOfSightClear(ref CVector origin, ref CVector target, bool buildings, bool vehicles, bool peds, bool objects, bool dummies, bool doSeeThroughCheck, bool doCameraIgnoreCheck)
            => Memory.CallFunction<_LoSFn>(0x4DA560)(ref origin, ref target, buildings, vehicles, peds, objects, dummies, doSeeThroughCheck, doCameraIgnoreCheck);

        public static bool ProcessLineOfSight(ref CVector origin, ref CVector target, ref CColPoint outColPoint, ref IntPtr outEntity,
            bool buildings, bool vehicles, bool peds, bool objects, bool dummies, bool doSeeThroughCheck, bool doCameraIgnoreCheck, bool doShootThroughCheck)
            => Memory.CallFunction<_ProcessLoSFn>(0x4D92D0)(ref origin, ref target, ref outColPoint, ref outEntity, buildings, vehicles, peds, objects, dummies, doSeeThroughCheck, doCameraIgnoreCheck, doShootThroughCheck);

        /// <summary>
        /// Vertical world line from <paramref name="origin"/> to <paramref name="targetZ"/>
        /// (<c>CWorld::ProcessVerticalLine</c>, 0x4D8B00). The second native argument is the
        /// ending Z coordinate, not a length: the binary builds the second point as
        /// <c>(origin.x, origin.y, targetZ)</c> (game callers pass e.g. <c>1000</c> or
        /// <c>origin.z - 2</c>).
        /// </summary>
        public static bool ProcessVerticalLine(ref CVector origin, float targetZ, ref CColPoint outColPoint, ref IntPtr outEntity,
            bool buildings, bool vehicles, bool peds, bool objects, bool dummies, bool doSeeThroughCheck, IntPtr outCollPoly)
            => Memory.CallFunction<_ProcessVerticalLineFn>(0x4D8B00)(ref origin, targetZ, ref outColPoint, ref outEntity, buildings, vehicles, peds, objects, dummies, doSeeThroughCheck, outCollPoly);

        public static bool IsWanderPathClear(ref CVector origin, ref CVector target, float arg2, int arg3) => Memory.CallFunction<_IsWanderPathClearFn>(0x4D2620)(ref origin, ref target, arg2, arg3);

        public static CEntity TestSphereAgainstWorld(CVector sphereCenter, float sphereRadius, CEntity ignoreEntity, bool buildings, bool vehicles, bool peds, bool objects, bool dummies, bool doSeeThroughCheck)
        {
            IntPtr p = Memory.CallFunction<_TestSphereWorldFn>(0x4D3F40)(sphereCenter, sphereRadius, ignoreEntity != null ? (IntPtr)ignoreEntity.BaseAddress : IntPtr.Zero, buildings, vehicles, peds, objects, dummies, doSeeThroughCheck);
            return p == IntPtr.Zero ? null : new CEntity(p);
        }

        public static CEntity TestSphereAgainstSectorList(IntPtr list, CVector sphereCenter, float sphereRadius, CEntity ignoreEntity, bool doCameraIgnoreCheck)
        {
            IntPtr p = Memory.CallFunction<_TestSphereListFn>(0x4D3C40)(list, sphereCenter, sphereRadius, ignoreEntity != null ? (IntPtr)ignoreEntity.BaseAddress : IntPtr.Zero, doCameraIgnoreCheck);
            return p == IntPtr.Zero ? null : new CEntity(p);
        }

        /// <summary>Iterates world entities within a radius. <paramref name="outEntities"/> = CEntity* buffer, <paramref name="outCount"/> = short*.</summary>
        public static void FindObjectsInRange(ref CVector point, float radius, bool b2D, IntPtr outCount, short maxCount, IntPtr outEntities,
            bool buildings, bool vehicles, bool peds, bool objects, bool dummies)
            => Memory.CallFunction<_FindObjectsInRangeFn>(0x4D6B90)(ref point, radius, b2D, outCount, maxCount, outEntities, buildings, vehicles, peds, objects, dummies);

        public static void FindObjectsKindaColliding(ref CVector point, float radius, bool b2D, IntPtr outCount, short maxCount, IntPtr outEntities,
            bool buildings, bool vehicles, bool peds, bool objects, bool dummies)
            => Memory.CallFunction<_FindObjectsInRangeFn>(0x4D6370)(ref point, radius, b2D, outCount, maxCount, outEntities, buildings, vehicles, peds, objects, dummies);

        public static void FindObjectsOfTypeInRange(uint modelId, ref CVector point, float radius, bool b2D, IntPtr outCount, short maxCount, IntPtr outEntities,
            bool buildings, bool vehicles, bool peds, bool objects, bool dummies)
            => Memory.CallFunction<_FindObjectsOfTypeInRangeFn>(0x4D6770)(modelId, ref point, radius, b2D, outCount, maxCount, outEntities, buildings, vehicles, peds, objects, dummies);

        public static void FindMissionEntitiesIntersectingCube(ref CVector cornerA, ref CVector cornerB, IntPtr outCount, short maxCount, IntPtr outEntities,
            bool vehicles, bool peds, bool objects)
            => Memory.CallFunction<_FindMissionEntitiesCubeFn>(0x4D5800)(ref cornerA, ref cornerB, outCount, maxCount, outEntities, vehicles, peds, objects);

        public static void RemoveReferencesToDeletedObject(CEntity entity) => Memory.CallFunction<_PtrVoidFn>(0x4D5090)((IntPtr)entity.BaseAddress);
        public static void RepositionOneObject(CEntity entity) => Memory.CallFunction<_PtrVoidFn>(0x4D43A0)((IntPtr)entity.BaseAddress);

        public static void SetAllCarsCanBeDamaged(bool enable) => Memory.CallFunction<_BoolVoidFn>(0x4D3550)(enable);
        public static void SetCarsOnFire(float x, float y, float z, float radius, CEntity fireCreator) => Memory.CallFunction<_F3RadiusEntityVoidFn>(0x4D4C30)(x, y, z, radius, fireCreator != null ? (IntPtr)fireCreator.BaseAddress : IntPtr.Zero);
        public static void SetPedsChoking(float x, float y, float z, float radius, CEntity gasCreator) => Memory.CallFunction<_F3RadiusEntityVoidFn>(0x4D4D90)(x, y, z, radius, gasCreator != null ? (IntPtr)gasCreator.BaseAddress : IntPtr.Zero);
        public static void SetPedsOnFire(float x, float y, float z, float radius, CEntity fireCreator) => Memory.CallFunction<_F3RadiusEntityVoidFn>(0x4D4F30)(x, y, z, radius, fireCreator != null ? (IntPtr)fireCreator.BaseAddress : IntPtr.Zero);

        public static void TriggerExplosion(ref CVector point, float radius, float visibleDistance, CEntity entity, bool processVehicleBombTimer)
            => Memory.CallFunction<_VecRadiusEntityVoidFn>(0x4D82D0)(ref point, radius, visibleDistance, entity != null ? (IntPtr)entity.BaseAddress : IntPtr.Zero, processVehicleBombTimer);
        public static void UseDetonator(CEntity creator) => Memory.CallFunction<_PtrVoidFn>(0x4D42F0)(creator != null ? (IntPtr)creator.BaseAddress : IntPtr.Zero);
        #endregion
    }
}
