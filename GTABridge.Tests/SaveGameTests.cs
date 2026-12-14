using System;
using System.IO;
using System.Text;
using GTABridge.Gameplay;
using Xunit;

namespace GTABridge.Tests
{
    /// <summary>
    /// Save-slot description (11.3): the pure save-file reader/patcher verifies the block
    /// chain and checksum, rewrites the 0x30-byte UTF-16LE description and recomputes the
    /// additive trailer. The live slot table and the SaveSlot hook run in game
    /// (<c>11.3-save-title</c>).
    /// </summary>
    public class SaveGameTests
    {
        private static byte[] BuildSave(string title)
        {
            byte[] block0 = new byte[0x40];
            byte[] encoded = Encoding.Unicode.GetBytes(title);
            Array.Copy(encoded, 0, block0, 0, encoded.Length);

            byte[] block1 = new byte[0x20];
            for (int i = 0; i < block1.Length; i++)
                block1[i] = (byte)(i * 7 + 3);

            var file = new byte[4 + block0.Length + 4 + block1.Length + 4];
            int p = 0;
            WriteUInt(file, ref p, (uint)block0.Length);
            Array.Copy(block0, 0, file, p, block0.Length);
            p += block0.Length;
            WriteUInt(file, ref p, (uint)block1.Length);
            Array.Copy(block1, 0, file, p, block1.Length);
            p += block1.Length;

            uint checksum = 0;
            for (int i = 0; i < p; i++)
                checksum += file[i];
            WriteUInt(file, ref p, checksum);
            Assert.Equal(file.Length, p);
            return file;
        }

        private static void WriteUInt(byte[] data, ref int position, uint value)
        {
            data[position++] = (byte)(value & 0xFF);
            data[position++] = (byte)((value >> 8) & 0xFF);
            data[position++] = (byte)((value >> 16) & 0xFF);
            data[position++] = (byte)((value >> 24) & 0xFF);
        }

        private static byte[] MirrorFile(byte[] source)
        {
            byte[] copy = (byte[])source.Clone();
            for (int i = 0; i < copy.Length; i++)
                copy[i] = (byte)(copy[i] ^ 0x5A);
            return copy;
        }

        [Fact]
        public void ReadsTheDescriptionOfAValidSave()
        {
            byte[] save = BuildSave("Al principio...");
            string reason;
            Assert.True(SaveFileFormat.IsValid(save, out reason), reason);
            Assert.Equal("Al principio...", SaveFileFormat.ReadTitle(save));
        }

        [Fact]
        public void PatchTitleRewritesDescriptionZeroPadsAndRecomputesChecksum()
        {
            byte[] original = BuildSave("Al principio...");
            byte[] originalCopy = (byte[])original.Clone();

            byte[] patched = SaveFileFormat.PatchTitle(original, "Sunshine Autos");

            Assert.Equal(originalCopy, original);   // the input is not modified
            string reason;
            Assert.True(SaveFileFormat.IsValid(patched, out reason), reason);
            Assert.Equal("Sunshine Autos", SaveFileFormat.ReadTitle(patched));
            Assert.Equal(patched.Length, original.Length);

            // Description is exactly 0x30 bytes, zero padded, and the rest of the file is untouched.
            byte[] expected = Encoding.Unicode.GetBytes("Sunshine Autos");
            for (int i = 0; i < 0x30; i++)
            {
                byte actual = patched[4 + i];
                byte wanted = i < expected.Length ? expected[i] : (byte)0;
                Assert.Equal(wanted, actual);
            }
            for (int i = 4 + 0x30; i < patched.Length - 4; i++)
                Assert.Equal(original[i], patched[i]);

            // The trailer is the additive checksum of everything before it.
            uint sum = 0;
            for (int i = 0; i < patched.Length - 4; i++)
                sum += patched[i];
            uint trailer = (uint)(patched[patched.Length - 4] |
                (patched[patched.Length - 3] << 8) |
                (patched[patched.Length - 2] << 16) |
                (patched[patched.Length - 1] << 24));
            Assert.Equal(sum, trailer);

            // Patching again with accented text keeps the round trip.
            byte[] accented = SaveFileFormat.PatchTitle(patched, "Año Nuevo");
            Assert.Equal("Año Nuevo", SaveFileFormat.ReadTitle(accented));
            Assert.True(SaveFileFormat.IsValid(accented, out reason), reason);
        }

