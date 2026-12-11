using System;
using System.IO;
using System.Reflection;

namespace GTABridge.Designer.Core
{
    /// <summary>
    /// Resolves the plugin's dependencies from its build output while the designer is open.
    /// </summary>
    /// <remarks>
    /// <c>Assembly.LoadFrom</c> on the form assembly loads <c>GTABridge.dll</c>, <c>UiKit.dll</c>
    /// and the rest only when a type needs them, and the CLR looks for them next to the
    /// designer, not next to the plugin. This handler points the lookup at the output folder,
    /// which is where <c>dotnet build</c> left them.
    /// <para>
    /// .NET Framework cannot unload assemblies: the designer resolves once per process, so a
    /// rebuild of the plugin requires restarting it to design the new build (TASKS.md §8.8). The
    /// rebuild itself does not: <see cref="AssemblyShadow"/> loads the assemblies from a copy so
    /// <c>bin\</c> stays free.
    /// </para>
    /// </remarks>
    public sealed class AssemblyResolver : IDisposable
    {
        private readonly string _directory;
        private readonly ResolveEventHandler _handler;
        private bool _disposed;

        /// <summary>Starts resolving from <paramref name="outputDirectory"/>.</summary>
        /// <exception cref="ArgumentException">The folder does not exist.</exception>
        public AssemblyResolver(string outputDirectory)
        {
            if (string.IsNullOrWhiteSpace(outputDirectory))
                throw new ArgumentException("An output directory is required.", nameof(outputDirectory));
            if (!Directory.Exists(outputDirectory))
                throw new ArgumentException("Output directory not found: " + outputDirectory, nameof(outputDirectory));

            _directory = Path.GetFullPath(outputDirectory).TrimEnd('\\');
            _handler = Resolve;
            AppDomain.CurrentDomain.AssemblyResolve += _handler;
        }

        /// <summary>Folder the resolver probes.</summary>
        public string OutputDirectory
        {
            get { return _directory; }
        }

        /// <summary>
        /// The handler itself, public so it can also be called explicitly and tested.
        /// Returns <c>null</c> when the assembly is not in the output folder, which lets the CLR
        /// continue with its normal lookup.
        /// </summary>
        public Assembly Resolve(object sender, ResolveEventArgs args)
        {
            if (args == null || string.IsNullOrEmpty(args.Name))
                return null;

            string simpleName;
            try
            {
                simpleName = new AssemblyName(args.Name).Name;
            }
            catch (Exception ex) when (ex is ArgumentException || ex is FileLoadException)
            {
                return null;
            }

            if (string.IsNullOrEmpty(simpleName))
                return null;

            string path = Path.Combine(_directory, simpleName + ".dll");
            if (!File.Exists(path))
            {
                path = Path.Combine(_directory, simpleName + ".exe");
                if (!File.Exists(path))
                    return null;
            }

            try
            {
                return Assembly.LoadFrom(path);
            }
            catch (Exception ex) when (ex is BadImageFormatException || ex is FileLoadException || ex is IOException)
            {
                // A 64-bit assembly in a 32-bit host, or a missing dependency: let the CLR report it.
                return null;
            }
        }

        /// <summary>Stops resolving from the output folder.</summary>
        public void Dispose()
        {
            if (_disposed)
                return;

            AppDomain.CurrentDomain.AssemblyResolve -= _handler;
            _disposed = true;
        }
    }
}
