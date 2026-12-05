using System;
using System.Reflection;

namespace GTABridge
{
    /// <summary>
    /// Reads the optional manifest (<see cref="PluginInfoAttribute"/>) of a plugin and
    /// answers the one question a modder asks when a mod does nothing:
    /// <b>why was it skipped?</b>
    ///
    /// <para>
    /// A rule that silently drops the wrong plugin is worse than no rule at all, so every
    /// decision here returns a human-readable reason that the loader writes to the log.
    /// The class is public because a tool (or the plugin itself, while debugging) may want
    /// to ask the same question.
    /// </para>
    /// </summary>
    public static class PluginManifest
    {
        /// <summary>
        /// Why <paramref name="plugin"/> would not be loaded on <paramref name="game"/>, or
        /// <c>null</c> when it is loadable.
        ///
        /// <para>
        /// Rules, in order:
        /// </para>
        /// <list type="number">
        ///   <item>the plugin was listed in <c>GTABRIDGE_DISABLE</c> (by <c>Id</c>, class name
        ///   or full name);</item>
        ///   <item>its <c>Game</c> names a different game than the running one — only
        ///   enforced when the game is actually known, so an unrecognised executable keeps
        ///   the historical "load everything" behaviour;</item>
        ///   <item>its <c>MinSdk</c> is newer than the installed SDK, which would otherwise
        ///   surface later as a <c>MissingMethodException</c> with no explanation.</item>
        /// </list>
        /// </summary>
        /// <param name="plugin">Plugin type to inspect. May carry no <see cref="PluginInfoAttribute"/>.</param>
        /// <param name="game">Running game, or null when it could not be detected.</param>
        /// <param name="reason">Sentinel: always assigned, null when loadable.</param>
        public static string GetSkipReason(Type plugin, GTAGame? game, out string reason)
        {
            reason = null;

            if (plugin == null)
            {
                reason = "no plugin type";
                return reason;
            }

            PluginInfoAttribute info = plugin.GetCustomAttribute<PluginInfoAttribute>();
            string id = info != null && !string.IsNullOrEmpty(info.Id) ? info.Id : plugin.Name;

            if (Diagnostics.IsPluginDisabled(id) ||
                Diagnostics.IsPluginDisabled(plugin.Name) ||
                Diagnostics.IsPluginDisabled(plugin.FullName))
            {
                reason = "disabled by GTABRIDGE_DISABLE (" + id + ")";
                return reason;
            }

            if (info != null && !string.IsNullOrEmpty(info.Game) && game.HasValue)
            {
                GTAGame? declared = ParseGame(info.Game);
                if (declared.HasValue && declared.Value != game.Value)
                {
                    reason = "built for " + declared.Value + ", running on " + game.Value;
                    return reason;
                }
            }

            if (info != null && !string.IsNullOrEmpty(info.MinSdk))
            {
                Version required;
                Version current;
                if (Version.TryParse(info.MinSdk, out required) &&
                    Version.TryParse(Diagnostics.Version, out current) &&
                    current < required)
                {
                    reason = "requires GTABridge " + info.MinSdk + "+ (installed " + Diagnostics.Version + ")";
                    return reason;
                }
            }

            return null;
        }

        /// <summary>Convenience overload: true when the plugin would be loaded.</summary>
        public static bool WouldLoad(Type plugin, GTAGame? game)
        {
            string ignored;
            return GetSkipReason(plugin, game, out ignored) == null;
        }

        /// <summary>
        /// Maps the free-text <c>Game</c> field to a game. Accepted spellings are forgiving
        /// on purpose (a typo in a manifest must not make a plugin vanish); an unrecognised
        /// value returns null, which means "no restriction".
        /// </summary>
        public static GTAGame? ParseGame(string value)
        {
            if (string.IsNullOrEmpty(value))
                return null;

            switch (value.Trim().ToUpperInvariant())
            {
                case "VC":
                case "VICE":
                case "VICECITY":
                case "VICE CITY":
                    return GTAGame.ViceCity;
                case "III":
                case "3":
                    return GTAGame.III;
                case "SA":
                case "SANANDREAS":
                case "SAN ANDREAS":
                    return GTAGame.SanAndreas;
                default:
                    return null;
            }
        }
    }
}
