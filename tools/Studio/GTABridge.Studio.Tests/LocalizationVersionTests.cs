using System.Diagnostics;
using GTABridge.Studio.Core;
using Xunit;

namespace GTABridge.Studio.Tests
{
    /// <summary>
    /// The window title carries the real build version. Studio 0.4.0 shipped in its zip with a
    /// hardcoded "GTABridge Studio 0.3.0" title, which is what these checks prevent: the version
    /// is read from the assembly, never typed again.
    /// </summary>
    public sealed class LocalizationVersionTests
    {
        [Fact]
        public void AppTitle_uses_the_version_of_the_assembly()
        {
            string expected = Normalize(FileVersionInfo
                .GetVersionInfo(typeof(Localization).Assembly.Location).ProductVersion);

            Assert.Equal(expected, Localization.Version);
            Assert.Matches(@"^\d+\.\d+\.\d+", Localization.Version);
        }

        [Fact]
        public void AppTitle_is_the_same_in_both_languages_and_ends_with_the_version()
        {
            foreach (StudioLanguage language in new[] { StudioLanguage.Spanish, StudioLanguage.English })
            {
                string title = Localization.T("AppTitle", language) + " " + Localization.Version;
                Assert.Equal("GTABridge Studio " + Localization.Version, title);
            }
        }

        private static string Normalize(string version)
        {
            int metadata = version.IndexOf('+');
            return (metadata > 0 ? version.Substring(0, metadata) : version).Trim();
        }
    }
}
