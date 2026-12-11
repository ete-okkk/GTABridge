using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace GTABridge.Designer.Core
{
    /// <summary>How the property grid orders the rows of the selected control.</summary>
    public enum DesignerPropertySort
    {
        /// <summary>Grouped by the category of each property (the default).</summary>
        Categorized,

        /// <summary>One flat list in alphabetical order.</summary>
        Alphabetical
    }

    /// <summary>
    /// Preferences of the designer window, persisted between sessions in a small
    /// <c>settings.ini</c> under <c>%APPDATA%\GTABridge\Designer</c>.
    /// </summary>
    /// <remarks>
    /// The file is deliberately plain <c>key=value</c> text: a user can edit it by hand, a bad
    /// value falls back to the default instead of breaking the window, and unknown keys written
    /// by a newer designer are ignored by an older one. The grid values are applied to the design
    /// surface through <see cref="DesignHost.ApplySettings"/>.
    /// </remarks>
    public sealed class DesignerSettings
    {
        /// <summary>File name used inside the designer folder.</summary>
        public const string FileName = "settings.ini";

        /// <summary>
        /// Environment variable that points the designer at a different settings file. It is
        /// useful for a portable install and for the automated GUI checks.
        /// </summary>
        public const string PathVariable = "GTABRIDGE_DESIGNER_SETTINGS";

        /// <summary>Build configuration for the next build (<c>Debug</c> or <c>Release</c>).</summary>
        public string Configuration { get; set; } = "Debug";

        /// <summary>Order of the property grid rows.</summary>
        public DesignerPropertySort PropertySort { get; set; } = DesignerPropertySort.Categorized;

        /// <summary>Ask whether to save when the window is closed with unsaved changes.</summary>
        public bool ConfirmSaveOnClose { get; set; } = true;

        /// <summary>Run the form handlers in the preview instead of swallowing the input.</summary>
        public bool RunHandlersInPreview { get; set; } = true;

        /// <summary>Draw the alignment grid on the design surface.</summary>
        public bool ShowGrid { get; set; } = true;

        /// <summary>Snap the controls to the grid while moving and resizing.</summary>
        public bool SnapToGrid { get; set; } = true;

        /// <summary>Grid step in pixels (both axes).</summary>
        public int GridSize { get; set; } = 8;

        /// <summary>Show the snap lines that align a control with its siblings.</summary>
        public bool SnapLines { get; set; } = true;

        /// <summary>Show the smart tag glyph in the top right corner of the controls.</summary>
        public bool SmartTags { get; set; } = false;

        /// <summary>Remember the window position, size and splitter widths between sessions.</summary>
        public bool RememberWindowLayout { get; set; } = true;

        /// <summary>Saved window X, or 0 when no layout was stored.</summary>
        public int WindowLeft { get; set; }

        /// <summary>Saved window Y, or 0 when no layout was stored.</summary>
        public int WindowTop { get; set; }

        /// <summary>Saved window width, or 0 when no layout was stored.</summary>
        public int WindowWidth { get; set; }

        /// <summary>Saved window height, or 0 when no layout was stored.</summary>
        public int WindowHeight { get; set; }

        /// <summary>Whether the window was maximized when it was closed.</summary>
        public bool WindowMaximized { get; set; }

        /// <summary>Saved width of the toolbox panel, or 0 when it was not stored.</summary>
        public int ToolboxWidth { get; set; }

        /// <summary>Saved width of the properties panel, or 0 when it was not stored.</summary>
        public int PropertiesWidth { get; set; }

        /// <summary>Whether a complete window rectangle was stored.</summary>
        public bool HasWindowLayout
        {
            get { return WindowWidth > 0 && WindowHeight > 0; }
        }

        /// <summary>
        /// Path the window reads and writes. <see cref="PathVariable"/> overrides it, which keeps
        /// the automated checks (and a portable copy of the zip) away from the real profile.
        /// </summary>
        public static string GetDefaultPath()
        {
            string overridden = Environment.GetEnvironmentVariable(PathVariable);
            if (!string.IsNullOrWhiteSpace(overridden))
                return overridden.Trim();

            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "GTABridge", "Designer", FileName);
        }

        /// <summary>
        /// Reads <paramref name="path"/>. A missing file, an unreadable one or a malformed value
        /// never throws: the designer is a tool, it has to open with usable defaults.
        /// </summary>
        public static DesignerSettings Load(string path)
        {
            DesignerSettings settings = new DesignerSettings();
            if (string.IsNullOrWhiteSpace(path))
                return settings;

            string full;
            try
            {
                full = Path.GetFullPath(path);
            }
            catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException || ex is PathTooLongException)
            {
                return settings;
            }

            try
            {
                if (File.Exists(full))
                {
                    foreach (string line in File.ReadAllLines(full))
                        settings.ReadLine(line);
                }
            }
            catch (IOException)
            {
                // A locked or half-written file: keep the defaults.
            }
            catch (UnauthorizedAccessException)
            {
            }
            catch (System.Security.SecurityException)
            {
            }

            settings.Normalize();
            return settings;
        }

        /// <summary>Writes the settings, creating the folder when it does not exist.</summary>
        /// <exception cref="IOException">The file could not be written.</exception>
        /// <exception cref="UnauthorizedAccessException">The file could not be written.</exception>
        public void Save(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("No settings path was given.", nameof(path));

            Normalize();

            string full = Path.GetFullPath(path);
            string directory = Path.GetDirectoryName(full);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            // Write to a sibling and swap, so a crash in the middle never leaves a truncated
            // settings file that the next start would read as "everything default".
            string temporary = full + ".tmp";
            File.WriteAllLines(temporary, ToLines(), new UTF8Encoding(false));
            if (File.Exists(full))
            {
                try
                {
                    File.Replace(temporary, full, null);
                }
                catch (Exception ex) when (ex is IOException || ex is PlatformNotSupportedException)
                {
                    // File.Replace is not available on every volume (a network share, for
                    // example); copy over instead. A real failure still propagates.
                    File.Copy(temporary, full, true);
                    File.Delete(temporary);
                }
            }
            else
            {
                File.Move(temporary, full);
            }
        }

        /// <summary>Independent copy, used by the settings dialog for its Cancel path.</summary>
        public DesignerSettings Clone()
        {
            return (DesignerSettings)MemberwiseClone();
        }

        /// <summary>Puts every preference back to the value a fresh install has.</summary>
        public void ResetToDefaults()
        {
            Configuration = "Debug";
            PropertySort = DesignerPropertySort.Categorized;
            ConfirmSaveOnClose = true;
            RunHandlersInPreview = true;
            ShowGrid = true;
            SnapToGrid = true;
            GridSize = 8;
            SnapLines = true;
            SmartTags = false;
            RememberWindowLayout = true;
            WindowLeft = 0;
            WindowTop = 0;
            WindowWidth = 0;
            WindowHeight = 0;
            WindowMaximized = false;
            ToolboxWidth = 0;
            PropertiesWidth = 0;
        }

        /// <summary>
        /// Replaces the values a corrupt or hand-edited file could leave out of range. A window
        /// rectangle that is too small is discarded instead of clamped, because starting at
        /// 640×480 in the top-left corner is not what the file asked for.
        /// </summary>
        public void Normalize()
        {
            if (!string.Equals(Configuration, "Debug", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(Configuration, "Release", StringComparison.OrdinalIgnoreCase))
            {
                Configuration = "Debug";
            }
            else
            {
                Configuration = string.Equals(Configuration, "Release", StringComparison.OrdinalIgnoreCase)
                    ? "Release"
                    : "Debug";
            }

            if (!Enum.IsDefined(typeof(DesignerPropertySort), PropertySort))
                PropertySort = DesignerPropertySort.Categorized;

            GridSize = Clamp(GridSize, 2, 64);

            WindowWidth = WindowWidth < 640 ? 0 : Math.Min(WindowWidth, 10000);
            WindowHeight = WindowHeight < 480 ? 0 : Math.Min(WindowHeight, 10000);
            if (!HasWindowLayout)
            {
                WindowLeft = 0;
                WindowTop = 0;
                WindowMaximized = false;
            }

            ToolboxWidth = ToolboxWidth < 120 ? 0 : Math.Min(ToolboxWidth, 800);
            PropertiesWidth = PropertiesWidth < 160 ? 0 : Math.Min(PropertiesWidth, 1000);
        }

        private void ReadLine(string line)
        {
            if (line == null)
                return;

            line = line.Trim();
            if (line.Length == 0 || line[0] == '#' || line[0] == ';')
                return;

            int split = line.IndexOf('=');
            if (split <= 0)
                return;

            string key = line.Substring(0, split).Trim();
            string value = line.Substring(split + 1).Trim();

            switch (key.ToLowerInvariant())
            {
                case "configuration":
                    Configuration = value;
                    break;
                case "propertysort":
                    DesignerPropertySort sort;
                    if (Enum.TryParse(value, true, out sort) &&
                        Enum.IsDefined(typeof(DesignerPropertySort), sort))
                    {
                        PropertySort = sort;
                    }
                    break;
                case "confirmsaveonclose":
                    ConfirmSaveOnClose = ParseBool(value, ConfirmSaveOnClose);
                    break;
                case "runhandlersinpreview":
                    RunHandlersInPreview = ParseBool(value, RunHandlersInPreview);
                    break;
                case "showgrid":
                    ShowGrid = ParseBool(value, ShowGrid);
                    break;
                case "snaptogrid":
                    SnapToGrid = ParseBool(value, SnapToGrid);
                    break;
                case "gridsize":
                    GridSize = ParseInt(value, GridSize);
                    break;
                case "snaplines":
                    SnapLines = ParseBool(value, SnapLines);
                    break;
                case "smarttags":
                    SmartTags = ParseBool(value, SmartTags);
                    break;
                case "rememberwindowlayout":
                    RememberWindowLayout = ParseBool(value, RememberWindowLayout);
                    break;
                case "windowleft":
                    WindowLeft = ParseInt(value, WindowLeft);
                    break;
                case "windowtop":
                    WindowTop = ParseInt(value, WindowTop);
                    break;
                case "windowwidth":
                    WindowWidth = ParseInt(value, WindowWidth);
                    break;
                case "windowheight":
                    WindowHeight = ParseInt(value, WindowHeight);
                    break;
                case "windowmaximized":
                    WindowMaximized = ParseBool(value, WindowMaximized);
                    break;
                case "toolboxwidth":
                    ToolboxWidth = ParseInt(value, ToolboxWidth);
                    break;
                case "propertieswidth":
                    PropertiesWidth = ParseInt(value, PropertiesWidth);
                    break;
            }
        }

        private IEnumerable<string> ToLines()
        {
            yield return "# GTABridge Designer settings";
            yield return "# Edit by hand or through File > Settings in the designer.";
            yield return "Configuration=" + Configuration;
            yield return "PropertySort=" + PropertySort;
            yield return "ConfirmSaveOnClose=" + Bool(ConfirmSaveOnClose);
            yield return "RunHandlersInPreview=" + Bool(RunHandlersInPreview);
            yield return "ShowGrid=" + Bool(ShowGrid);
            yield return "SnapToGrid=" + Bool(SnapToGrid);
            yield return "GridSize=" + GridSize.ToString(CultureInfo.InvariantCulture);
            yield return "SnapLines=" + Bool(SnapLines);
            yield return "SmartTags=" + Bool(SmartTags);
            yield return "RememberWindowLayout=" + Bool(RememberWindowLayout);
            yield return "WindowLeft=" + WindowLeft.ToString(CultureInfo.InvariantCulture);
            yield return "WindowTop=" + WindowTop.ToString(CultureInfo.InvariantCulture);
            yield return "WindowWidth=" + WindowWidth.ToString(CultureInfo.InvariantCulture);
            yield return "WindowHeight=" + WindowHeight.ToString(CultureInfo.InvariantCulture);
            yield return "WindowMaximized=" + Bool(WindowMaximized);
            yield return "ToolboxWidth=" + ToolboxWidth.ToString(CultureInfo.InvariantCulture);
            yield return "PropertiesWidth=" + PropertiesWidth.ToString(CultureInfo.InvariantCulture);
        }

        private static string Bool(bool value)
        {
            return value ? "true" : "false";
        }

        private static bool ParseBool(string value, bool fallback)
        {
            bool parsed;
            if (bool.TryParse((value ?? string.Empty).Trim(), out parsed))
                return parsed;

            switch ((value ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "1":
                case "yes":
                case "on":
                    return true;
                case "0":
                case "no":
                case "off":
                    return false;
                default:
                    return fallback;
            }
        }

        private static int ParseInt(string value, int fallback)
        {
            int parsed;
            return int.TryParse((value ?? string.Empty).Trim(), NumberStyles.Integer,
                CultureInfo.InvariantCulture, out parsed) ? parsed : fallback;
        }

        private static int Clamp(int value, int minimum, int maximum)
        {
            if (value < minimum)
                return minimum;
            return value > maximum ? maximum : value;
        }
    }
}
