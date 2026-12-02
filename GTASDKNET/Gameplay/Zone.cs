using System;
using GTASDK.ViceCity;

namespace GTASDK.Gameplay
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
    /// <see cref="SetCarInfo"/>, <see cref="SetPedInfo"/>, <see cref="SetCivilianCarInfo"/> and
    /// <see cref="SetGroup"/> change the game's global zone tables. They are the Sanny commands,
    /// not a temporary per-script override.
    /// </para>
    /// </summary>
    public static class Zone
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

        /// <summary>True while the player is inside the named zone (<c>IS_PLAYER_IN_ZONE</c>).</summary>
        public static bool IsPlayerIn(string zoneKey)
        {
            ScriptString key = Key(zoneKey);
            GameplayRuntime.EnsureGameThread();
            return ScriptCall.Condition(ScriptCommands.IS_PLAYER_IN_ZONE,
                Player.Local.Index, key);
        }

        /// <summary>True while the ped is inside the named zone (<c>IS_CHAR_IN_ZONE</c>).</summary>
        public static bool IsPedIn(Ped ped, string zoneKey)
        {
            if (!ped.Exists || ped.Handle < 0)
                return false;

            ScriptString key = Key(zoneKey);
            GameplayRuntime.EnsureGameThread();
            return ScriptCall.Condition(ScriptCommands.IS_CHAR_IN_ZONE, ped.Handle, key);
        }

        /// <summary>A random pedestrian already spawned in the zone.</summary>
        public static Ped GetRandomChar(string zoneKey, bool civilian = true, bool gang = true,
            bool criminalOrProstitute = true)
        {
            ScriptString key = Key(zoneKey);
            GameplayRuntime.EnsureGameThread();
            int[] locals = ScriptCall.Run(ScriptCommands.GET_RANDOM_CHAR_IN_ZONE,
                key, civilian, gang, criminalOrProstitute, new LocalVar(0));

            Ped ped = Ped.FromHandle(ScriptCall.IntAt(locals, 0));
            MissionScope.Track(ped);
            return ped;
        }

        /// <summary>
        /// Sets the cars, gang and cop density a zone uses to spawn traffic
        /// (<c>SET_ZONE_CAR_INFO</c>).
        /// </summary>
        public static void SetCarInfo(string zoneKey, DayOrNight dayOrNight, int density,
            int cuban, int haitian, int street, int diaz, int security, int biker, int player,
            int golfer, int gang9, int cop)
        {
            ScriptString key = Key(zoneKey);
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.SET_ZONE_CAR_INFO, key, (int)dayOrNight,
                density, cuban, haitian, street, diaz, security, biker, player, golfer, gang9,
                cop);
        }

        /// <summary>
        /// Sets the pedestrians, gang members and cops a zone uses to spawn peds
        /// (<c>SET_ZONE_PED_INFO</c>).
        /// </summary>
        public static void SetPedInfo(string zoneKey, DayOrNight dayOrNight, int density,
            int cuban, int haitian, int street, int diaz, int security, int biker, int player,
            int golfer, int gang9, int cop)
        {
            ScriptString key = Key(zoneKey);
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.SET_ZONE_PED_INFO, key, (int)dayOrNight,
                density, cuban, haitian, street, diaz, security, biker, player, golfer, gang9,
                cop);
        }

        /// <summary>Sets the civilian car/boat class mix used by a zone.</summary>
        public static void SetCivilianCarInfo(string zoneKey, DayOrNight dayOrNight, int normal,
            int poor, int rich, int executive, int worker, int big, int taxi, int moped,
            int motorbike, int leisureBoat, int workerBoat)
        {
            ScriptString key = Key(zoneKey);
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.SET_ZONE_CIVILIAN_CAR_INFO, key,
                (int)dayOrNight, normal, poor, rich, executive, worker, big, taxi, moped,
                motorbike, leisureBoat, workerBoat);
        }

        /// <summary>Assigns a pedestrian group from <c>pedgrp.dat</c> to a zone.</summary>
        public static void SetGroup(string zoneKey, DayOrNight dayOrNight, int pedGroup)
        {
            ScriptString key = Key(zoneKey);
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.SET_ZONE_GROUP, key, (int)dayOrNight, pedGroup);
        }

        /// <summary>
        /// Wraps a GXT zone key as the 8-byte SCM string the opcodes expect. SCM strings are
        /// 7 characters plus the null terminator, so a longer key would be silently truncated.
        /// </summary>
        private static ScriptString Key(string zoneKey)
        {
            if (string.IsNullOrEmpty(zoneKey))
                throw new GameplayException("Zone: la clave de zona está vacía.\n" +
                    "        Usa una clave GXT de 7 caracteres como \"STREET3\" o \"BEACH\".");
            if (zoneKey.Length > 7)
                throw new GameplayException("Zone: la clave '" + zoneKey + "' tiene " +
                    zoneKey.Length + " caracteres y el máximo es 7.\n" +
                    "        Usa la clave GXT corta (\"STREET3\", \"BEACH\", ...).");

            return new ScriptString(zoneKey);
        }
    }
}
