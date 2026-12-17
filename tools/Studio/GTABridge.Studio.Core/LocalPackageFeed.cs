using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security;
using System.Text;

namespace GTABridge.Studio.Core
{
    /// <summary>
    /// Local folder with freshly packed GTABridge NuGet packages (<c>artifacts\</c> on the
    /// machine, next to the projects in <c>Documents\GTABridge</c>). Studio reads the versions
    /// from the file names so the catalog and the creation wizard see the newest build even
    /// before it is published on nuget.org.
    /// </summary>
    public sealed class LocalPackageFeed
    {
        /// <summary>Optional explicit artifacts folder (overrides the usual locations).</summary>
        public const string EnvironmentVariable = "GTABRIDGE_ARTIFACTS";

        private readonly string _directory;

        public LocalPackageFeed(string directory)
        {
            _directory = string.IsNullOrWhiteSpace(directory)
                ? null
                : Path.GetFullPath(directory.Trim().Trim('"'));
        }

        /// <summary>Folder this feed reads, or <c>null</c> when it was constructed without one.</summary>
        public string Directory
        {
            get { return _directory; }
        }

        public bool Exists
        {
            get { return !string.IsNullOrEmpty(_directory) && System.IO.Directory.Exists(_directory); }
        }

        /// <summary>Versions of <paramref name="packageId"/> present as <c>&lt;Id&gt;.&lt;ver&gt;.nupkg</c>.</summary>
        public IReadOnlyList<string> Versions(string packageId)
        {
            if (!Exists || string.IsNullOrWhiteSpace(packageId))
                return new string[0];

            string prefix = packageId + ".";
            var versions = new List<string>();
            try
            {
                foreach (string file in System.IO.Directory.GetFiles(_directory, "*.nupkg", SearchOption.TopDirectoryOnly))
                {
                    string name = Path.GetFileName(file);
                    if (!name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                        || !name.EndsWith(".nupkg", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    string version = name.Substring(
                        prefix.Length, name.Length - prefix.Length - ".nupkg".Length);
                    if (PackageVersions.IsValidSpec(version))
                        versions.Add(version);
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                return new string[0];
            }

            return PackageVersions.SortDescending(versions);
        }

        public IReadOnlyList<string> PluginVersions()
        {
            return Versions(PackageVersions.PackageId);
        }

        public IReadOnlyList<string> TemplateVersions()
        {
            return Versions(PackageVersions.TemplatePackageId);
        }

        public string LatestTemplateVersion()
        {
            return TemplateVersions().FirstOrDefault();
        }

        /// <summary>Path of the exact template package in this feed, or <c>null</c>.</summary>
        public string FindTemplateFile(string version)
        {
            if (!Exists || string.IsNullOrWhiteSpace(version))
                return null;

            string expected = PackageVersions.TemplatePackageId + "." + version.Trim() + ".nupkg";
            try
            {
                foreach (string file in System.IO.Directory.GetFiles(_directory, "*.nupkg", SearchOption.TopDirectoryOnly))
                {
                    if (string.Equals(Path.GetFileName(file), expected, StringComparison.OrdinalIgnoreCase))
                        return Path.GetFullPath(file);
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
            }

            return null;
        }

        /// <summary>The usual deliverables folder: <c>Documents\GTABridge\artifacts</c>.</summary>
        public static string DefaultArtifactsDirectory
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                    "GTABridge", "artifacts");
            }
        }

        /// <summary>
        /// Feed Studio should use: <c>GTABRIDGE_ARTIFACTS</c> when set, then
        /// <c>&lt;parent&gt;\artifacts</c> (the template's default <c>..\artifacts</c>) and finally
        /// the usual <c>Documents\GTABridge\artifacts</c>. Returns <c>null</c> when none exists.
        /// </summary>
        public static LocalPackageFeed ForProjectParent(string parentDirectory, bool includeDefault = true)
        {
            var candidates = new List<string>();
            string configured = Environment.GetEnvironmentVariable(EnvironmentVariable);
            if (!string.IsNullOrWhiteSpace(configured))
                candidates.Add(configured.Trim().Trim('"'));

            if (!string.IsNullOrWhiteSpace(parentDirectory))
            {
                try
                {
                    candidates.Add(Path.Combine(Path.GetFullPath(parentDirectory), "artifacts"));
                }
                catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException ||
                                           ex is PathTooLongException || ex is System.Security.SecurityException)
                {
                }
            }

            if (includeDefault)
                candidates.Add(DefaultArtifactsDirectory);

            foreach (string candidate in candidates)
            {
                var feed = new LocalPackageFeed(candidate);
                if (!feed.Exists)
                    continue;
                if (feed.PluginVersions().Count > 0 || feed.TemplateVersions().Count > 0)
                    return feed;
            }

            return null;
        }

        /// <summary>Feed used by catalogs that do not know the project parent yet.</summary>
        public static LocalPackageFeed ForDefaultLocation()
        {
            return ForProjectParent(null);
        }
    }

    /// <summary>
    /// Adds the local UiKit project to a newly created plugin. The default parent
    /// (<c>Documents\GTABridge</c>) has <c>UiKit\UiKit.csproj</c> next to the projects; referencing
    /// it makes the build produce the newest <c>UiKit.dll</c> in the project output, which is
    /// exactly where the designer loads its toolbox from and what Deploy copies to the game.
    /// </summary>
    public static class ProjectUiKit
    {
        /// <summary>Optional explicit path to <c>UiKit.csproj</c>.</summary>
        public const string EnvironmentVariable = "GTABRIDGE_UIKIT_PROJECT";

        public static string Find(string parentDirectory, bool includeDefault = true)
        {
            var candidates = new List<string>();
            string configured = Environment.GetEnvironmentVariable(EnvironmentVariable);
            if (!string.IsNullOrWhiteSpace(configured))
                candidates.Add(configured.Trim().Trim('"'));

            if (!string.IsNullOrWhiteSpace(parentDirectory))
            {
                try
                {
                    candidates.Add(Path.Combine(Path.GetFullPath(parentDirectory), "UiKit", "UiKit.csproj"));
                }
                catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException ||
                                           ex is PathTooLongException || ex is SecurityException)
                {
                }
            }

            if (includeDefault)
            {
                candidates.Add(Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                    "GTABridge", "UiKit", "UiKit.csproj"));
            }

            foreach (string candidate in candidates)
            {
                try
                {
                    string full = Path.GetFullPath(candidate);
                    if (File.Exists(full))
                        return full;
                }
                catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException ||
                                           ex is PathTooLongException || ex is SecurityException)
                {
                }
            }

            return null;
        }

        /// <summary>Relative include path for the .csproj, or absolute when on another drive.</summary>
        public static string IncludePath(string projectDirectory, string uiKitProjectPath)
        {
            string relative = Path.GetRelativePath(
                Path.GetFullPath(projectDirectory), Path.GetFullPath(uiKitProjectPath));
            return relative.Replace('/', '\\');
        }
    }
}
