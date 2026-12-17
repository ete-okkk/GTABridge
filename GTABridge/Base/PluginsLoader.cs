using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using GTABridge.III;
using GTABridge.SanAndreas;
using GTABridge.ViceCity;

namespace GTABridge
{
    internal class PluginsLoader
    {
        public IList<Assembly> Assemblies = new List<Assembly>();
        public IReadOnlyList<Type> Classes;

        private readonly string _pluginDirectory;
        private readonly string[] _cmdLine;
        private readonly GTAGame? _game;

        private static readonly Type[] PluginBaseTypes =
        {
            typeof(IIIPlugin),
            typeof(VCPlugin),
            typeof(SAPlugin)
        };

        public PluginsLoader(string directory, string[] commandLine) : this(directory, commandLine, null) { }

        public PluginsLoader(string directory, string[] commandLine, GTAGame? game)
        {
            _pluginDirectory = directory;
            _cmdLine = commandLine;
            _game = game;
        }

        public void LoadPluginAssemblies()
        {
            string[] files;
            try
            {
                files = Directory.GetFiles(_pluginDirectory);
            }
            catch (Exception ex)
            {
                PluginEventsManager.Report(_pluginDirectory, ex);
                return;
            }

            // CodeDom providers are not thread-safe and assembly loading is not re-entrant
            // either, so plugins are loaded sequentially; a single broken file must not
            // abort the load of the others.
            foreach (string file in files)
            {
                try
                {
                    switch (Path.GetExtension(file).ToLowerInvariant())
                    {
                        case ".dll":
                            // *.net.dll is the convention for pre-compiled plugins.
                            if (file.EndsWith(".net.dll", StringComparison.OrdinalIgnoreCase))
                            {
                                Diagnostics.Debug("[GTABridge]   assembly " + Path.GetFileName(file));
                                Assemblies.Add(Assembly.LoadFrom(file));
                            }
                            break;

                        case ".cs":
                            Assemblies.Add(SourceCompiler.Compile(
                                File.ReadAllText(file), SourceCompiler.Lang.CSharp, Path.GetFileName(file)));
                            break;

                        case ".vb":
                            Assemblies.Add(SourceCompiler.Compile(
                                File.ReadAllText(file), SourceCompiler.Lang.VB, Path.GetFileName(file)));
                            break;
                    }
                }
                catch (Exception ex)
                {
                    PluginEventsManager.Report(Path.GetFileName(file), ex);
                }
            }

            Assemblies = Assemblies.Where(assembly => assembly != null).ToList();
        }

        public void InitAllScripts()
        {
            Type[] pluginBases = PluginBaseTypes;
            if (_game.HasValue)
            {
                Type gameBase = BaseTypeForGame(_game.Value);
                if (gameBase != null)
                    pluginBases = new[] { gameBase };
            }

            var classes = new List<Type>();
            foreach (Assembly assembly in Assemblies)
            {
                Type[] types;
                try
                {
                    types = assembly.GetTypes();
                }
                catch (ReflectionTypeLoadException ex)
                {
                    // "One or more types could not be loaded" says nothing useful on its own;
                    // LoaderExceptions names the missing assembly/type.
                    foreach (Exception loaderException in ex.LoaderExceptions)
                    {
                        if (loaderException != null)
                            PluginEventsManager.Report(assembly.GetName().Name, loaderException);
                    }

                    // Keep the types that did load: one broken type must not hide the rest.
                    types = ex.Types == null
                        ? new Type[0]
                        : ex.Types.Where(type => type != null).ToArray();
                }
                catch (Exception ex)
                {
                    PluginEventsManager.Report(assembly.GetName().Name, ex);
                    continue;
                }

                foreach (Type type in types)
                {
                    if (type.IsAbstract)
                        continue;
                    if (FindPluginBase(type, pluginBases) == null)
                        continue;

                    string reason;
                    if (!ShouldLoad(type, out reason))
                    {
                        // Never silent: a plugin that is not loaded for a declared reason
                        // must say so, otherwise "my mod does not work" has no witness.
                        Diagnostics.Warn("[GTABridge]   skipped " +
                            DescribePlugin(type) + " (" + reason + ")");
                        continue;
                    }

                    classes.Add(type);
                }
            }

            // Order + dependencies: a plugin whose DependsOn is not going to be loaded is
            // dropped here (with a message) instead of running half-initialised.
            var graphMessages = new List<string>();
            classes = PluginGraph.Resolve(classes, graphMessages).ToList();
            foreach (string message in graphMessages)
                Diagnostics.Warn("[GTABridge]   " + message);

            Classes = classes;
            _loadedPluginTypes = classes.ToArray();
            RememberLoaded(classes, pluginBases);
            ReportHotkeys(classes);

            // The SDK hooks must be installed exactly once per game, not once per plugin:
            // every extra install would hook the same address again and duplicate the events.
            var initializedBases = new HashSet<Type>();

            foreach (Type plugin in classes)
            {
                try
                {
                    // Registered before the constructor: from the very first log line the
                    // plugin is labelled, and SetPluginEnabled already accepts its Id.
                    Diagnostics.RegisterPlugin(plugin);
                    GameEvents.RegisterPluginAliases(plugin);

                    Type baseType = FindPluginBase(plugin, pluginBases);

                    if (initializedBases.Add(baseType))
                    {
                        MethodInfo initMethod = baseType.GetMethod("PluginInit",
                            BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy);
                        if (initMethod != null)
                            initMethod.Invoke(null, null);
                    }

                    object instance = InvokeConstructor(plugin);
                    if (instance is IPlugin)
                        AttachLifecycle((IPlugin)instance, plugin);
                }
                catch (Exception ex)
                {
                    PluginEventsManager.Report(plugin.FullName, Unwrap(ex));
                }
            }
        }

