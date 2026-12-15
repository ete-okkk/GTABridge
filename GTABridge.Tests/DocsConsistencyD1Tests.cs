using System;
using System.IO;
using System.Linq;
using System.Reflection;
using GTABridge.Gameplay;
using GTABridge.ViceCity;
using Xunit;

namespace GTABridge.Tests
{
    /// <summary>
    /// Pure checks for P2 D1: docs and wrapper surface agree on the player ceiling opcodes
    /// (055E/055F), SET_FREE_HEALTH_CARE (0414), the generated ClearFollowPath and the coverage
    /// notes for CHud and CTheScripts.StartNewScript(string). No native call is made.
    /// </summary>
    public class DocsConsistencyD1Tests
    {
        private static string FindRepoFile(string relativePath)
        {
            string directory = AppContext.BaseDirectory;
            while (directory != null &&
                   !File.Exists(Path.Combine(directory, relativePath)))
            {
                directory = Path.GetDirectoryName(directory);
            }

            Assert.NotNull(directory);
            return File.ReadAllText(Path.Combine(directory, relativePath));
        }

        [Fact]
        public void PlayerTableListsTheRealOpcodes()
        {
            foreach (string file in new[] { "docs/comandos-gameplay.md", "docs/en/comandos-gameplay.md" })
            {
                string text = FindRepoFile(file);
                Assert.Contains("| `SetFreeHealthCare(bool)` | `0414` |", text);
                Assert.Contains("| `IncreaseMaxHealth(int)` / `IncreaseMaxArmor(int)` | `055E` / `055F` |", text);
                Assert.DoesNotContain("IncreaseMaxArmour", text);
                Assert.DoesNotContain("`055F` / `0560`", text);
                Assert.Contains("CPlayerInfo.MaxHealth", text);
            }
        }

        [Fact]
        public void SannyAttributesMatchTheDocumentedValues()
        {
            AssertOpcode(typeof(Player), "IncreaseMaxHealth", 0x055E);
            AssertOpcode(typeof(Player), "IncreaseMaxArmor", 0x055F);
            AssertOpcode(typeof(Player), "SetFreeHealthCare", 0x0414);
            AssertOpcode(typeof(Ped), "ClearFollowPath", 0x0549);
        }

        private static void AssertOpcode(Type type, string methodName, int expected)
        {
            MethodInfo method = type.GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance);
            Assert.NotNull(method);
            SannyAttribute attribute = method
                .GetCustomAttributes(typeof(SannyAttribute), false)
                .Cast<SannyAttribute>()
                .FirstOrDefault();
            Assert.NotNull(attribute);
            Assert.Equal(expected, attribute.Opcode);
        }

        [Fact]
        public void PlayerCeilingsAreReadOnlyAndCPlayerInfoProvidesTheSetters()
        {
            PropertyInfo maxHealth = typeof(Player).GetProperty("MaxHealth",
                BindingFlags.Public | BindingFlags.Instance);
            PropertyInfo maxArmour = typeof(Player).GetProperty("MaxArmour",
                BindingFlags.Public | BindingFlags.Instance);
            Assert.NotNull(maxHealth);
            Assert.NotNull(maxArmour);
            Assert.Equal(typeof(int), maxHealth.PropertyType);
            Assert.Equal(typeof(int), maxArmour.PropertyType);
            Assert.Null(maxHealth.GetSetMethod());
            Assert.Null(maxArmour.GetSetMethod());

            foreach (string name in new[] { "MaxHealth", "MaxArmour" })
            {
                PropertyInfo info = typeof(CPlayerInfo).GetProperty(name,
                    BindingFlags.Public | BindingFlags.Instance);
                Assert.NotNull(info);
                Assert.Equal(typeof(byte), info.PropertyType);
                Assert.NotNull(info.GetSetMethod());
            }

            string source = FindRepoFile("GTABridge/Gameplay/Player.cs");
            Assert.Contains("INCREASE_PLAYER_MAX_HEALTH", source);
            Assert.Contains("INCREASE_PLAYER_MAX_ARMOUR", source);
            Assert.Contains("CPlayerInfo.MaxHealth", source);
            Assert.DoesNotContain("no opcode sets it", source);
        }

        [Fact]
        public void CoverageNotesMentionClearFollowPathCHudAndStartNewScript()
        {
            foreach (string file in new[]
            {
                "docs/gameplay-implementacion.md",
                "docs/en/gameplay-implementacion.md"
            })
            {
                string text = FindRepoFile(file);
                Assert.Contains("ClearFollowPath` (`0549`, generado)", text.Replace("generated", "generado"));
                Assert.DoesNotContain("pendiente de exponer", text);
                Assert.DoesNotContain("pending exposure", text);
                Assert.Contains("StartNewScript(string)", text);
                Assert.Contains("CHud", text);
            }

            foreach (string file in new[] { "docs/cobertura-vc.md", "docs/en/cobertura-vc.md" })
            {
                string text = FindRepoFile(file);
                Assert.Contains("CHud", text);
                Assert.Contains("StartNewScript(string)", text);
                Assert.Contains("DoPathSearch", text);
                Assert.Contains("0x055E", text);
                Assert.Contains("0x055F", text);
            }
        }

        [Fact]
        public void StartNewScriptStringStillRejectsNamedEntryPoints()
        {
            NotSupportedException error = Assert.Throws<NotSupportedException>(
                () => CTheScripts.StartNewScript("MAIN"));
            Assert.Contains("StartNewScript(int", error.Message);
            Assert.NotNull(typeof(CHud).GetMethod("SetHelpMessage",
                BindingFlags.Public | BindingFlags.Static));
            Assert.NotNull(typeof(Ped).GetMethod("ClearFollowPath",
                BindingFlags.Public | BindingFlags.Instance));
        }
    }
}
