namespace GTABridge.Designer.Core
{
    /// <summary>
    /// Where a built project put its assembly. The designer resolves the form types from this
    /// folder, so there is no Configuration dialog and no guessing of a <c>bin</c> path.
    /// </summary>
    public sealed class ProjectOutput
    {
        /// <summary>Creates the result of a successful build.</summary>
        public ProjectOutput(string projectPath, string configuration, string assemblyName, string targetPath)
        {
            ProjectPath = projectPath;
            Configuration = configuration;
            AssemblyName = assemblyName;
            TargetPath = targetPath;
        }

        /// <summary>Absolute path of the <c>*.csproj</c> that was built.</summary>
        public string ProjectPath { get; }

        /// <summary>Configuration that was built (<c>Debug</c> or <c>Release</c>).</summary>
        public string Configuration { get; }

        /// <summary>MSBuild <c>AssemblyName</c> of the project (for a plugin, usually <c>X.net</c>).</summary>
        public string AssemblyName { get; }

        /// <summary>Absolute path of the assembly MSBuild produced.</summary>
        public string TargetPath { get; }

        /// <summary>Folder that contains <see cref="TargetPath"/> and its dependencies.</summary>
        public string OutputDirectory
        {
            get
            {
                int slash = TargetPath.LastIndexOf('\\');
                return slash > 0 ? TargetPath.Substring(0, slash) : TargetPath;
            }
        }
    }
}
