using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using GTABridge.Studio.Core;
using Xunit;

namespace GTABridge.Studio.Tests
{
    public sealed class PackageVersionCatalogTests
    {
        [Fact]
        public void ParseIndex_reads_versions()
        {
            var versions = PackageVersionCatalog.ParseIndex(
                "{\"versions\":[\"1.0.0\",\"1.0.1\",\"1.1.0-beta\"]}");

            Assert.Equal(new[] { "1.0.0", "1.0.1", "1.1.0-beta" }, versions);
        }

        [Fact]
        public void ParseIndex_rejects_missing_versions_array()
        {
            Assert.Throws<StudioException>(() => PackageVersionCatalog.ParseIndex("{\"x\":1}"));
        }

        [Fact]
        public void Sorting_is_descending_and_prerelease_below_release()
        {
            var sorted = PackageVersions.SortDescending(
                new[] { "1.0.0", "1.0.1", "1.1.0", "1.1.0-rc.1", "1.2.0-beta" });

            Assert.Equal(
                new[] { "1.2.0-beta", "1.1.0", "1.1.0-rc.1", "1.0.1", "1.0.0" },
                sorted.ToArray());
        }

        [Fact]
        public void LatestOneX_skips_versions_of_other_majors_and_prereleases()
        {
            string latest = PackageVersions.LatestOneX(
                new[] { "2.0.0", "1.0.0", "1.0.1", "1.2.0-beta" });

            Assert.Equal("1.0.1", latest);
        }

        [Fact]
        public void Version_1_0_0_is_annotated_as_not_recommended()
        {
            Assert.True(PackageVersions.IsKnownBad("1.0.0"));
            Assert.False(PackageVersions.IsKnownBad("1.0.1"));
            Assert.Contains("no recomendada", PackageVersions.NoteFor("1.0.0"));
            Assert.Null(PackageVersions.NoteFor("1.0.1"));
        }

        [Fact]
        public void Valid_specs_accept_latest_wildcard_and_semver()
        {
            Assert.True(PackageVersions.IsValidSpec("1.*"));
            Assert.True(PackageVersions.IsValidSpec("1.0.1"));
            Assert.True(PackageVersions.IsValidSpec("1.1.0-beta.2"));
            Assert.False(PackageVersions.IsValidSpec("latest"));
            Assert.False(PackageVersions.IsValidSpec("1"));
            Assert.False(PackageVersions.IsValidSpec(string.Empty));
        }

        [Fact]
        public async Task Catalog_downloads_sorts_and_caches()
        {
            using (var temp = new TempDirectory())
            {
                string cache = temp.Combine("versions.json");
                var http = new HttpClient(StubHttpMessageHandler.Json(Fixtures.NuGetIndex));
                var catalog = new PackageVersionCatalog(http, cache);

                VersionCatalogResult result = await catalog.GetVersionsAsync();

                Assert.False(result.FromCache);
                Assert.Null(result.Warning);
                Assert.Equal("1.0.1", result.LatestOneX);
                Assert.Equal(new[] { "1.1.0-beta", "1.0.1", "1.0.0" }, result.Versions.ToArray());
                Assert.True(File.Exists(cache));
            }
        }

        [Fact]
        public async Task Catalog_falls_back_to_cache_when_offline()
        {
            using (var temp = new TempDirectory())
            {
                string cache = temp.Combine("versions.json");
                var online = new PackageVersionCatalog(
                    new HttpClient(StubHttpMessageHandler.Json(Fixtures.NuGetIndex)), cache);
                await online.GetVersionsAsync();

                var offline = new PackageVersionCatalog(
                    new HttpClient(StubHttpMessageHandler.Failing()), cache);

                VersionCatalogResult result = await offline.GetVersionsAsync();

                Assert.True(result.FromCache);
                Assert.Contains("Sin conexion", result.Warning);
                Assert.Equal("1.0.1", result.LatestOneX);
            }
        }

        [Fact]
        public async Task Catalog_without_cache_reports_clear_error()
        {
            using (var temp = new TempDirectory())
            {
                var catalog = new PackageVersionCatalog(
                    new HttpClient(StubHttpMessageHandler.Failing()), temp.Combine("versions.json"));

                StudioException error = await Assert.ThrowsAsync<StudioException>(
                    () => catalog.GetVersionsAsync());

                Assert.Contains("api.nuget.org", error.Message);
            }
        }

        [Fact]
        public async Task Catalog_merges_the_local_artifacts_versions()
        {
            using (var temp = new TempDirectory())
            {
                string artifacts = temp.Combine("artifacts");
                temp.WriteFile("artifacts/GTABridge.VC.1.6.0.nupkg", "zip");
                temp.WriteFile("artifacts/GTABridge.VC.1.7.0-beta.nupkg", "zip");
                temp.WriteFile("artifacts/GTABridge.VC.1.5.0.nupkg", "zip");
                temp.WriteFile("artifacts/GTABridge.VC.Templates.1.6.0.nupkg", "zip");
                var catalog = new PackageVersionCatalog(
                    new HttpClient(StubHttpMessageHandler.Json(Fixtures.NuGetIndex)),
                    temp.Combine("versions.json"), artifacts);

                VersionCatalogResult result = await catalog.GetVersionsAsync();

                Assert.Equal("1.6.0", result.LatestOneX);
                Assert.Contains("1.6.0", result.Versions);
                Assert.Contains("1.0.1", result.Versions);
                Assert.Equal(artifacts, new LocalPackageFeed(artifacts).Directory);
                Assert.Equal("1.6.0", new LocalPackageFeed(artifacts).LatestTemplateVersion());
            }
        }

        [Fact]
        public async Task Catalog_offline_falls_back_to_local_artifacts_without_cache()
        {
            using (var temp = new TempDirectory())
            {
                string artifacts = temp.Combine("artifacts");
                temp.WriteFile("artifacts/GTABridge.VC.1.6.0.nupkg", "zip");
                var catalog = new PackageVersionCatalog(
                    new HttpClient(StubHttpMessageHandler.Failing()),
                    temp.Combine("versions.json"), artifacts);

                VersionCatalogResult result = await catalog.GetVersionsAsync();

                Assert.Equal("1.6.0", result.LatestOneX);
                Assert.False(result.FromCache);
                Assert.Contains("locales", result.Warning);
            }
        }
    }
}