        private object InvokeConstructor(Type plugin)
        {
            ConstructorInfo constructor = null;
            object[] arguments = null;

            foreach (ConstructorInfo candidate in plugin.GetConstructors(BindingFlags.Public | BindingFlags.Instance))
            {
                ParameterInfo[] parameters = candidate.GetParameters();
                if (parameters.Length == 1 && parameters[0].ParameterType == typeof(string[]))
                {
                    constructor = candidate;
                    arguments = new object[] { _cmdLine };
                    break;
                }
            }

            if (constructor == null)
            {
                foreach (ConstructorInfo candidate in plugin.GetConstructors(BindingFlags.Public | BindingFlags.Instance))
                {
                    if (candidate.GetParameters().Length == 0)
                    {
                        constructor = candidate;
                        arguments = new object[0];
                        break;
                    }
                }
            }

            if (constructor == null)
                throw new MissingMethodException(
                    "Plugins must expose a public constructor taking string[] (command line) or none at all.");

            // A lifecycle plugin is always built inline: OnTick can arrive before a constructor
            // running on another thread has finished, and a half-built plugin is a crash.
            if (OwnsThread(plugin) && !typeof(IPlugin).IsAssignableFrom(plugin))
            {
                // Keep the previous behaviour: the plugin runs on its own thread so a
                // long-running constructor cannot stall the SDK initialisation.
                var thread = new Thread(() => SafeConstruct(constructor, arguments))
                {
                    Name = "GTABridge - " + plugin.Name,
                    IsBackground = true
                };
                thread.Start();
                return null;
            }

            // [PluginOptions(OwnThread = false)] runs the constructor inline (initialisation thread).
            return SafeConstruct(constructor, arguments);
        }

        private object SafeConstruct(ConstructorInfo constructor, object[] arguments)
        {
            string previous = Diagnostics.EnterPlugin(Diagnostics.LabelFor(constructor.DeclaringType));
            try
            {
                return constructor.Invoke(arguments);
            }
            catch (Exception ex)
            {
                PluginEventsManager.Report(constructor.DeclaringType != null ? constructor.DeclaringType.FullName : "?", Unwrap(ex));
                return null;
            }
            finally
            {
                Diagnostics.ExitPlugin(previous);
            }
        }

        #region IPlugin lifecycle

        private static readonly object LifecycleLock = new object();

        /// <summary>
        /// A plugin plus the delegates cached when it was attached. Caching <c>OnTick</c>/
        /// <c>OnDraw</c> avoids allocating a bound delegate for every plugin on every frame.
        /// </summary>
        private sealed class LifecycleEntry
        {
            public readonly IPlugin Plugin;
            public readonly Type Type;
            public readonly string Label;
            public readonly Action Tick;
            public readonly Action Draw;
            public readonly Action Shutdown;

            public LifecycleEntry(IPlugin plugin, Type type)
            {
                Plugin = plugin;
                Type = type;
                Label = Diagnostics.LabelFor(type) ?? type.Name;
                Tick = plugin.OnTick;
                Draw = plugin.OnDraw;
                Shutdown = plugin.Shutdown;
            }
        }

