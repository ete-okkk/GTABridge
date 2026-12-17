using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using GTABridge.DevConsole.Core.Protocol;

namespace GTABridge.DevConsole.Core.Session
{
    /// <summary>Resolved artifact link (plugin-published or crash folder) for UI/export.</summary>
    public sealed class ArtifactLink
    {
        public string Kind { get; set; } = "file";
        public string Id { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
        public string Path { get; set; } = string.Empty;
        public string Source { get; set; } = "plugin";
        public bool Exists { get; set; }
        public bool IsDirectory { get; set; }
        public long SizeBytes { get; set; }
        public DateTime ModifiedUtc { get; set; }
        public string[] Files { get; set; } = Array.Empty<string>();

        public string DisplayLabel => string.IsNullOrEmpty(Label) ? Path : Label;
    }

    /// <summary>
    /// Finds crash folders and safe-to-open files, and extracts local file paths referenced
    /// in timeline messages. Opening is restricted to directories and allow-listed document/
    /// image/dump/archive extensions; executables and scripts are never opened by the viewer.
    /// </summary>
    public static class ArtifactScanner
    {
        public const int MaxCrashFolders = 32;

        private static readonly HashSet<string> AllowedExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".png", ".jpg", ".jpeg", ".bmp", ".gif", ".webp",
            ".log", ".txt", ".dmp", ".json", ".html", ".htm", ".md", ".xml", ".csv", ".zip"
        };

