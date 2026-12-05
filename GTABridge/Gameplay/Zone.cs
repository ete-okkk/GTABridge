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

        internal ZoneInfo(string name, eLevelName level, int carDensity, int pedDensity)
        {
            Name = name;
            Level = level;
            CarDensity = carDensity;
            PedDensity = pedDensity;
            _bound = true;
        }

        public bool IsValid
        {
            get { return _bound; }
        }

        public override string ToString()
        {
            return _bound
                ? "ZoneInfo('" + Name + "', " + Level + ", coches " + CarDensity + ", peds " +
                    PedDensity + ")"
                : "ZoneInfo(invalid)";
        }
    }

    /// <summary>
    /// Map-zone queries and density commands (Sanny's <c>Zone</c> class), plus a convenience
    /// snapshot for the current position.
    ///
    /// <code>
    /// ZoneInfo zone = Zone.At(Player.Local.Position);
    /// Text.Print("Estás en " + zone.Name, 3000);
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

            CVector point = position;
            CZone zone = CTheZones.FindInformationZoneForPosition(ref point);
            if (zone == null || !Memory.IsReadable(zone.BaseAddress, (int)CZone._Size))
                return default(ZoneInfo);

            // The native table keeps two CZoneInfo slots per zone; the same day/night switch the
            // game uses for traffic density decides which one applies (see Zones.cpp).
            bool day = CClock.GetIsTimeInRange(8, 19);
            int infoIndex = day ? zone.ZoneInfoDay : zone.ZoneInfoNight;

            int carDensity = 0;
            int pedDensity = 0;
            if (infoIndex < CTheZones.TotalNumberOfInfoZones * 2)
            {
                CZoneInfo info = CTheZones.GetZoneInfoByIndex(infoIndex);
                if (info != null && Memory.IsReadable(info.BaseAddress, CTheZones.ZoneInfoSize))
                {
                    carDensity = info.CarDensity;
                    pedDensity = info.PedDensity;
                }
            }

            return new ZoneInfo(zone.Name, CTheZones.GetLevelFromPosition(ref point),
                carDensity, pedDensity);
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
                throw new GameplayException("Zone: la etiqueta de navegación está vacía.\n" +
                    "        Usa NavZoneKey.Beach1, NavZoneKey.Docks, ...");

            if (navZoneKey.Length > 7)
                throw new GameplayException("Zone: la etiqueta '" + navZoneKey + "' tiene " +
                    navZoneKey.Length + " caracteres y el máximo es 7.\n" +
                    "        Usa la etiqueta corta de navig.zon (\"BEACH1\", \"DTOWN\", ...).");

            if (!NavZoneKey.KnownKeys.Contains(navZoneKey))
                throw new GameplayException("Zone: '" + navZoneKey + "' no es una zona de " +
                    "navegación de navig.zon.\n" +
                    "        Las válidas son: " +
                    string.Join(", ", NavZoneKey.KnownKeys.OrderBy(k => k, StringComparer.Ordinal)) +
                    ".\n        ZoneKey (info.zon) no vale para los opcodes de zona: el juego " +
                    "no encuentra la etiqueta y acaba en una AV.");

            return new ScriptString(navZoneKey);
        }
    }
}
