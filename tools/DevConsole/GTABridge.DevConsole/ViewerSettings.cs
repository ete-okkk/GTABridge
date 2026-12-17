using System;
using System.IO;
using System.Text;
using System.Text.Json;

namespace GTABridge.DevConsole
{
    /// <summary>
    /// Small persisted viewer preferences (%LOCALAPPDATA%\GTABridge\DevConsole\settings.json):
    /// theme and Unicode glyph preference. CLI arguments always win over saved values.
    /// </summary>
    public sealed class ViewerSettings
    {
        public string Theme { get; set; } = "dark";
        public bool Unicode { get; set; } = true;

        public static string SettingsPath
        {
            get
            {
                string baseDir = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                if (string.IsNullOrEmpty(baseDir))
                    baseDir = Path.GetTempPath();
                return Path.Combine(baseDir, "GTABridge", "DevConsole", "settings.json");
            }
        }

        public static ViewerSettings Load()
        {
            try
            {
                string path = SettingsPath;
                if (!File.Exists(path))
                    return new ViewerSettings();
                using (JsonDocument document = JsonDocument.Parse(File.ReadAllText(path)))
                {
                    JsonElement root = document.RootElement;
                    var settings = new ViewerSettings();
                    JsonElement value;
                    if (root.TryGetProperty("theme", out value) && value.ValueKind == JsonValueKind.String)
                    {
                        string theme = value.GetString();
                        if (string.Equals(theme, "light", StringComparison.OrdinalIgnoreCase))
                            settings.Theme = "light";
                        else
                            settings.Theme = "dark";
                    }
                    if (root.TryGetProperty("unicode", out value) &&
                        (value.ValueKind == JsonValueKind.True || value.ValueKind == JsonValueKind.False))
                        settings.Unicode = value.GetBoolean();
                    return settings;
                }
            }
            catch
            {
                return new ViewerSettings();
            }
        }

        public void Save()
        {
            try
            {
                string path = SettingsPath;
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir))
                    Directory.CreateDirectory(dir);
                string json = "{\"theme\":\"" + (Theme == "light" ? "light" : "dark") +
                    "\",\"unicode\":" + (Unicode ? "true" : "false") + "}";
                File.WriteAllText(path, json, new UTF8Encoding(false));
            }
            catch
            {
                // Preferences are optional; never break exit because of them.
            }
        }
    }
}
