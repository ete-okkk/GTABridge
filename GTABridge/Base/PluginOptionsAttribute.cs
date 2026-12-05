using System;

namespace GTABridge
{
    /// <summary>
    /// Options for a plugin class.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
    public class PluginOptionsAttribute : Attribute
    {
        /// <summary>True when the plugin is loaded on its own thread instead of the game's thread.</summary>
        public bool OwnThread;

        /// <summary>
        /// Load order: lower values are constructed first (default 0). Ties keep the order in
        /// which the assemblies were found, which is what a plugin that only has to come
        /// "before the others" needs. A declared dependency always wins over this number.
        /// </summary>
        public int Priority;

        /// <summary>
        /// Comma-separated plugin identifiers this plugin needs. Each one is matched against
        /// the <c>Id</c> of <see cref="PluginInfoAttribute"/> and the class name (both,
        /// case-insensitively). If any of them is not going to be loaded, this plugin is
        /// skipped with a message in the log instead of running half-initialised: a plugin
        /// that continues without its dependency fails later, somewhere unrelated.
        /// </summary>
        public string DependsOn;

        /// <summary>Creates the attribute with its default values (own thread enabled, priority 0).</summary>
        public PluginOptionsAttribute()
        {
        }
    }
}