        private static readonly Regex PathPattern = new Regex(
            @"[A-Za-z]:\\[^""'\r\n<>|]+?\.(?:png|jpe?g|bmp|gif|webp|log|txt|dmp|json|html?|md|xml|csv|zip)\b",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        public static IReadOnlyList<string> AllowedOpenExtensions
        {
            get
            {
                var list = AllowedExtensions.ToList();
                list.Sort(StringComparer.OrdinalIgnoreCase);
                return list;
            }
        }

        public static bool IsAllowedExtension(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return false;
            try
            {
                string ext = Path.GetExtension(path.Trim());
                return !string.IsNullOrEmpty(ext) && AllowedExtensions.Contains(ext);
            }
            catch (ArgumentException)
            {
                return false;
            }
        }

        /// <summary>True only for an existing directory or an existing file with an allowed extension.</summary>
        public static bool IsOpenAllowed(string path)
        {
            string full;
            if (!TryNormalizeExisting(path, out full))
                return false;
            try
            {
                if (Directory.Exists(full))
                    return true;
                return File.Exists(full) && IsAllowedExtension(full);
            }
            catch (Exception)
            {
                return false;
            }
        }

        public static bool TryNormalizeExisting(string path, out string fullPath)
        {
            fullPath = null;
            if (string.IsNullOrWhiteSpace(path))
                return false;
            try
            {
                string trimmed = path.Trim().Trim('"');
                if (!Path.IsPathRooted(trimmed))
                    return false;
                string full = Path.GetFullPath(trimmed);
                if (Directory.Exists(full) || File.Exists(full))
                {
                    fullPath = full;
                    return true;
                }
            }
            catch (Exception)
            {
            }
            return false;
        }

        /// <summary>
        /// Scans a log directory for <c>crash-*</c> folders (newest first), with their file names.
        /// Never throws; a missing/unreadable directory returns an empty array.
        /// </summary>
        public static ArtifactLink[] FindCrashLinks(string logsDirectory)
        {
            if (string.IsNullOrWhiteSpace(logsDirectory))
                return Array.Empty<ArtifactLink>();

            try
            {
                string root = Path.GetFullPath(logsDirectory.Trim().Trim('"'));
                if (!Directory.Exists(root))
                    return Array.Empty<ArtifactLink>();

                var folders = new List<DirectoryInfo>();
                foreach (string dir in Directory.GetDirectories(root, "crash-*", SearchOption.TopDirectoryOnly))
                {
                    try
                    {
                        var info = new DirectoryInfo(dir);
                        if ((info.Attributes & FileAttributes.Directory) != 0)
                            folders.Add(info);
                    }
                    catch (Exception)
                    {
                    }
                }
                folders.Sort((a, b) => b.LastWriteTimeUtc.CompareTo(a.LastWriteTimeUtc));
                if (folders.Count > MaxCrashFolders)
                    folders.RemoveRange(MaxCrashFolders, folders.Count - MaxCrashFolders);

                var links = new ArtifactLink[folders.Count];
                for (int i = 0; i < folders.Count; i++)
                {
                    DirectoryInfo folder = folders[i];
                    var files = new List<string>();
                    try
                    {
                        foreach (string file in Directory.GetFiles(folder.FullName))
                            files.Add(Path.GetFileName(file));
                    }
                    catch (Exception)
                    {
                    }
                    files.Sort(StringComparer.OrdinalIgnoreCase);
                    links[i] = new ArtifactLink
                    {
                        Kind = "crash",
                        Id = folder.Name,
                        Label = folder.Name,
                        Path = folder.FullName,
                        Source = "crash",
                        Exists = true,
                        IsDirectory = true,
                        ModifiedUtc = folder.LastWriteTimeUtc,
                        Files = files.ToArray()
                    };
                }
                return links;
            }
            catch (Exception)
            {
                return Array.Empty<ArtifactLink>();
            }
        }

        /// <summary>Resolves plugin-published artifacts against the filesystem (status only).</summary>
        public static ArtifactLink FromPlugin(ArtifactInfo info)
        {
            var link = new ArtifactLink
            {
                Kind = info != null && !string.IsNullOrEmpty(info.Kind) ? info.Kind : "file",
                Id = info != null ? info.Id ?? string.Empty : string.Empty,
                Label = info != null ? info.Label ?? string.Empty : string.Empty,
                Path = info != null ? info.Path ?? string.Empty : string.Empty,
                Source = "plugin"
            };
            if (info == null || string.IsNullOrWhiteSpace(info.Path))
                return link;

            try
            {
                string full = Path.GetFullPath(info.Path.Trim());
                link.Path = full;
                if (Directory.Exists(full))
                {
                    link.Exists = true;
                    link.IsDirectory = true;
                    link.ModifiedUtc = Directory.GetLastWriteTimeUtc(full);
                }
                else if (File.Exists(full))
                {
                    link.Exists = true;
                    var file = new FileInfo(full);
                    link.SizeBytes = file.Length;
                    link.ModifiedUtc = file.LastWriteTimeUtc;
                }
            }
            catch (Exception)
            {
            }
            return link;
        }

        public static ArtifactLink[] Collect(StateMessage state, string logsDirectory)
        {
            var list = new List<ArtifactLink>();
            list.AddRange(FindCrashLinks(logsDirectory));
            if (state != null && state.Artifacts != null)
            {
                foreach (ArtifactInfo item in state.Artifacts)
                {
                    if (item != null)
                        list.Add(FromPlugin(item));
                }
            }
            return list.ToArray();
        }

        /// <summary>Extracts absolute local file paths with known extensions from a timeline entry.</summary>
        public static string[] ExtractPathLinks(HistoryEntry entry)
        {
            if (entry == null)
                return Array.Empty<string>();
            string text = (entry.Message ?? string.Empty) + "\n" + (entry.Detail ?? string.Empty);
            return ExtractPathLinks(text);
        }

        public static string[] ExtractPathLinks(string text)
        {
            if (string.IsNullOrEmpty(text))
                return Array.Empty<string>();
            var found = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (Match match in PathPattern.Matches(text))
            {
                string candidate = match.Value.Trim().TrimEnd('.', ',', ';', ')', ']');
                if (candidate.Length == 0 || !seen.Add(candidate))
                    continue;
                found.Add(candidate);
            }
            return found.ToArray();
        }
    }
}
