using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using GTASDK.III;
using GTASDK.SanAndreas;
using GTASDK.ViceCity;

namespace GTASDK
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
                                Assemblies.Add(Assembly.LoadFrom(file));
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
                catch (Exception ex)
                {
                    // ReflectionTypeLoadException: report and keep whatever we could load.
                    PluginEventsManager.Report(assembly.GetName().Name, ex);
                    continue;
                }

                foreach (Type type in types)
                {
                    if (type.IsAbstract)
                        continue;
                    if (FindPluginBase(type, pluginBases) != null)
                        classes.Add(type);
                }
            }

            Classes = classes;

            // The SDK hooks must be installed exactly once per game, not once per plugin:
            // every extra install would hook the same address again and duplicate the events.
            var initializedBases = new HashSet<Type>();

            foreach (Type plugin in classes)
            {
                try
                {
                    Type baseType = FindPluginBase(plugin, pluginBases);

                    if (initializedBases.Add(baseType))
                    {
                        MethodInfo initMethod = baseType.GetMethod("PluginInit",
                            BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy);
                        if (initMethod != null)
                            initMethod.Invoke(null, null);
                    }

                    InvokeConstructor(plugin);
                }
                catch (Exception ex)
                {
                    PluginEventsManager.Report(plugin.FullName, Unwrap(ex));
                }
            }
        }

        private void InvokeConstructor(Type plugin)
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

            if (OwnsThread(plugin))
            {
                // Keep the previous behaviour: the plugin runs on its own thread so a
                // long-running constructor cannot stall the SDK initialisation.
                var thread = new Thread(() => SafeConstruct(constructor, arguments))
                {
                    Name = "GTASDK.NET - " + plugin.Name,
                    IsBackground = true
                };
                thread.Start();
            }
            else
            {
                // [PluginOptions(OwnThread = false)] runs the constructor inline (initialisation thread).
                SafeConstruct(constructor, arguments);
            }
        }

        private void SafeConstruct(ConstructorInfo constructor, object[] arguments)
        {
            try
            {
                constructor.Invoke(arguments);
            }
            catch (Exception ex)
            {
                PluginEventsManager.Report(constructor.DeclaringType != null ? constructor.DeclaringType.FullName : "?", Unwrap(ex));
            }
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
