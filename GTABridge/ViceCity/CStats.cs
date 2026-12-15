using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CStats wrapper (Vice City 1.0 EN). Global stat counters and helpers.
    /// Globals and method addresses from plugin-sdk (plugin_vc/game_vc/CStats.cpp); all the
    /// functions are cdecl.
    /// </summary>
    public static class CStats
    {
        // ===== Array globals =====
        public const int FavoriteRadioStationListAddress = 0x862460; // float[10]
        public const int SonyCDsAddress = 0xA10B88;                  // bool[1]
        public const int LastMissionPassedNameAddress = 0x7E9D78;    // char[8]
        public const int BestPositionsAddress = 0xA0FD80;            // int[1]
        public const int HighestScoresAddress = 0x9B6E20;            // int[5]
        public const int FastestTimesAddress = 0x974B80;             // int[23]
        public const int PropertyOwnedAddress = 0xA10AFD;            // bool[15]
        public const int PedsKilledOfThisTypeAddress = 0x94DB64;     // int[23]

        // ===== Scalar globals =====
        private const int ShowChaseStatOnScreenAddr = 0x97F2C4;      // bool32
        private const int NoMoreHurricanesAddr = 0xA0FCAC;           // bool32
        private const int PamphletMissionPassedAddr = 0x97F348;      // bool32
        private const int SuburbanPassedAddr = 0x978A0C;             // bool32
        private const int CommercialPassedAddr = 0x9B489C;           // bool32
        private const int IndustrialPassedAddr = 0x9751F4;           // bool32
        private const int TotalLegitimateKillsAddr = 0x9B6AB0;
        private const int KillsSinceLastCheckpointAddr = 0x97F2E8;
        private const int CheatedCountAddr = 0x9B5F8C;
        private const int HighestChaseValueAddr = 0x978E0C;
        private const int PropertyDestroyedAddr = 0x975404;
        private const int AutoPaintingBudgetAddr = 0xA10298;
        private const int PropertyBudgetAddr = 0x9B48B0;
        private const int Longest2WheelDistAddr = 0x9B48D0;
        private const int LongestStoppieDistAddr = 0x9B5F44;
        private const int LongestWheelieDistAddr = 0x9786C0;
        private const int Longest2WheelAddr = 0xA0FCF8;
        private const int LongestStoppieAddr = 0x974B3C;
        private const int LongestWheelieAddr = 0x97530C;
        private const int BloodRingTimeAddr = 0xA0D2E0;
        private const int BloodRingKillsAddr = 0x9B6E54;
        private const int NumPropertyOwnedAddr = 0x978E08;
        private const int ShootingRankAddr = 0x974B08;
        private const int TopShootingRangeScoreAddr = 0xA0D8A4;
        private const int IceCreamSoldAddr = 0x975390;
        private const int GarbagePickupsAddr = 0x974C00;
        private const int PizzasDeliveredAddr = 0x978780;
        private const int AssassinationsAddr = 0xA10918;
        private const int MovieStuntsAddr = 0xA0FC8C;
        private const int StoresKnockedOffAddr = 0x97F898;
        private const int LoanSharksAddr = 0x974C28;
        private const int FashionBudgetAddr = 0xA0D068;
        private const int WeaponBudgetAddr = 0xA0FDCC;
        private const int SeagullsKilledAddr = 0x97869C;
        private const int TimesDrownedAddr = 0x9B48B4;
        private const int FlightTimeAddr = 0x97854C;
        private const int TotalNumberMissionsAddr = 0x974BF0;
        private const int TotalNumberKillFrenziesAddr = 0x974C0C;
        private const int NumberKillFrenziesPassedAddr = 0x974C08;
        private const int PhotosTakenAddr = 0x97F21C;
        private const int HighestLevelFireMissionAddr = 0x975310;
        private const int HighestLevelAmbulanceMissionAddr = 0x978DB8;
        private const int HighestLevelVigilanteMissionAddr = 0x94DD60;
        private const int FiresExtinguishedAddr = 0x9B6A84;
        private const int CriminalsCaughtAddr = 0x9787B4;
        private const int LivesSavedWithAmbulanceAddr = 0x9B5EA8;
        private const int DistanceTravelledByPlaneAddr = 0x9B6A78;
        private const int DistanceTravelledByHelicoptorAddr = 0x9B6A48;
        private const int DistanceTravelledByGolfCartAddr = 0x974C04;
        private const int DistanceTravelledByBoatAddr = 0xA0D384;
        private const int DistanceTravelledByBikeAddr = 0xA0D2D8;
        private const int DistanceTravelledByCarAddr = 0xA0FCFC;
        private const int DistanceTravelledOnFootAddr = 0xA0D9B4;
        private const int MoneyMadeWithTaxiAddr = 0xA0D9C8;
        private const int PassengersDroppedOffWithTaxiAddr = 0xA0D1DC;
        private const int MissionsPassedAddr = 0xA0D224;
        private const int MissionsGivenAddr = 0xA1023C;
        private const int TotalNumberOfUniqueJumpsAddr = 0x978530;
        private const int NumberOfUniqueJumpsFoundAddr = 0x974B48;
        private const int BestStuntJumpAddr = 0x974B30;
        private const int MaximumJumpSpinsAddr = 0x978D14;
        private const int MaximumJumpFlipsAddr = 0x9787DC;
        private const int MaximumJumpHeightAddr = 0xA0CFD8;
        private const int MaximumJumpDistanceAddr = 0x97F210;
        private const int SprayingsAddr = 0xA0FC94;
        private const int SafeHouseVisitsAddr = 0xA0D228;
        private const int DaysPassedAddr = 0x97F1F4;
        private const int TimesDiedAddr = 0x975320;
        private const int TimesArrestedAddr = 0x975330;
        private const int WantedStarsEvadedAddr = 0x9B5F30;
        private const int WantedStarsAttainedAddr = 0x9B5EB8;
        private const int HeadsPoppedAddr = 0x9B6E38;
        private const int BulletsThatHitAddr = 0x9B6CD4;
        private const int KgsOfExplosivesUsedAddr = 0x9787A8;
        private const int TotalProgressInGameAddr = 0x974B0C;
        private const int ProgressMadeAddr = 0x9B6CDC;
        private const int HelisDestroyedAddr = 0x9751F0;
        private const int RoundsFiredByPlayerAddr = 0x97532C;
        private const int TyresPoppedAddr = 0x94DB58;
        private const int BoatsExplodedAddr = 0x974B04;
        private const int CarsExplodedAddr = 0xA0D388;
        private const int PeopleKilledByOthersAddr = 0x9753AC;
        private const int PeopleKilledByPlayerAddr = 0x978794;

        // ===== Methods (VC 1.0 EN, cdecl) =====
        private const int RegisterFastestTimeAddr = 0x4CE3D1;
        private const int RegisterHighestScoreAddr = 0x4CE3B4;
        private const int RegisterBestPositionAddr = 0x4CE397;
        private const int InitAddr = 0x4CE3FB;
        private const int GetFavoriteRadioStationListAddr = 0x4CE38B;
        private const int AnotherLifeSavedWithAmbulanceAddr = 0x4CE384;
        private const int AnotherCriminalCaughtAddr = 0x4CE37D;
        private const int AnotherFireExtinguishedAddr = 0x4CE376;
        private const int RegisterLevelVigilanteMissionAddr = 0x4CE35F;
        private const int RegisterLevelAmbulanceMissionAddr = 0x4CE348;
        private const int RegisterLevelFireMissionAddr = 0x4CE331;
        private const int FindChaseStringAddr = 0x4CDBAE;
        private const int AnotherKillFrenzyPassedAddr = 0x4CDBA7;
        private const int SetTotalNumberKillFrenziesAddr = 0x4CDB9D;
        private const int SetTotalNumberMissionsAddr = 0x4CDB93;
        private const int MoneySpentOnWeaponsAddr = 0x4CDB82;
        private const int MoneySpentOnPropertyAddr = 0x4CDB71;
        private const int MoneySpentOnFashionAddr = 0x4CDB60;
        private const int NumOfStoresKnockedOffAddr = 0x4CDB4F;
        private const int NumOfAssassinationsAddr = 0x4CDB3E;
        private const int NumOfPizzasDeliveredAddr = 0x4CDB2D;
        private const int NumOfIceCreamSoldAddr = 0x4CDB1C;
        private const int AddPropertyAsOwnedAddr = 0x4CDB01;
        private const int AddNumBloodRingKillsAddr = 0x4CDAF6;
        private const int LongestTimeInBloodRingAddr = 0x4CDAE4;
        private const int CheckPointReachedSuccessfullyAddr = 0x4CDAD1;
        private const int CheckPointReachedUnsuccessfullyAddr = 0x4CDAC9;
        private const int FindCriminalRatingNumberAddr = 0x4CD97B;
        private const int FindCriminalRatingStringAddr = 0x4CDDC5;
        private const int GetPercentageProgressAddr = 0x4CD907;
        private const int BuildStatLineAddr = 0x4CAE8F;
        private const int SaveStatsAddr = 0x4CA9F7;
        private const int LoadStatsAddr = 0x4CA5BB;
        private const int ConstructStatLineAddr = 0x4CB085;

        // ===== Scalar properties =====
        public static bool ShowChaseStatOnScreen { get => Memory.Read4bBool(ShowChaseStatOnScreenAddr); set => Memory.Write4bBool(ShowChaseStatOnScreenAddr, value); }
        public static bool NoMoreHurricanes { get => Memory.Read4bBool(NoMoreHurricanesAddr); set => Memory.Write4bBool(NoMoreHurricanesAddr, value); }
        public static bool PamphletMissionPassed { get => Memory.Read4bBool(PamphletMissionPassedAddr); set => Memory.Write4bBool(PamphletMissionPassedAddr, value); }
        public static bool SuburbanPassed { get => Memory.Read4bBool(SuburbanPassedAddr); set => Memory.Write4bBool(SuburbanPassedAddr, value); }
        public static bool CommercialPassed { get => Memory.Read4bBool(CommercialPassedAddr); set => Memory.Write4bBool(CommercialPassedAddr, value); }
        public static bool IndustrialPassed { get => Memory.Read4bBool(IndustrialPassedAddr); set => Memory.Write4bBool(IndustrialPassedAddr, value); }

        public static int TotalLegitimateKills { get => Memory.ReadInt32(TotalLegitimateKillsAddr); set => Memory.WriteInt32(TotalLegitimateKillsAddr, value); }
        public static int KillsSinceLastCheckpoint { get => Memory.ReadInt32(KillsSinceLastCheckpointAddr); set => Memory.WriteInt32(KillsSinceLastCheckpointAddr, value); }
        public static int CheatedCount { get => Memory.ReadInt32(CheatedCountAddr); set => Memory.WriteInt32(CheatedCountAddr, value); }
        public static float HighestChaseValue { get => Memory.ReadFloat(HighestChaseValueAddr); set => Memory.WriteFloat(HighestChaseValueAddr, value); }
        public static int PropertyDestroyed { get => Memory.ReadInt32(PropertyDestroyedAddr); set => Memory.WriteInt32(PropertyDestroyedAddr, value); }
        public static float AutoPaintingBudget { get => Memory.ReadFloat(AutoPaintingBudgetAddr); set => Memory.WriteFloat(AutoPaintingBudgetAddr, value); }
        public static float PropertyBudget { get => Memory.ReadFloat(PropertyBudgetAddr); set => Memory.WriteFloat(PropertyBudgetAddr, value); }
        public static float Longest2WheelDist { get => Memory.ReadFloat(Longest2WheelDistAddr); set => Memory.WriteFloat(Longest2WheelDistAddr, value); }
        public static float LongestStoppieDist { get => Memory.ReadFloat(LongestStoppieDistAddr); set => Memory.WriteFloat(LongestStoppieDistAddr, value); }
        public static float LongestWheelieDist { get => Memory.ReadFloat(LongestWheelieDistAddr); set => Memory.WriteFloat(LongestWheelieDistAddr, value); }
        public static int Longest2Wheel { get => Memory.ReadInt32(Longest2WheelAddr); set => Memory.WriteInt32(Longest2WheelAddr, value); }
        public static int LongestStoppie { get => Memory.ReadInt32(LongestStoppieAddr); set => Memory.WriteInt32(LongestStoppieAddr, value); }
        public static int LongestWheelie { get => Memory.ReadInt32(LongestWheelieAddr); set => Memory.WriteInt32(LongestWheelieAddr, value); }
        public static int BloodRingTime { get => Memory.ReadInt32(BloodRingTimeAddr); set => Memory.WriteInt32(BloodRingTimeAddr, value); }
        public static int BloodRingKills { get => Memory.ReadInt32(BloodRingKillsAddr); set => Memory.WriteInt32(BloodRingKillsAddr, value); }
        public static int NumPropertyOwned { get => Memory.ReadInt32(NumPropertyOwnedAddr); set => Memory.WriteInt32(NumPropertyOwnedAddr, value); }
        public static float ShootingRank { get => Memory.ReadFloat(ShootingRankAddr); set => Memory.WriteFloat(ShootingRankAddr, value); }
        public static float TopShootingRangeScore { get => Memory.ReadFloat(TopShootingRangeScoreAddr); set => Memory.WriteFloat(TopShootingRangeScoreAddr, value); }
        public static float IceCreamSold { get => Memory.ReadFloat(IceCreamSoldAddr); set => Memory.WriteFloat(IceCreamSoldAddr, value); }
        public static float GarbagePickups { get => Memory.ReadFloat(GarbagePickupsAddr); set => Memory.WriteFloat(GarbagePickupsAddr, value); }
        public static float PizzasDelivered { get => Memory.ReadFloat(PizzasDeliveredAddr); set => Memory.WriteFloat(PizzasDeliveredAddr, value); }
        public static float Assassinations { get => Memory.ReadFloat(AssassinationsAddr); set => Memory.WriteFloat(AssassinationsAddr, value); }
        public static float MovieStunts { get => Memory.ReadFloat(MovieStuntsAddr); set => Memory.WriteFloat(MovieStuntsAddr, value); }
        public static float StoresKnockedOff { get => Memory.ReadFloat(StoresKnockedOffAddr); set => Memory.WriteFloat(StoresKnockedOffAddr, value); }
        public static float LoanSharks { get => Memory.ReadFloat(LoanSharksAddr); set => Memory.WriteFloat(LoanSharksAddr, value); }
        public static float FashionBudget { get => Memory.ReadFloat(FashionBudgetAddr); set => Memory.WriteFloat(FashionBudgetAddr, value); }
        public static float WeaponBudget { get => Memory.ReadFloat(WeaponBudgetAddr); set => Memory.WriteFloat(WeaponBudgetAddr, value); }
        public static int SeagullsKilled { get => Memory.ReadInt32(SeagullsKilledAddr); set => Memory.WriteInt32(SeagullsKilledAddr, value); }
        public static int TimesDrowned { get => Memory.ReadInt32(TimesDrownedAddr); set => Memory.WriteInt32(TimesDrownedAddr, value); }
        public static int FlightTime { get => Memory.ReadInt32(FlightTimeAddr); set => Memory.WriteInt32(FlightTimeAddr, value); }
        public static int TotalNumberMissions { get => Memory.ReadInt32(TotalNumberMissionsAddr); set => Memory.WriteInt32(TotalNumberMissionsAddr, value); }
        public static int TotalNumberKillFrenzies { get => Memory.ReadInt32(TotalNumberKillFrenziesAddr); set => Memory.WriteInt32(TotalNumberKillFrenziesAddr, value); }
        public static int NumberKillFrenziesPassed { get => Memory.ReadInt32(NumberKillFrenziesPassedAddr); set => Memory.WriteInt32(NumberKillFrenziesPassedAddr, value); }
        public static int PhotosTaken { get => Memory.ReadInt32(PhotosTakenAddr); set => Memory.WriteInt32(PhotosTakenAddr, value); }
        public static int HighestLevelFireMission { get => Memory.ReadInt32(HighestLevelFireMissionAddr); set => Memory.WriteInt32(HighestLevelFireMissionAddr, value); }
        public static int HighestLevelAmbulanceMission { get => Memory.ReadInt32(HighestLevelAmbulanceMissionAddr); set => Memory.WriteInt32(HighestLevelAmbulanceMissionAddr, value); }
        public static int HighestLevelVigilanteMission { get => Memory.ReadInt32(HighestLevelVigilanteMissionAddr); set => Memory.WriteInt32(HighestLevelVigilanteMissionAddr, value); }
        public static int FiresExtinguished { get => Memory.ReadInt32(FiresExtinguishedAddr); set => Memory.WriteInt32(FiresExtinguishedAddr, value); }
        public static int CriminalsCaught { get => Memory.ReadInt32(CriminalsCaughtAddr); set => Memory.WriteInt32(CriminalsCaughtAddr, value); }
        public static int LivesSavedWithAmbulance { get => Memory.ReadInt32(LivesSavedWithAmbulanceAddr); set => Memory.WriteInt32(LivesSavedWithAmbulanceAddr, value); }
        public static float DistanceTravelledByPlane { get => Memory.ReadFloat(DistanceTravelledByPlaneAddr); set => Memory.WriteFloat(DistanceTravelledByPlaneAddr, value); }
        public static float DistanceTravelledByHelicoptor { get => Memory.ReadFloat(DistanceTravelledByHelicoptorAddr); set => Memory.WriteFloat(DistanceTravelledByHelicoptorAddr, value); }
        public static float DistanceTravelledByGolfCart { get => Memory.ReadFloat(DistanceTravelledByGolfCartAddr); set => Memory.WriteFloat(DistanceTravelledByGolfCartAddr, value); }
        public static float DistanceTravelledByBoat { get => Memory.ReadFloat(DistanceTravelledByBoatAddr); set => Memory.WriteFloat(DistanceTravelledByBoatAddr, value); }
        public static float DistanceTravelledByBike { get => Memory.ReadFloat(DistanceTravelledByBikeAddr); set => Memory.WriteFloat(DistanceTravelledByBikeAddr, value); }
        public static float DistanceTravelledByCar { get => Memory.ReadFloat(DistanceTravelledByCarAddr); set => Memory.WriteFloat(DistanceTravelledByCarAddr, value); }
        public static float DistanceTravelledOnFoot { get => Memory.ReadFloat(DistanceTravelledOnFootAddr); set => Memory.WriteFloat(DistanceTravelledOnFootAddr, value); }
        public static int MoneyMadeWithTaxi { get => Memory.ReadInt32(MoneyMadeWithTaxiAddr); set => Memory.WriteInt32(MoneyMadeWithTaxiAddr, value); }
        public static int PassengersDroppedOffWithTaxi { get => Memory.ReadInt32(PassengersDroppedOffWithTaxiAddr); set => Memory.WriteInt32(PassengersDroppedOffWithTaxiAddr, value); }
        public static int MissionsPassed { get => Memory.ReadInt32(MissionsPassedAddr); set => Memory.WriteInt32(MissionsPassedAddr, value); }
        public static int MissionsGiven { get => Memory.ReadInt32(MissionsGivenAddr); set => Memory.WriteInt32(MissionsGivenAddr, value); }
        public static int TotalNumberOfUniqueJumps { get => Memory.ReadInt32(TotalNumberOfUniqueJumpsAddr); set => Memory.WriteInt32(TotalNumberOfUniqueJumpsAddr, value); }
        public static int NumberOfUniqueJumpsFound { get => Memory.ReadInt32(NumberOfUniqueJumpsFoundAddr); set => Memory.WriteInt32(NumberOfUniqueJumpsFoundAddr, value); }
        public static int BestStuntJump { get => Memory.ReadInt32(BestStuntJumpAddr); set => Memory.WriteInt32(BestStuntJumpAddr, value); }
        public static int MaximumJumpSpins { get => Memory.ReadInt32(MaximumJumpSpinsAddr); set => Memory.WriteInt32(MaximumJumpSpinsAddr, value); }
        public static int MaximumJumpFlips { get => Memory.ReadInt32(MaximumJumpFlipsAddr); set => Memory.WriteInt32(MaximumJumpFlipsAddr, value); }
        public static float MaximumJumpHeight { get => Memory.ReadFloat(MaximumJumpHeightAddr); set => Memory.WriteFloat(MaximumJumpHeightAddr, value); }
        public static float MaximumJumpDistance { get => Memory.ReadFloat(MaximumJumpDistanceAddr); set => Memory.WriteFloat(MaximumJumpDistanceAddr, value); }
        public static int Sprayings { get => Memory.ReadInt32(SprayingsAddr); set => Memory.WriteInt32(SprayingsAddr, value); }
        public static int SafeHouseVisits { get => Memory.ReadInt32(SafeHouseVisitsAddr); set => Memory.WriteInt32(SafeHouseVisitsAddr, value); }
        public static int DaysPassed { get => Memory.ReadInt32(DaysPassedAddr); set => Memory.WriteInt32(DaysPassedAddr, value); }
        public static int TimesDied { get => Memory.ReadInt32(TimesDiedAddr); set => Memory.WriteInt32(TimesDiedAddr, value); }
        public static int TimesArrested { get => Memory.ReadInt32(TimesArrestedAddr); set => Memory.WriteInt32(TimesArrestedAddr, value); }
        public static int WantedStarsEvaded { get => Memory.ReadInt32(WantedStarsEvadedAddr); set => Memory.WriteInt32(WantedStarsEvadedAddr, value); }
        public static int WantedStarsAttained { get => Memory.ReadInt32(WantedStarsAttainedAddr); set => Memory.WriteInt32(WantedStarsAttainedAddr, value); }
        public static int HeadsPopped { get => Memory.ReadInt32(HeadsPoppedAddr); set => Memory.WriteInt32(HeadsPoppedAddr, value); }
        public static int BulletsThatHit { get => Memory.ReadInt32(BulletsThatHitAddr); set => Memory.WriteInt32(BulletsThatHitAddr, value); }
        public static int KgsOfExplosivesUsed { get => Memory.ReadInt32(KgsOfExplosivesUsedAddr); set => Memory.WriteInt32(KgsOfExplosivesUsedAddr, value); }
        public static float TotalProgressInGame { get => Memory.ReadFloat(TotalProgressInGameAddr); set => Memory.WriteFloat(TotalProgressInGameAddr, value); }
        public static float ProgressMade { get => Memory.ReadFloat(ProgressMadeAddr); set => Memory.WriteFloat(ProgressMadeAddr, value); }
        public static int HelisDestroyed { get => Memory.ReadInt32(HelisDestroyedAddr); set => Memory.WriteInt32(HelisDestroyedAddr, value); }
        public static int RoundsFiredByPlayer { get => Memory.ReadInt32(RoundsFiredByPlayerAddr); set => Memory.WriteInt32(RoundsFiredByPlayerAddr, value); }
        public static int TyresPopped { get => Memory.ReadInt32(TyresPoppedAddr); set => Memory.WriteInt32(TyresPoppedAddr, value); }
        public static int BoatsExploded { get => Memory.ReadInt32(BoatsExplodedAddr); set => Memory.WriteInt32(BoatsExplodedAddr, value); }
        public static int CarsExploded { get => Memory.ReadInt32(CarsExplodedAddr); set => Memory.WriteInt32(CarsExplodedAddr, value); }
        public static int PeopleKilledByOthers { get => Memory.ReadInt32(PeopleKilledByOthersAddr); set => Memory.WriteInt32(PeopleKilledByOthersAddr, value); }
        public static int PeopleKilledByPlayer { get => Memory.ReadInt32(PeopleKilledByPlayerAddr); set => Memory.WriteInt32(PeopleKilledByPlayerAddr, value); }

        // ===== Array accessors =====
        public static float GetFavoriteRadioStation(int i) => Memory.ReadFloat(FavoriteRadioStationListAddress + i * 4);
        public static void SetFavoriteRadioStation(int i, float v) => Memory.WriteFloat(FavoriteRadioStationListAddress + i * 4, v);
        public static bool GetSonyCD(int i) => Memory.Read1bBool(SonyCDsAddress + i);
        public static void SetSonyCD(int i, bool v) => Memory.Write1bBool(SonyCDsAddress + i, v);
        public static int GetBestPosition(int i) => Memory.ReadInt32(BestPositionsAddress + i * 4);
        public static int GetHighestScore(int i) => Memory.ReadInt32(HighestScoresAddress + i * 4);
        public static int GetFastestTime(int i) => Memory.ReadInt32(FastestTimesAddress + i * 4);
        public static bool GetPropertyOwned(int i) => Memory.Read1bBool(PropertyOwnedAddress + i);
        public static void SetPropertyOwned(int i, bool v) => Memory.Write1bBool(PropertyOwnedAddress + i, v);
        public static int GetPedsKilledOfThisType(int i) => Memory.ReadInt32(PedsKilledOfThisTypeAddress + i * 4);
        public static void SetPedsKilledOfThisType(int i, int v) => Memory.WriteInt32(PedsKilledOfThisTypeAddress + i * 4, v);

        // ===== Native functions =====
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VoidFn();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VoidIntFn(int value);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VoidIntIntFn(int a, int b);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate float _FloatIntFn(int value);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _PtrFloatFn(float value);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int _IntFn();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _PtrFn();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate float _FloatFn();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _BuildStatLineFn(IntPtr line, IntPtr a2, int a3, IntPtr a4, int a5);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _SaveStatsFn(IntPtr buffer, IntPtr outSize);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _LoadStatsFn(IntPtr buffer, uint size);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int _IntIntFn(int value);

        private static _VoidIntIntFn _RegisterFastestTimeStorage;
        private static _VoidIntIntFn _RegisterFastestTime =>
            _RegisterFastestTimeStorage ?? (_RegisterFastestTimeStorage = Memory.CallFunction<_VoidIntIntFn>(RegisterFastestTimeAddr));
        private static _VoidIntIntFn _RegisterHighestScoreStorage;
        private static _VoidIntIntFn _RegisterHighestScore =>
            _RegisterHighestScoreStorage ?? (_RegisterHighestScoreStorage = Memory.CallFunction<_VoidIntIntFn>(RegisterHighestScoreAddr));
        private static _VoidIntIntFn _RegisterBestPositionStorage;
        private static _VoidIntIntFn _RegisterBestPosition =>
            _RegisterBestPositionStorage ?? (_RegisterBestPositionStorage = Memory.CallFunction<_VoidIntIntFn>(RegisterBestPositionAddr));
        private static _VoidFn _InitStorage;
        private static _VoidFn _Init =>
            _InitStorage ?? (_InitStorage = Memory.CallFunction<_VoidFn>(InitAddr));
        private static _FloatIntFn _GetFavoriteRadioStationListStorage;
        private static _FloatIntFn _GetFavoriteRadioStationList =>
            _GetFavoriteRadioStationListStorage ?? (_GetFavoriteRadioStationListStorage = Memory.CallFunction<_FloatIntFn>(GetFavoriteRadioStationListAddr));
        private static _VoidFn _AnotherLifeSavedWithAmbulanceStorage;
        private static _VoidFn _AnotherLifeSavedWithAmbulance =>
            _AnotherLifeSavedWithAmbulanceStorage ?? (_AnotherLifeSavedWithAmbulanceStorage = Memory.CallFunction<_VoidFn>(AnotherLifeSavedWithAmbulanceAddr));
        private static _VoidFn _AnotherCriminalCaughtStorage;
        private static _VoidFn _AnotherCriminalCaught =>
            _AnotherCriminalCaughtStorage ?? (_AnotherCriminalCaughtStorage = Memory.CallFunction<_VoidFn>(AnotherCriminalCaughtAddr));
        private static _VoidFn _AnotherFireExtinguishedStorage;
        private static _VoidFn _AnotherFireExtinguished =>
            _AnotherFireExtinguishedStorage ?? (_AnotherFireExtinguishedStorage = Memory.CallFunction<_VoidFn>(AnotherFireExtinguishedAddr));
        private static _VoidIntFn _RegisterLevelVigilanteMissionStorage;
        private static _VoidIntFn _RegisterLevelVigilanteMission =>
            _RegisterLevelVigilanteMissionStorage ?? (_RegisterLevelVigilanteMissionStorage = Memory.CallFunction<_VoidIntFn>(RegisterLevelVigilanteMissionAddr));
        private static _VoidIntFn _RegisterLevelAmbulanceMissionStorage;
        private static _VoidIntFn _RegisterLevelAmbulanceMission =>
            _RegisterLevelAmbulanceMissionStorage ?? (_RegisterLevelAmbulanceMissionStorage = Memory.CallFunction<_VoidIntFn>(RegisterLevelAmbulanceMissionAddr));
        private static _VoidIntFn _RegisterLevelFireMissionStorage;
        private static _VoidIntFn _RegisterLevelFireMission =>
            _RegisterLevelFireMissionStorage ?? (_RegisterLevelFireMissionStorage = Memory.CallFunction<_VoidIntFn>(RegisterLevelFireMissionAddr));
        private static _PtrFloatFn _FindChaseStringStorage;
        private static _PtrFloatFn _FindChaseString =>
            _FindChaseStringStorage ?? (_FindChaseStringStorage = Memory.CallFunction<_PtrFloatFn>(FindChaseStringAddr));
        private static _VoidFn _AnotherKillFrenzyPassedStorage;
        private static _VoidFn _AnotherKillFrenzyPassed =>
            _AnotherKillFrenzyPassedStorage ?? (_AnotherKillFrenzyPassedStorage = Memory.CallFunction<_VoidFn>(AnotherKillFrenzyPassedAddr));
        private static _VoidIntFn _SetTotalNumberKillFrenziesStorage;
        private static _VoidIntFn _SetTotalNumberKillFrenzies =>
            _SetTotalNumberKillFrenziesStorage ?? (_SetTotalNumberKillFrenziesStorage = Memory.CallFunction<_VoidIntFn>(SetTotalNumberKillFrenziesAddr));
        private static _VoidIntFn _SetTotalNumberMissionsStorage;
        private static _VoidIntFn _SetTotalNumberMissions =>
            _SetTotalNumberMissionsStorage ?? (_SetTotalNumberMissionsStorage = Memory.CallFunction<_VoidIntFn>(SetTotalNumberMissionsAddr));
        private static _VoidIntFn _MoneySpentOnWeaponsStorage;
        private static _VoidIntFn _MoneySpentOnWeapons =>
            _MoneySpentOnWeaponsStorage ?? (_MoneySpentOnWeaponsStorage = Memory.CallFunction<_VoidIntFn>(MoneySpentOnWeaponsAddr));
        private static _VoidIntFn _MoneySpentOnPropertyStorage;
        private static _VoidIntFn _MoneySpentOnProperty =>
            _MoneySpentOnPropertyStorage ?? (_MoneySpentOnPropertyStorage = Memory.CallFunction<_VoidIntFn>(MoneySpentOnPropertyAddr));
        private static _VoidIntFn _MoneySpentOnFashionStorage;
        private static _VoidIntFn _MoneySpentOnFashion =>
            _MoneySpentOnFashionStorage ?? (_MoneySpentOnFashionStorage = Memory.CallFunction<_VoidIntFn>(MoneySpentOnFashionAddr));
        private static _VoidIntFn _NumOfStoresKnockedOffStorage;
        private static _VoidIntFn _NumOfStoresKnockedOff =>
            _NumOfStoresKnockedOffStorage ?? (_NumOfStoresKnockedOffStorage = Memory.CallFunction<_VoidIntFn>(NumOfStoresKnockedOffAddr));
        private static _VoidIntFn _NumOfAssassinationsStorage;
        private static _VoidIntFn _NumOfAssassinations =>
            _NumOfAssassinationsStorage ?? (_NumOfAssassinationsStorage = Memory.CallFunction<_VoidIntFn>(NumOfAssassinationsAddr));
        private static _VoidIntFn _NumOfPizzasDeliveredStorage;
        private static _VoidIntFn _NumOfPizzasDelivered =>
            _NumOfPizzasDeliveredStorage ?? (_NumOfPizzasDeliveredStorage = Memory.CallFunction<_VoidIntFn>(NumOfPizzasDeliveredAddr));
        private static _VoidIntFn _NumOfIceCreamSoldStorage;
        private static _VoidIntFn _NumOfIceCreamSold =>
            _NumOfIceCreamSoldStorage ?? (_NumOfIceCreamSoldStorage = Memory.CallFunction<_VoidIntFn>(NumOfIceCreamSoldAddr));
        private static _VoidIntFn _AddPropertyAsOwnedStorage;
        private static _VoidIntFn _AddPropertyAsOwned =>
            _AddPropertyAsOwnedStorage ?? (_AddPropertyAsOwnedStorage = Memory.CallFunction<_VoidIntFn>(AddPropertyAsOwnedAddr));
        private static _VoidIntFn _AddNumBloodRingKillsStorage;
        private static _VoidIntFn _AddNumBloodRingKills =>
            _AddNumBloodRingKillsStorage ?? (_AddNumBloodRingKillsStorage = Memory.CallFunction<_VoidIntFn>(AddNumBloodRingKillsAddr));
        private static _VoidIntFn _LongestTimeInBloodRingStorage;
        private static _VoidIntFn _LongestTimeInBloodRing =>
            _LongestTimeInBloodRingStorage ?? (_LongestTimeInBloodRingStorage = Memory.CallFunction<_VoidIntFn>(LongestTimeInBloodRingAddr));
        private static _VoidFn _CheckPointReachedSuccessfullyStorage;
        private static _VoidFn _CheckPointReachedSuccessfully =>
            _CheckPointReachedSuccessfullyStorage ?? (_CheckPointReachedSuccessfullyStorage = Memory.CallFunction<_VoidFn>(CheckPointReachedSuccessfullyAddr));
        private static _VoidFn _CheckPointReachedUnsuccessfullyStorage;
        private static _VoidFn _CheckPointReachedUnsuccessfully =>
            _CheckPointReachedUnsuccessfullyStorage ?? (_CheckPointReachedUnsuccessfullyStorage = Memory.CallFunction<_VoidFn>(CheckPointReachedUnsuccessfullyAddr));
        private static _IntFn _FindCriminalRatingNumberStorage;
        private static _IntFn _FindCriminalRatingNumber =>
            _FindCriminalRatingNumberStorage ?? (_FindCriminalRatingNumberStorage = Memory.CallFunction<_IntFn>(FindCriminalRatingNumberAddr));
        private static _PtrFn _FindCriminalRatingStringStorage;
        private static _PtrFn _FindCriminalRatingString =>
            _FindCriminalRatingStringStorage ?? (_FindCriminalRatingStringStorage = Memory.CallFunction<_PtrFn>(FindCriminalRatingStringAddr));
        private static _FloatFn _GetPercentageProgressStorage;
        private static _FloatFn _GetPercentageProgress =>
            _GetPercentageProgressStorage ?? (_GetPercentageProgressStorage = Memory.CallFunction<_FloatFn>(GetPercentageProgressAddr));
        private static _BuildStatLineFn _BuildStatLineStorage;
        private static _BuildStatLineFn _BuildStatLine =>
            _BuildStatLineStorage ?? (_BuildStatLineStorage = Memory.CallFunction<_BuildStatLineFn>(BuildStatLineAddr));
        private static _SaveStatsFn _SaveStatsStorage;
        private static _SaveStatsFn _SaveStats =>
            _SaveStatsStorage ?? (_SaveStatsStorage = Memory.CallFunction<_SaveStatsFn>(SaveStatsAddr));
        private static _LoadStatsFn _LoadStatsStorage;
        private static _LoadStatsFn _LoadStats =>
            _LoadStatsStorage ?? (_LoadStatsStorage = Memory.CallFunction<_LoadStatsFn>(LoadStatsAddr));
        private static _IntIntFn _ConstructStatLineStorage;
        private static _IntIntFn _ConstructStatLine =>
            _ConstructStatLineStorage ?? (_ConstructStatLineStorage = Memory.CallFunction<_IntIntFn>(ConstructStatLineAddr));

        public static void RegisterFastestTime(int statID, int time) => _RegisterFastestTime(statID, time);
        public static void RegisterHighestScore(int statID, int score) => _RegisterHighestScore(statID, score);
        public static void RegisterBestPosition(int statID, int position) => _RegisterBestPosition(statID, position);
        public static void Init() => _Init();

        /// <summary>CStats::GetFavoriteRadioStationList (0x4CE38B).</summary>
        public static float CallGetFavoriteRadioStationList(int stationID) => _GetFavoriteRadioStationList(stationID);

        public static void AnotherLifeSavedWithAmbulance() => _AnotherLifeSavedWithAmbulance();
        public static void AnotherCriminalCaught() => _AnotherCriminalCaught();
        public static void AnotherFireExtinguished() => _AnotherFireExtinguished();
        public static void RegisterLevelVigilanteMission(int level) => _RegisterLevelVigilanteMission(level);
        public static void RegisterLevelAmbulanceMission(int level) => _RegisterLevelAmbulanceMission(level);
        public static void RegisterLevelFireMission(int level) => _RegisterLevelFireMission(level);

        /// <summary>CStats::FindChaseString (0x4CDBAE): GXT key for a chase value (raw pointer).</summary>
        public static IntPtr FindChaseStringPtr(float chaseValue) => _FindChaseString(chaseValue);

        public static void AnotherKillFrenzyPassed() => _AnotherKillFrenzyPassed();
        public static void SetTotalNumberKillFrenzies(int number) => _SetTotalNumberKillFrenzies(number);
        public static void SetTotalNumberMissions(int number) => _SetTotalNumberMissions(number);
        public static void MoneySpentOnWeapons(int moneySpent) => _MoneySpentOnWeapons(moneySpent);
        public static void MoneySpentOnProperty(int moneySpent) => _MoneySpentOnProperty(moneySpent);
        public static void MoneySpentOnFashion(int moneySpent) => _MoneySpentOnFashion(moneySpent);
        public static void NumOfStoresKnockedOff(int storesKnockedOff) => _NumOfStoresKnockedOff(storesKnockedOff);
        public static void NumOfAssassinations(int assassinations) => _NumOfAssassinations(assassinations);
        public static void NumOfPizzasDelivered(int pizzasDelivered) => _NumOfPizzasDelivered(pizzasDelivered);
        public static void NumOfIceCreamSold(int iceCreamSold) => _NumOfIceCreamSold(iceCreamSold);
        public static void AddPropertyAsOwned(int propertyID) => _AddPropertyAsOwned(propertyID);
        public static void AddNumBloodRingKills(int bloodringKills) => _AddNumBloodRingKills(bloodringKills);
        public static void LongestTimeInBloodRing(int bloodRingTime) => _LongestTimeInBloodRing(bloodRingTime);
        public static void CheckPointReachedSuccessfully() => _CheckPointReachedSuccessfully();
        public static void CheckPointReachedUnsuccessfully() => _CheckPointReachedUnsuccessfully();
        public static int FindCriminalRatingNumber() => _FindCriminalRatingNumber();

        /// <summary>CStats::FindCriminalRatingString (0x4CDDC5): raw pointer to a GXT key.</summary>
        public static IntPtr FindCriminalRatingStringPtr() => _FindCriminalRatingString();

        public static float GetPercentageProgress() => _GetPercentageProgress();
        public static void BuildStatLine(IntPtr line, IntPtr a2, int a3, IntPtr a4, int a5) => _BuildStatLine(line, a2, a3, a4, a5);
        public static void SaveStats(IntPtr buffer, IntPtr outSize) => _SaveStats(buffer, outSize);
        public static void LoadStats(IntPtr buffer, uint size) => _LoadStats(buffer, size);
        public static int ConstructStatLine(int a1) => _ConstructStatLine(a1);

        /// <summary>Reads a null-terminated ANSI string from native memory (max 128 chars).</summary>
        public static string ReadAnsiString(IntPtr pointer)
        {
            if (pointer == IntPtr.Zero) return null;
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < 128; i++)
            {
                byte b = Memory.ReadByte(pointer.ToInt32() + i);
                if (b == 0) break;
                sb.Append((char)b);
            }
            return sb.ToString();
        }
    }
}
