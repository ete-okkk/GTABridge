using System;
using System.Linq;
using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    /// <summary>Day or night slot used by the zone-density commands.</summary>
    public enum DayOrNight
    {
        Night = 0,
        Day = 1
    }

    /// <summary>
    /// Read-only snapshot of the information zone under a world position. It is a value, not a
    /// live pointer: take a new snapshot with <see cref="Zone.At"/> when the player moves.
    /// </summary>
    public readonly struct ZoneInfo
    {
        private readonly bool _bound;

        /// <summary>Zone label from the <c>.zon</c>/<c>.ide</c> data (for example <c>MIAMIDOW</c>).</summary>
        public readonly string Name;

        /// <summary>Island level of the position.</summary>
        public readonly eLevelName Level;

        /// <summary>
        /// Car density configured for the zone at the current time of day (the native table keeps
        /// a day slot and a night slot).
        /// </summary>
        public readonly int CarDensity;

        /// <summary>Ped density configured for the zone at the current time of day.</summary>
        public readonly int PedDensity;

        /// <summary>
        /// Ped-group table the zone uses (<c>CZoneInfo::m_nPedGroup</c>, 0x42). It selects the
        /// <c>pedgrp.dat</c> line that decides which skins spawn; 0 means the zone does not name
        /// one and the game falls back to the default group.
        /// </summary>
        public readonly int PedGroup;

        internal ZoneInfo(string name, eLevelName level, int carDensity, int pedDensity,
            int pedGroup)
        {
            Name = name;
            Level = level;
            CarDensity = carDensity;
            PedDensity = pedDensity;
            PedGroup = pedGroup;
            _bound = true;
        }

        public bool IsValid
        {
            get { return _bound; }
        }

        public override string ToString()
        {
            return _bound
                ? "ZoneInfo('" + Name + "', " + Level + ", cars " + CarDensity + ", peds " +
                    PedDensity + ", group " + PedGroup + ")"
                : "ZoneInfo(invalid)";
        }
    }

    /// <summary>
    /// Map-zone queries and density commands (Sanny's <c>Zone</c> class), plus a convenience
    /// snapshot for the current position.
    ///
    /// <code>
    /// ZoneInfo zone = Zone.At(Player.Local.Position);
    /// Text.Print("You are in " + zone.Name, 3000);
    /// </code>
    ///
    /// <para>
    /// <see cref="At"/> reads the <b>information</b> zones (<c>info.zon</c>, the detailed ones)
    /// and returns a <see cref="ZoneInfo"/>. Everything that takes a zone label
    /// (<see cref="IsPlayerIn(string)"/>, <see cref="IsPedIn"/>, <see cref="SetCarInfo"/>,
    /// <see cref="SetPedInfo"/>, <see cref="SetCivilianCarInfo"/>, <see cref="SetGroup"/> and
    /// <see cref="GetRandomChar"/>) runs a Sanny opcode that searches the <b>navigation</b> zones
    /// of <c>navig.zon</c> and compares the label byte by byte. That is why those overloads take
    /// <see cref="NavZoneKey"/>, not <see cref="ZoneKey"/>: passing an <c>info.zon</c> key to
    /// <c>IS_PLAYER_IN_ZONE</c> crashes the game (0xC0000005, see the
    /// <see cref="NavZoneKey"/> remarks).
    /// </para>
    ///
    /// <para>
    /// <see cref="SetCarInfo"/>, <see cref="SetPedInfo"/>, <see cref="SetCivilianCarInfo"/> and
    /// <see cref="SetGroup"/> change the game's global zone tables. They are the Sanny commands,
    /// not a temporary per-script override.
    /// </para>
    /// </summary>
    public static partial class Zone
    {
        /// <summary>Information zone and island level at a world position.</summary>
        public static ZoneInfo At(CVector position)
        {
            GameplayRuntime.EnsureGameThread();

            CZone zone;
            CZoneInfo info;
            eLevelName level;
            if (!TryGetZoneInfo(position, out zone, out info, out level))
                return default(ZoneInfo);

            return new ZoneInfo(zone.Name, level,
                info == null ? 0 : info.CarDensity,
                info == null ? 0 : info.PedDensity,
                info == null ? 0 : info.PedGroup);
        }

        /// <summary>
        /// Ped-group table of the information zone at a position (the same value as
        /// <see cref="ZoneInfo.PedGroup"/>, without building the snapshot), or 0 when there is no
        /// zone there.
        /// </summary>
        public static int PedGroupAt(CVector position)
        {
            GameplayRuntime.EnsureGameThread();

            CZone zone;
            CZoneInfo info;
            eLevelName level;
            return TryGetZoneInfo(position, out zone, out info, out level) && info != null
                ? info.PedGroup
                : 0;
        }

        /// <summary>
        /// Resolves the information zone and its day/night <c>CZoneInfo</c> slot. The native
        /// table keeps two slots per zone; the same day/night switch the game uses for traffic
        /// density decides which one applies (see Zones.cpp). <paramref name="info"/> is
        /// <c>null</c> when the slot is out of range or unreadable.
        /// </summary>
        private static bool TryGetZoneInfo(CVector position, out CZone zone, out CZoneInfo info,
            out eLevelName level)
        {
            CVector point = position;
            zone = CTheZones.FindInformationZoneForPosition(ref point);
            info = null;
            level = eLevelName.LEVEL_GENERIC;

            if (zone == null || !Memory.IsReadable(zone.BaseAddress, (int)CZone._Size))
                return false;

            bool day = CClock.GetIsTimeInRange(8, 19);
            int infoIndex = day ? zone.ZoneInfoDay : zone.ZoneInfoNight;
            if (infoIndex < CTheZones.TotalNumberOfInfoZones * 2)
            {
                info = CTheZones.GetZoneInfoByIndex(infoIndex);
                if (info != null && !Memory.IsReadable(info.BaseAddress, CTheZones.ZoneInfoSize))
                    info = null;
            }

            level = CTheZones.GetLevelFromPosition(ref point);
            return true;
        }

        /// <summary>Name of the information zone at a position, or an empty string.</summary>
        public static string NameAt(CVector position)
        {
            ZoneInfo zone = At(position);
            return zone.IsValid ? zone.Name : string.Empty;
        }

        /// <summary>Island level at a position.</summary>
        public static eLevelName LevelAt(CVector position)
        {
            ZoneInfo zone = At(position);
            return zone.IsValid ? zone.Level : eLevelName.LEVEL_GENERIC;
        }

        /// <summary>
        /// True while the player is inside the navigation zone (<c>IS_PLAYER_IN_ZONE</c>).
        /// The label must be one of the <c>navig.zon</c> keys; an unknown one throws instead of
        /// reaching the game, which would dereference a bogus pointer and crash.
        /// </summary>
        public static bool IsPlayerIn(string navZoneKey)
        {
            ScriptString key = Key(navZoneKey);
            GameplayRuntime.EnsureGameThread();
            return ScriptCall.Condition(ScriptCommands.IS_PLAYER_IN_ZONE,
                Player.Local.Index, key);
        }

        /// <summary>True while the player is inside the typed navigation zone.</summary>
        public static bool IsPlayerIn(NavZoneKey navZoneKey)
        {
            return IsPlayerIn(navZoneKey.Key);
        }

        /// <summary>True while the ped is inside the navigation zone (<c>IS_CHAR_IN_ZONE</c>).</summary>
        public static bool IsPedIn(Ped ped, string navZoneKey)
        {
            if (!ped.Exists || ped.Handle < 0)
                return false;

            ScriptString key = Key(navZoneKey);
            GameplayRuntime.EnsureGameThread();
            return ScriptCall.Condition(ScriptCommands.IS_CHAR_IN_ZONE, ped.Handle, key);
        }

        /// <summary>True while the ped is inside the typed navigation zone.</summary>
        public static bool IsPedIn(Ped ped, NavZoneKey navZoneKey)
        {
            return IsPedIn(ped, navZoneKey.Key);
        }

        /// <summary>A random pedestrian already spawned in the navigation zone.</summary>
        public static Ped GetRandomChar(string navZoneKey, bool civilian = true, bool gang = true,
            bool criminalOrProstitute = true)
        {
            ScriptString key = Key(navZoneKey);
            GameplayRuntime.EnsureGameThread();
            int[] locals = ScriptCall.Run(ScriptCommands.GET_RANDOM_CHAR_IN_ZONE,
                key, civilian, gang, criminalOrProstitute, new LocalVar(0));

            Ped ped = Ped.FromHandle(ScriptCall.IntAt(locals, 0));
            MissionScope.Track(ped);
            return ped;
        }

        /// <summary>A random pedestrian already spawned in the typed navigation zone.</summary>
        public static Ped GetRandomChar(NavZoneKey navZoneKey, bool civilian = true, bool gang = true,
            bool criminalOrProstitute = true)
        {
            return GetRandomChar(navZoneKey.Key, civilian, gang, criminalOrProstitute);
        }

        /// <summary>
        /// Sets the cars, gang and cop density a zone uses to spawn traffic
        /// (<c>SET_ZONE_CAR_INFO</c>).
        /// </summary>
        public static void SetCarInfo(string navZoneKey, DayOrNight dayOrNight, int density,
            int cuban, int haitian, int street, int diaz, int security, int biker, int player,
            int golfer, int gang9, int cop)
        {
            ScriptString key = Key(navZoneKey);
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.SET_ZONE_CAR_INFO, key, (int)dayOrNight,
                density, cuban, haitian, street, diaz, security, biker, player, golfer, gang9,
                cop);
        }

        /// <summary>Typed overload of <see cref="SetCarInfo(string, DayOrNight, int, int, int, int, int, int, int, int, int, int, int)"/>.</summary>
        public static void SetCarInfo(NavZoneKey navZoneKey, DayOrNight dayOrNight, int density,
            int cuban, int haitian, int street, int diaz, int security, int biker, int player,
            int golfer, int gang9, int cop)
        {
            SetCarInfo(navZoneKey.Key, dayOrNight, density, cuban, haitian, street, diaz, security,
                biker, player, golfer, gang9, cop);
        }

        /// <summary>
        /// Sets the pedestrians, gang members and cops a zone uses to spawn peds
        /// (<c>SET_ZONE_PED_INFO</c>).
        /// </summary>
        public static void SetPedInfo(string navZoneKey, DayOrNight dayOrNight, int density,
            int cuban, int haitian, int street, int diaz, int security, int biker, int player,
            int golfer, int gang9, int cop)
        {
            ScriptString key = Key(navZoneKey);
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.SET_ZONE_PED_INFO, key, (int)dayOrNight,
                density, cuban, haitian, street, diaz, security, biker, player, golfer, gang9,
                cop);
        }

        /// <summary>Typed overload of <see cref="SetPedInfo(string, DayOrNight, int, int, int, int, int, int, int, int, int, int, int)"/>.</summary>
        public static void SetPedInfo(NavZoneKey navZoneKey, DayOrNight dayOrNight, int density,
            int cuban, int haitian, int street, int diaz, int security, int biker, int player,
            int golfer, int gang9, int cop)
        {
            SetPedInfo(navZoneKey.Key, dayOrNight, density, cuban, haitian, street, diaz, security,
                biker, player, golfer, gang9, cop);
        }

        /// <summary>Sets the civilian car/boat class mix used by a zone.</summary>
        public static void SetCivilianCarInfo(string navZoneKey, DayOrNight dayOrNight, int normal,
            int poor, int rich, int executive, int worker, int big, int taxi, int moped,
            int motorbike, int leisureBoat, int workerBoat)
        {
            ScriptString key = Key(navZoneKey);
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.SET_ZONE_CIVILIAN_CAR_INFO, key,
                (int)dayOrNight, normal, poor, rich, executive, worker, big, taxi, moped,
                motorbike, leisureBoat, workerBoat);
        }

        /// <summary>Assigns a pedestrian group from <c>pedgrp.dat</c> to a zone.</summary>
        public static void SetGroup(string navZoneKey, DayOrNight dayOrNight, int pedGroup)
        {
            ScriptString key = Key(navZoneKey);
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.SET_ZONE_GROUP, key, (int)dayOrNight, pedGroup);
        }

        /// <summary>Typed overload of <see cref="SetGroup(string, DayOrNight, int)"/>.</summary>
        public static void SetGroup(NavZoneKey navZoneKey, DayOrNight dayOrNight, int pedGroup)
        {
            SetGroup(navZoneKey.Key, dayOrNight, pedGroup);
        }

        /// <summary>
        /// Wraps a navigation zone label as the 8-byte SCM string the opcodes expect, after
        /// checking it against <c>navig.zon</c>. SCM strings are 7 characters plus the null
        /// terminator, and the game compares all 8 bytes byte by byte.
        /// </summary>
        private static ScriptString Key(string navZoneKey)
        {
            if (string.IsNullOrEmpty(navZoneKey))
                throw new GameplayException("Zone: the navigation label is empty.\n" +
                    "        Use NavZoneKey.Beach1, NavZoneKey.Docks, ...");

            if (navZoneKey.Length > 7)
                throw new GameplayException("Zone: label '" + navZoneKey + "' is " +
                    navZoneKey.Length + " characters long and the maximum is 7.\n" +
                    "        Use the short navig.zon label (\"BEACH1\", \"DTOWN\", ...).");

            if (!NavZoneKey.KnownKeys.Contains(navZoneKey))
                throw new GameplayException("Zone: '" + navZoneKey + "' is not a " +
                    "navig.zon navigation zone.\n" +
                    "        The valid ones are: " +
                    string.Join(", ", NavZoneKey.KnownKeys.OrderBy(k => k, StringComparer.Ordinal)) +
                    ".\n        ZoneKey (info.zon) does not work with the zone opcodes: the game " +
                    "does not find the label and ends in an AV.");

            return new ScriptString(navZoneKey);
        }
    }
}
