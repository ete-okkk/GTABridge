namespace GTABridge.Designer.Core
{
    /// <summary>What the process has to do after reading the command line.</summary>
    public enum DesignerMode
    {
        /// <summary>Open the design window with the requested target (or without one).</summary>
        Design,

        /// <summary>Print the usage text and exit.</summary>
        Help,

        /// <summary>Print the version and exit.</summary>
        Version
    }

    /// <summary>
    /// The command line, already validated. The designer receives the project and the form
    /// explicitly: it never asks for a configuration or guesses a <c>bin</c> folder, which is
    /// the main source of friction of the previous designer.
    /// </summary>
    public sealed class DesignerOptions
    {
        private DesignerOptions(DesignerMode mode, string projectPath, string formPath, string configuration,
            bool configurationSpecified, string newFormName = null, string newFormFolder = null)
        {
            Mode = mode;
            ProjectPath = projectPath;
            FormPath = formPath;
            Configuration = configuration;
            ConfigurationSpecified = configurationSpecified;
            NewFormName = newFormName;
            NewFormFolder = newFormFolder;
        }

        /// <summary>What the process has to do.</summary>
        public DesignerMode Mode { get; }

        /// <summary>
        /// Plugin or test project (<c>*.csproj</c>) whose output provides the form types, or
        /// <c>null</c> when the window was opened without a target.
        /// </summary>
        public string ProjectPath { get; }

        /// <summary>The <c>*.Designer.cs</c> file to open, or <c>null</c> when none was given.</summary>
        public string FormPath { get; }

        /// <summary>Build configuration used by the project host (<c>Debug</c> or <c>Release</c>).</summary>
        public string Configuration { get; }

        /// <summary>
        /// Whether <c>--configuration</c> was passed. When it was not, the window uses the value
        /// stored in <see cref="DesignerSettings"/>.
        /// </summary>
        public bool ConfigurationSpecified { get; }

        /// <summary>Whether a project and a form were supplied.</summary>
        public bool HasTarget
        {
            get { return ProjectPath != null && FormPath != null; }
        }

        /// <summary>
        /// Class name of a form to create before the project is built (<c>--new-form</c>), or
        /// <c>null</c>. The designer writes the pair and opens it, so a new form needs no manual
        /// file authoring.
        /// </summary>
        public string NewFormName { get; }

        /// <summary>Folder for the new form, or <c>null</c> for the project folder.</summary>
        public string NewFormFolder { get; }

        /// <summary>Whether the session starts by creating a form.</summary>
        public bool HasNewForm
        {
            get { return !string.IsNullOrEmpty(NewFormName); }
        }

        internal static DesignerOptions ForDesign(string projectPath, string formPath, string configuration,
            bool configurationSpecified, string newFormName = null, string newFormFolder = null)
        {
            return new DesignerOptions(DesignerMode.Design, projectPath, formPath, configuration,
                configurationSpecified, newFormName, newFormFolder);
        }

        internal static DesignerOptions ForHelp()
        {
            return new DesignerOptions(DesignerMode.Help, null, null, "Debug", false);
        }

        internal static DesignerOptions ForVersion()
        {
            return new DesignerOptions(DesignerMode.Version, null, null, "Debug", false);
        }
    }
}
