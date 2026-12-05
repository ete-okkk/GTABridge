using System;

namespace GTABridge
{
    /// <summary>
    /// Describes a plugin. Everything except <see cref="Author"/> and <see cref="Version"/>
    /// is optional: plugins written before these fields existed keep working unchanged.
    ///
    /// <para>
    /// The SDK reads this attribute at load time to log the plugin version (needed to
    /// reproduce a bug report), to honour <c>GTABRIDGE_DISABLE</c> and to refuse a plugin
    /// built for another game or for a newer SDK with an actionable message instead of a
    /// <c>MissingMethodException</c> later on.
    /// </para>
    /// </summary>
    /// <example>
    /// <code>
    /// [PluginInfo(
    ///     Author = "you",
    ///     Version = "1.0.3",
    ///     Id = "VCTerritory",
    ///     Name = "Territory Mod",
    ///     Game = "VC",
    ///     MinSdk = "1.0.0",
    ///     Description = "Gang territories with radar and map overlay.",
    ///     Hotkeys = "F9,F10,F11")]
    /// public class TerritoryPlugin : VCPlugin { }
    /// </code>
    /// </example>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
    public class PluginInfoAttribute : Attribute
    {
        /// <summary>Plugin author. Free text.</summary>
        public string Author;

        /// <summary>Plugin version. Free text; shown in the log.</summary>
        public string Version;

        /// <summary>
        /// Stable identifier used by <c>GTABRIDGE_DISABLE</c> and in log lines. Defaults to
        /// the class name when omitted.
        /// </summary>
        public string Id;

        /// <summary>Human-readable name shown in the log.</summary>
        public string Name;

        /// <summary>
        /// Target game: <c>"VC"</c>, <c>"III"</c> or <c>"SA"</c>. When omitted the plugin is
        /// accepted on any game the SDK recognises (historical behaviour).
        /// </summary>
        public string Game;

        /// <summary>
        /// Minimum SDK version this plugin was built against, e.g. <c>"1.2.0"</c>. When the
        /// installed SDK is older the plugin is skipped with an explicit message instead of
        /// failing with a missing member later.
        /// </summary>
        public string MinSdk;

        /// <summary>One-line description of what the plugin does.</summary>
        public string Description;

        /// <summary>
        /// Comma-separated keys the plugin handles, e.g. <c>"F5,F7"</c> or
        /// <c>"F6,Shift+F6"</c>. It is documentation for the user and for the SDK: at startup
        /// it warns when two plugins declare the same key, but it does not register or
        /// intercept anything (each plugin keeps polling its own keys).
        /// </summary>
        public string Hotkeys;
    }
}