        private static readonly List<LifecycleEntry> LifecyclePlugins = new List<LifecycleEntry>();

        /// <summary>
        /// Immutable snapshot read by the per-frame dispatchers. Rebuilt only when a plugin
        /// is attached, so a frame never allocates or takes <see cref="LifecycleLock"/>.
        /// </summary>
        private static volatile LifecycleEntry[] _lifecycleSnapshot = new LifecycleEntry[0];

        private static bool _lifecycleHooked;

        /// <summary>
        /// Subscribes the <see cref="IPlugin"/> callbacks to the SDK events (once) and keeps the
        /// instance alive: the events hold it, but keeping the list makes the intent explicit
        /// and lets <see cref="PluginsLoader"/> stop calling it after a failure.
        /// </summary>
        private static void AttachLifecycle(IPlugin plugin, Type type)
        {
            lock (LifecycleLock)
            {
                if (!_lifecycleHooked)
                {
                    VCPlugin.GameTicking += DispatchTick;
                    GameEvents.Draw += DispatchDraw;
                    GameEvents.ExitGame += DispatchShutdown;
                    _lifecycleHooked = true;
                }

                LifecyclePlugins.Add(new LifecycleEntry(plugin, type));
                _lifecycleSnapshot = LifecyclePlugins.ToArray();
            }

            Diagnostics.Debug("[GTABridge]   lifecycle " + DescribePlugin(type));
        }

        private static void DispatchTick()
        {
            LifecycleEntry[] plugins = _lifecycleSnapshot;
            bool gate = GameEvents.AnyPluginDisabled;
            for (int i = 0; i < plugins.Length; i++)
                Run(plugins[i], plugins[i].Tick, gate);
        }

        private static void DispatchDraw()
        {
            LifecycleEntry[] plugins = _lifecycleSnapshot;
            bool gate = GameEvents.AnyPluginDisabled;
            for (int i = 0; i < plugins.Length; i++)
                Run(plugins[i], plugins[i].Draw, gate);
        }

        private static void DispatchShutdown()
        {
            LifecycleEntry[] plugins = _lifecycleSnapshot;
            bool gate = GameEvents.AnyPluginDisabled;
            for (int i = 0; i < plugins.Length; i++)
                Run(plugins[i], plugins[i].Shutdown, gate);
        }

        /// <summary>
        /// Runs one lifecycle callback under the plugin context, or skips it when the plugin
        /// was muted with <see cref="GameEvents.SetPluginEnabled"/>. The gate is only checked
        /// when something is actually muted, so the normal frame takes no lock and does not
        /// walk the type tree.
        /// </summary>
        private static void Run(LifecycleEntry entry, Action callback, bool gate)
        {
            if (gate && !GameEvents.IsPluginEnabled(entry.Type))
                return;

            string previous = Diagnostics.EnterPlugin(entry.Label);
            try
            {
                SafeCallback(entry.Plugin, callback);
            }
            finally
            {
                Diagnostics.ExitPlugin(previous);
            }
        }

        private static void SafeCallback(IPlugin plugin, Action callback)
        {
            try
            {
                callback();
            }
            catch (Exception ex)
            {
                // GameEvents isolates its own subscribers, but this dispatcher is a single
                // subscriber calling N plugins: one failure must not skip the rest.
                PluginEventsManager.Report(plugin.GetType().FullName, ex);
            }
        }

        #endregion

        private static readonly object DescriptionsLock = new object();
        private static string _loadedDescriptions = "(none)";
        private static volatile IReadOnlyList<Type> _loadedPluginTypes = new Type[0];

        /// <summary>Plugin classes accepted by the last <see cref="InitAllScripts"/> run.</summary>
        internal static IReadOnlyList<Type> LoadedPluginTypes
        {
            get { return _loadedPluginTypes; }
        }

        /// <summary>
        /// Human-readable label of a plugin: full type name plus its declared version and
        /// identifier. This is what the log and the crash report show, so a bug report can
        /// name the exact build that failed.
        /// </summary>
        public static string DescribePlugin(Type plugin)
        {
            if (plugin == null)
                return "?";

            PluginInfoAttribute info = plugin.GetCustomAttribute<PluginInfoAttribute>();
            if (info == null || string.IsNullOrEmpty(info.Version))
                return plugin.FullName;

            if (!string.IsNullOrEmpty(info.Id) && !string.Equals(info.Id, plugin.Name, StringComparison.Ordinal))
                return plugin.FullName + " [" + info.Id + " " + info.Version + "]";

            return plugin.FullName + " [" + info.Version + "]";
        }

