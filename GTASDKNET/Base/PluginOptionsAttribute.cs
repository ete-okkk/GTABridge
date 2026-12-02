using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GTASDK
{
    /// <summary>
    /// Options for a plugin class.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
    public class PluginOptionsAttribute : Attribute
    {
        /// <summary>True when the plugin is loaded on its own thread instead of the game's thread.</summary>
        public bool OwnThread;

        /// <summary>Creates the attribute with its default values (own thread enabled).</summary>
        public PluginOptionsAttribute()
        {

        }
    }
}