        [Fact]
        public void RejectsCorruptOrForeignFiles()
        {
            byte[] save = BuildSave("Valid save");

            string reason;
            byte[] badChecksum = (byte[])save.Clone();
            badChecksum[badChecksum.Length - 1] ^= 0xFF;
            Assert.False(SaveFileFormat.IsValid(badChecksum, out reason));
            Assert.Contains("checksum", reason);
            Assert.Throws<GameplayException>(() => SaveFileFormat.ReadTitle(badChecksum));
            Assert.Throws<GameplayException>(() => SaveFileFormat.PatchTitle(badChecksum, "x"));

            byte[] truncated = new byte[16];
            Assert.False(SaveFileFormat.IsValid(truncated, out reason));
            Assert.Throws<GameplayException>(() => SaveFileFormat.PatchTitle(truncated, "x"));

            byte[] badChain = (byte[])save.Clone();
            // Corrupt block 0 size so the chain does not match the payload.
            badChain[0] = 0xFF;
            badChain[1] = 0xFF;
            Assert.False(SaveFileFormat.IsValid(badChain, out reason));
            Assert.Throws<GameplayException>(() => SaveFileFormat.PatchTitle(badChain, "x"));

            Assert.Throws<GameplayException>(() => SaveFileFormat.ReadTitle(null));
        }

        [Fact]
        public void ValidatesTitleLengthAndPrintableText()
        {
            byte[] save = BuildSave("Al principio...");

            Assert.Throws<GameplayException>(() => SaveFileFormat.PatchTitle(save, null));
            Assert.Throws<GameplayException>(() => SaveFileFormat.PatchTitle(save, ""));
            Assert.Throws<GameplayException>(() => SaveFileFormat.PatchTitle(save, new string('x', 23)));
            Assert.Throws<GameplayException>(() => SaveFileFormat.PatchTitle(save, "line\nbreak"));
            Assert.Throws<GameplayException>(() => SaveFileFormat.PatchTitle(save, "tab\there"));
            Assert.Throws<GameplayException>(() => SaveFileFormat.PatchTitle(save, "nul\0char"));

            string max = new string('x', SaveGame.MaxTitleLength);
            byte[] patched = SaveFileFormat.PatchTitle(save, max);
            Assert.Equal(max, SaveFileFormat.ReadTitle(patched));

            byte[] single = SaveFileFormat.PatchTitle(save, "A");
            Assert.Equal("A", SaveFileFormat.ReadTitle(single));
        }

        [Fact]
        public void FileRoundTripUsesTheSameFormat()
        {
            string dir = TestSupport.NewTempDirectory("save-format");
            string path = Path.Combine(dir, "GTAVCsf1.b");
            try
            {
                File.WriteAllBytes(path, BuildSave("Al principio..."));

                Assert.Equal("Al principio...", SaveFileFormat.ReadFileTitle(path));
                SaveFileFormat.PatchFileTitle(path, "Vice City 100%");

                byte[] onDisk = File.ReadAllBytes(path);
                string reason;
                Assert.True(SaveFileFormat.IsValid(onDisk, out reason), reason);
                Assert.Equal("Vice City 100%", SaveFileFormat.ReadFileTitle(path));

                Assert.Throws<GameplayException>(() =>
                    SaveFileFormat.ReadFileTitle(Path.Combine(dir, "missing.b")));
                Assert.Throws<GameplayException>(() =>
                    SaveFileFormat.PatchFileTitle(Path.Combine(dir, "missing.b"), "x"));

                File.WriteAllText(Path.Combine(dir, "broken.b"), "not a save");
                Assert.Throws<GameplayException>(() =>
                    SaveFileFormat.PatchFileTitle(Path.Combine(dir, "broken.b"), "x"));
            }
            finally
            {
                try { Directory.Delete(dir, true); } catch { }
            }
        }

        [Fact]
        public void InvalidSlotsAndTitlesFailBeforeTouchingTheGame()
        {
            Assert.Throws<GameplayException>(() => SaveGame.SlotTitle(-1));
            Assert.Throws<GameplayException>(() => SaveGame.SlotTitle(SaveGame.SlotCount));
            Assert.Throws<GameplayException>(() => SaveGame.TryGetSlotTitle(8, out _));
            Assert.Throws<GameplayException>(() => SaveGame.SetSlotTitle(-1, "title"));
            Assert.Throws<GameplayException>(() => SaveGame.SetSlotTitle(8, "title"));
            Assert.Throws<GameplayException>(() => SaveGame.GetSlotPath(8));
            Assert.Throws<GameplayException>(() => SaveGame.SetSlotTitle(0, ""));
            Assert.Throws<GameplayException>(() => SaveGame.SetSlotTitle(0, new string('x', 23)));
            Assert.Throws<GameplayException>(() => { SaveGame.Title = ""; Assert.Null(SaveGame.Title); SaveGame.Title = new string('x', 23); });
            Assert.Throws<GameplayException>(() => { SaveGame.Title = "line\nbreak"; });
        }
    }
}