        /// <summary>Plugin list written into the crash report: plugin, base class and description.</summary>
        public static string DescribeLoadedPlugins()
        {
            lock (DescriptionsLock)
                return _loadedDescriptions;
        }

        /// <summary>
        /// Reports the hotkeys declared with <see cref="PluginInfoAttribute.Hotkeys"/> and warns
        /// when two plugins declare the same one. The SDK does not register them: the warning
        /// exists so a conflict is visible in the log instead of being discovered in game.
        /// </summary>
        internal static void ReportHotkeys(IEnumerable<Type> classes)
        {
            if (classes == null)
                return;

            var declared = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            foreach (Type type in classes)
            {
                PluginInfoAttribute info = type.GetCustomAttribute<PluginInfoAttribute>();
                if (info == null || string.IsNullOrEmpty(info.Hotkeys))
                    continue;

                string label = !string.IsNullOrEmpty(info.Id) ? info.Id : type.Name;
                var own = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                foreach (string key in ParseHotkeys(info.Hotkeys))
                {
                    string normalized = key.ToUpperInvariant();
                    if (!own.Add(normalized))
                        continue; // the same key twice in one attribute is not a conflict

                    string owner;
                    if (declared.TryGetValue(normalized, out owner))
                    {
                        Diagnostics.Warn("[GTABridge] hotkey " + key + " declared by " +
                            owner + " and " + label + " (both react when the game has focus)");
                    }
                    else
                    {
                        declared[normalized] = label;
                        Diagnostics.Debug("[GTABridge]   hotkey " + key + " -> " + label);
                    }
                }
            }
        }

        /// <summary>Splits <c>"F5, F7;F9"</c> into its keys, trimming the blanks.</summary>
        internal static IEnumerable<string> ParseHotkeys(string hotkeys)
        {
            if (string.IsNullOrEmpty(hotkeys))
                yield break;

            string[] parts = hotkeys.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < parts.Length; i++)
            {
                string key = parts[i].Trim();
                if (key.Length != 0)
                    yield return key;
            }
        }

        private static void RememberLoaded(IList<Type> classes, Type[] pluginBases)
        {
            var text = new StringBuilder();
            foreach (Type type in classes)
            {
                PluginInfoAttribute info = type.GetCustomAttribute<PluginInfoAttribute>();
                Type baseType = FindPluginBase(type, pluginBases);

                text.Append("  ").Append(DescribePlugin(type));
                if (baseType != null)
                    text.Append("  (").Append(baseType.Name).Append(')');
                if (info != null && !string.IsNullOrEmpty(info.Description))
                    text.Append(" - ").Append(info.Description);
                text.AppendLine();
            }

            lock (DescriptionsLock)
            {
                string value = text.ToString().TrimEnd();
                _loadedDescriptions = value.Length == 0 ? "(none)" : value;
            }
        }

        /// <summary>
        /// Decides whether a plugin type is loaded. The rules live in
        /// <see cref="PluginManifest.GetSkipReason"/> so they can be documented, tested and
        /// queried without a game; this only adapts the signature.
        /// </summary>
        private bool ShouldLoad(Type type, out string reason)
        {
            return PluginManifest.GetSkipReason(type, _game, out reason) == null;
        }

        private static bool OwnsThread(Type plugin)
        {
            var options = plugin.GetCustomAttribute<PluginOptionsAttribute>();
            // No attribute: keep the historical behaviour (own thread).
            return options == null || options.OwnThread;
        }

        private static Type FindPluginBase(Type type, Type[] pluginBases)
        {
            // Walks the inheritance chain so a plugin deriving from another plugin class
            // (class Derived : MyPlugin, where MyPlugin : VCPlugin) is still detected.
            for (Type current = type.BaseType; current != null; current = current.BaseType)
            {
                foreach (Type pluginBase in pluginBases)
                {
                    if (current == pluginBase)
                        return current;
                }
            }
            return null;
        }

        private static Type BaseTypeForGame(GTAGame game)
        {
            switch (game)
            {
                case GTAGame.III: return typeof(IIIPlugin);
                case GTAGame.ViceCity: return typeof(VCPlugin);
                case GTAGame.SanAndreas: return typeof(SAPlugin);
                default: return null;
            }
        }

        private static Exception Unwrap(Exception ex)
        {
            return ex is TargetInvocationException && ex.InnerException != null ? ex.InnerException : ex;
        }
    }
}
