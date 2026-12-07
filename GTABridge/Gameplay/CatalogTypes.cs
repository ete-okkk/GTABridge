using System;
using System.Collections.Generic;
using System.Linq;
using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// Key of an information zone from <c>data/info.zon</c> (7 characters max). It is a value,
    /// not an <c>int</c>, so <see cref="Zone.At"/> cannot receive a typo. The zone opcodes do
    /// <b>not</b> take it: they search <c>navig.zon</c> (see <see cref="NavZoneKey"/>).
    /// </summary>
    public readonly partial struct ZoneKey : IEquatable<ZoneKey>
    {
        /// <summary>Key exactly as it appears in <c>info.zon</c>.</summary>
        public readonly string Key;

        internal ZoneKey(string key)
        {
            Key = key;
        }

        /// <summary>True when the key is non-empty and fits the 7-character SCM limit.</summary>
        public bool IsValid
        {
            get { return !string.IsNullOrEmpty(Key) && Key.Length <= 7; }
        }

        /// <summary>Resolves and validates a zone key, with a suggestion on a typo.</summary>
        public static ZoneKey Find(string key)
        {
            if (string.IsNullOrEmpty(key))
                throw new GameplayException("ZoneKey: the key is empty.\n" +
                    "        Use ZoneKey.Street3 or ZoneKey.Beach1.");

            key = key.Trim();
            if (key.Length > 7)
                throw new GameplayException("ZoneKey: '" + key + "' is " + key.Length +
                    " characters long and the maximum is 7.\n" +
                    "        Use the short info.zon key (\"STREET3\", \"BEACH1\", ...).");

            if (!KnownKeys.Contains(key))
                throw new GameplayException("ZoneKey: zone '" + key + "' does not exist.\n" +
                    Suggestions.Remedy(key, KnownKeys));

            string canonical = KnownKeys.FirstOrDefault(k =>
                string.Equals(k, key, StringComparison.OrdinalIgnoreCase));
            return new ZoneKey(canonical ?? key);
        }

        /// <summary>Converts the key to the 8-byte SCM string the opcode expects.</summary>
        public ScriptString ToScriptString()
        {
            if (!IsValid)
                throw new GameplayException("ZoneKey: invalid key '" + Key + "'.");
            return new ScriptString(Key);
        }

        public static implicit operator string(ZoneKey key) => key.Key;

        public bool Equals(ZoneKey other) =>
            string.Equals(Key, other.Key, StringComparison.OrdinalIgnoreCase);

        public override bool Equals(object obj) => obj is ZoneKey other && Equals(other);

        public override int GetHashCode() =>
            Key == null ? 0 : StringComparer.OrdinalIgnoreCase.GetHashCode(Key);

        public static bool operator ==(ZoneKey a, ZoneKey b) => a.Equals(b);
        public static bool operator !=(ZoneKey a, ZoneKey b) => !a.Equals(b);
        public override string ToString() => Key ?? string.Empty;
    }

    /// <summary>
    /// Label of a navigation zone from <c>data/navig.zon</c> (7 characters max). This is what
    /// the zone opcodes take: <c>IS_PLAYER_IN_ZONE</c>, <c>IS_CHAR_IN_ZONE</c>,
    /// <c>SET_ZONE_*</c> and <c>GET_RANDOM_CHAR_IN_ZONE</c> search the navigation table, not
    /// <c>info.zon</c>. The game compares the 8 raw bytes of the label, so <c>BEACH1</c> and
    /// <c>beach1</c> are different keys and the comparison is case-sensitive.
    ///
    /// <para>
    /// An unknown label is not a "false" result: Vice City looks up the index, gets
    /// <c>0xFFFF</c> and calls <c>PointLiesWithinZone</c> with
    /// <c>0x94B990 + 0xFFFF * 0x38</c>, an unmapped address (access violation, 0xC0000005).
    /// This type only holds labels generated from <c>navig.zon</c>, so the crash cannot happen.
    /// </para>
    /// </summary>
    public readonly partial struct NavZoneKey : IEquatable<NavZoneKey>
    {
        /// <summary>Label exactly as it appears in <c>navig.zon</c>.</summary>
        public readonly string Key;

        internal NavZoneKey(string key)
        {
            Key = key;
        }

        /// <summary>True when the label is non-empty and fits the 7-character SCM limit.</summary>
        public bool IsValid
        {
            get { return !string.IsNullOrEmpty(Key) && Key.Length <= 7; }
        }

        /// <summary>Resolves and validates a navigation zone label (case-sensitive).</summary>
        public static NavZoneKey Find(string key)
        {
            if (string.IsNullOrEmpty(key))
                throw new GameplayException("NavZoneKey: the label is empty.\n" +
                    "        Use NavZoneKey.Beach1, NavZoneKey.Docks, ...");

            key = key.Trim();
            if (key.Length > 7)
                throw new GameplayException("NavZoneKey: '" + key + "' is " + key.Length +
                    " characters long and the maximum is 7.\n" +
                    "        Use the navig.zon label (\"BEACH1\", \"DTOWN\", ...).");

            // navig.zon is compared byte by byte by the game: no case folding here either.
            if (!KnownKeys.Contains(key))
                throw new GameplayException("NavZoneKey: navigation zone '" + key +
                    "' does not exist.\n" +
                    "        The navig.zon labels are: " +
                    string.Join(", ", KnownKeys.OrderBy(k => k, StringComparer.Ordinal)) +
                    ".\n        ZoneKey (info.zon) does not work with IS_PLAYER_IN_ZONE.");

            return new NavZoneKey(key);
        }

        /// <summary>Converts the label to the 8-byte SCM string the opcode expects.</summary>
        public ScriptString ToScriptString()
        {
            if (!IsValid)
                throw new GameplayException("NavZoneKey: invalid label '" + Key + "'.");
            return new ScriptString(Key);
        }

        public static implicit operator string(NavZoneKey key) => key.Key;

        public bool Equals(NavZoneKey other) =>
            string.Equals(Key, other.Key, StringComparison.Ordinal);

        public override bool Equals(object obj) => obj is NavZoneKey other && Equals(other);

        public override int GetHashCode() =>
            Key == null ? 0 : StringComparer.Ordinal.GetHashCode(Key);

        public static bool operator ==(NavZoneKey a, NavZoneKey b) => a.Equals(b);
        public static bool operator !=(NavZoneKey a, NavZoneKey b) => !a.Equals(b);
        public override string ToString() => Key ?? string.Empty;
    }

    /// <summary>
    /// Key of <c>TEXT/american.gxt</c> (7 characters max). Only the key is stored, never the
    /// text. <see cref="Text.PrintBig(GxtKey, TextStyle, int)"/> takes this type; arbitrary text
    /// keeps using <see cref="Text.PrintBig(string, int)"/>.
    /// </summary>
    public readonly partial struct GxtKey : IEquatable<GxtKey>
    {
        /// <summary>Key exactly as it appears in the GXT.</summary>
        public readonly string Key;

        internal GxtKey(string key)
        {
            Key = key;
        }

        /// <summary>True when the key is non-empty and fits the 7-character SCM limit.</summary>
        public bool IsValid
        {
            get { return !string.IsNullOrEmpty(Key) && Key.Length <= 7; }
        }

        /// <summary>Resolves and validates a GXT key, with a suggestion on a typo.</summary>
        public static GxtKey Find(string key)
        {
            if (string.IsNullOrEmpty(key))
                throw new GameplayException("GxtKey: the key is empty.\n" +
                    "        Use a GXT key such as GxtKey.M_PASS.");

            key = key.Trim();
            if (key.Length > 7)
                throw new GameplayException("GxtKey: '" + key + "' is " + key.Length +
                    " characters long and the maximum is 7.\n" +
                    "        Use the short GXT key (\"M_PASS\", \"ACCURA\", ...).");

            if (!KnownKeys.Contains(key))
                throw new GameplayException("GxtKey: key '" + key + "' does not exist in american.gxt.\n" +
                    Suggestions.Remedy(key, KnownKeys));

            return new GxtKey(key);
        }

        /// <summary>Converts the key to the 8-byte SCM string the opcode expects.</summary>
        public ScriptString ToScriptString()
        {
            if (!IsValid)
                throw new GameplayException("GxtKey: invalid key '" + Key + "'.");
            return new ScriptString(Key);
        }

        public static implicit operator string(GxtKey key) => key.Key;

        public bool Equals(GxtKey other) => string.Equals(Key, other.Key, StringComparison.Ordinal);

        public override bool Equals(object obj) => obj is GxtKey other && Equals(other);

        public override int GetHashCode() => Key == null ? 0 : StringComparer.Ordinal.GetHashCode(Key);

        public static bool operator ==(GxtKey a, GxtKey b) => a.Equals(b);
        public static bool operator !=(GxtKey a, GxtKey b) => !a.Equals(b);
        public override string ToString() => Key ?? string.Empty;
    }

    /// <summary>
    /// Visual model of a weapon (the object the ped carries). It is not
    /// <see cref="WeaponType"/>, which is the weapon the ped owns logically.
    /// </summary>
    public static partial class WeaponModel
    {
        /// <summary>Resolves any weapon model by its <c>.ide</c> name.</summary>
        public static Model Find(string name) => Model.Find(name);

        /// <summary>Alias of <c>knifecur</c> (Sanny's Knife).</summary>
        public static Model Knife => Model.FromCatalog("knifecur");

        /// <summary>Alias of <c>bat</c>.</summary>
        public static Model BaseballBat => Model.FromCatalog("bat");

        /// <summary>Alias of <c>colt45</c>.</summary>
        public static Model Pistol => Model.FromCatalog("colt45");

        /// <summary>Alias of <c>chromegun</c>.</summary>
        public static Model Shotgun => Model.FromCatalog("chromegun");

        /// <summary>Alias of <c>shotgspa</c>.</summary>
        public static Model Spas12 => Model.FromCatalog("shotgspa");

        /// <summary>Alias of <c>sniper</c>.</summary>
        public static Model SniperRifle => Model.FromCatalog("sniper");

        /// <summary>Alias of <c>rocketla</c>.</summary>
        public static Model RocketLauncher => Model.FromCatalog("rocketla");

        /// <summary>Alias of <c>flame</c>.</summary>
        public static Model Flamethrower => Model.FromCatalog("flame");

        /// <summary>Alias of <c>chnsaw</c>.</summary>
        public static Model Chainsaw => Model.FromCatalog("chnsaw");

        /// <summary>Alias of <c>nitestick</c>.</summary>
        public static Model Nightstick => Model.FromCatalog("nitestick");

        /// <summary>Alias of <c>golfclub</c>.</summary>
        public static Model GolfClub => Model.FromCatalog("golfclub");

        /// <summary>Alias of <c>brassknuckle</c>.</summary>
        public static Model BrassKnuckle => Model.FromCatalog("brassknuckle");

        /// <summary>Alias of <c>ingramsl</c>.</summary>
        public static Model SilencedIngram => Model.FromCatalog("ingramsl");

        /// <summary>Alias of <c>mp5lng</c>.</summary>
        public static Model Mp5 => Model.FromCatalog("mp5lng");

        /// <summary>Alias of <c>missile</c>.</summary>
        public static Model Rocket => Model.FromCatalog("missile");

        /// <summary>Alias of <c>bomb</c>.</summary>
        public static Model Detonator => Model.FromCatalog("bomb");

        /// <summary>Alias of <c>teargas</c>.</summary>
        public static Model TearGas => Model.FromCatalog("teargas");
    }

    /// <summary>
    /// Common map objects (`default.ide` and `generic.ide`). The thousands of per-map LODs and
    /// props stay out of IntelliSense and are resolved with <see cref="Find"/>.
    /// </summary>
    public static partial class ObjectModel
    {
        /// <summary>Resolves any map object by its <c>.ide</c> name.</summary>
        public static Model Find(string name) => Model.Find(name);
    }

    internal static class Suggestions
    {
        public static string Remedy(string input, IEnumerable<string> candidates)
        {
            string best = null;
            int bestDistance = int.MaxValue;
            foreach (string candidate in candidates)
            {
                int distance = Distance(input, candidate);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = candidate;
                }
            }

            if (best == null || bestDistance > 4)
                return "        Check the name in the catalog.";

            return "        Did you mean '" + best + "'?";
        }

        public static int Distance(string a, string b)
        {
            if (a == null) a = string.Empty;
            if (b == null) b = string.Empty;

            int[] previous = new int[b.Length + 1];
            int[] current = new int[b.Length + 1];
            for (int j = 0; j <= b.Length; j++)
                previous[j] = j;

            for (int i = 1; i <= a.Length; i++)
            {
                current[0] = i;
                for (int j = 1; j <= b.Length; j++)
                {
                    int cost = char.ToLowerInvariant(a[i - 1]) == char.ToLowerInvariant(b[j - 1]) ? 0 : 1;
                    current[j] = Math.Min(Math.Min(current[j - 1] + 1, previous[j] + 1),
                        previous[j - 1] + cost);
                }

                int[] swap = previous;
                previous = current;
                current = swap;
            }

            return previous[b.Length];
        }
    }
}
