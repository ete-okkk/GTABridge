using System;
using System.IO;
using GTABridge.Studio.Core;
using Xunit;

namespace GTABridge.Studio.Tests
{
    public sealed class ProjectStoreTests
    {
        [Fact]
        public void Roundtrip_keeps_settings_and_projects()
        {
            using (var temp = new TempDirectory())
            {
                string path = temp.Combine("projects.json");
                var store = new ProjectStore(path);
                var state = new StudioState();
                state.Settings.DefaultGameFolder = @"C:\Juegos\GTA VC";
                state.Settings.Editor = EditorKind.Zed;
                state.Settings.EditorPath = @"C:\Herramientas\Zed\zed.exe";
                state.Settings.ShowConsole = true;
                state.Settings.LastKnownVersions.Add("1.0.1");
                state.Projects.Add(new ProjectEntry
                {
                    Name = "MiPlugin",
                    CsprojPath = temp.Combine("MiPlugin", "MiPlugin.csproj"),
                    LastBuildUtc = new DateTimeOffset(2026, 12, 5, 17, 28, 25, TimeSpan.Zero)
                });

                store.Save(state);
                string warning;
                StudioState loaded = store.Load(out warning);

                Assert.Null(warning);
                Assert.Equal(@"C:\Juegos\GTA VC", loaded.Settings.DefaultGameFolder);
                Assert.Equal(EditorKind.Zed, loaded.Settings.Editor);
                Assert.Equal(@"C:\Herramientas\Zed\zed.exe", loaded.Settings.EditorPath);
                Assert.True(loaded.Settings.ShowConsole);
                Assert.Single(loaded.Settings.LastKnownVersions);
                Assert.Single(loaded.Projects);
                Assert.Equal("MiPlugin", loaded.Projects[0].Name);
                Assert.NotNull(loaded.Projects[0].LastBuildUtc);
            }
        }

        [Fact]
        public void Old_json_without_editor_path_still_loads()
        {
            using (var temp = new TempDirectory())
            {
                string path = temp.WriteFile("projects.json",
                    "{ \"settings\": { \"editor\": \"vsCode\" }, \"projects\": [] }");
                var store = new ProjectStore(path);

                string warning;
                StudioState state = store.Load(out warning);

                Assert.Null(warning);
                Assert.Equal(EditorKind.VsCode, state.Settings.Editor);
                Assert.Equal(string.Empty, state.Settings.EditorPath);
            }
        }

        [Fact]
        public void Corrupt_json_is_backed_up_and_defaults_are_used()
        {
            using (var temp = new TempDirectory())
            {
                string path = temp.WriteFile("projects.json", "{ esto no es json");
                var store = new ProjectStore(path);

                string warning;
                StudioState state = store.Load(out warning);

                Assert.NotNull(warning);
                Assert.Contains("projects.json.bad", warning);
                Assert.Empty(state.Projects);
                Assert.True(File.Exists(path + ".bad"));
                Assert.False(File.Exists(path));
            }
        }

        [Fact]
        public void Missing_file_returns_empty_state_without_warning()
        {
            using (var temp = new TempDirectory())
            {
                var store = new ProjectStore(temp.Combine("projects.json"));
                string warning;
                StudioState state = store.Load(out warning);

                Assert.Null(warning);
                Assert.NotNull(state.Settings);
                Assert.Empty(state.Projects);
            }
        }

        [Fact]
        public void Upsert_deduplicates_by_path_ignoring_case()
        {
            using (var temp = new TempDirectory())
            {
                var store = new ProjectStore(temp.Combine("projects.json"));
                var state = new StudioState();
                string csproj = temp.Combine("MiPlugin", "MiPlugin.csproj");

                store.Upsert(state, new ProjectEntry { Name = "A", CsprojPath = csproj });
                store.Upsert(state, new ProjectEntry
                {
                    Name = "B",
                    CsprojPath = csproj.ToUpperInvariant(),
                    LastBuildUtc = DateTimeOffset.UtcNow
                });

                Assert.Single(state.Projects);
                Assert.Equal("B", state.Projects[0].Name);
                Assert.NotNull(state.Projects[0].LastBuildUtc);
            }
        }

        [Fact]
        public void Remove_deletes_only_the_matching_entry()
        {
            using (var temp = new TempDirectory())
            {
                var store = new ProjectStore(temp.Combine("projects.json"));
                var state = new StudioState();
                store.Upsert(state, new ProjectEntry { Name = "A", CsprojPath = temp.Combine("A", "A.csproj") });
                store.Upsert(state, new ProjectEntry { Name = "B", CsprojPath = temp.Combine("B", "B.csproj") });

                Assert.True(store.Remove(state, temp.Combine("A", "A.csproj")));
                Assert.False(store.Remove(state, temp.Combine("A", "A.csproj")));
                Assert.Single(state.Projects);
                Assert.Equal("B", state.Projects[0].Name);
            }
        }

        [Fact]
        public void Pending_create_roundtrips_and_deletes()
        {
            using (var temp = new TempDirectory())
            {
                string path = temp.Combine("pending-create.json");
                var store = new PendingCreateStore(path);
                var request = new CreatePluginRequest
                {
                    Name = "MiPlugin",
                    Author = "Yo",
                    ParentDirectory = temp.Combine("projects"),
                    GameFolder = @"C:\Juegos\GTA VC",
                    VersionSpec = "1.0.1"
                };

                store.Save(request);
                CreatePluginRequest loaded = store.Load();

                Assert.Equal("MiPlugin", loaded.Name);
                Assert.Equal("Yo", loaded.Author);
                Assert.Equal("1.0.1", loaded.VersionSpec);

                store.Delete();
                Assert.False(File.Exists(path));
            }
        }
    }
}
