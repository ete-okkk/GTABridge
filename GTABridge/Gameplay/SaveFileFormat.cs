using System;
using System.IO;
using System.Text;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// Reader and patcher for the Vice City PC save file (GTAVCsf*.b). The format is a chain of
    /// <c>[uint32 size][size bytes]</c> blocks followed by a 4-byte checksum equal to the
    /// additive sum of every preceding byte. Block 0 starts with a 0x30-byte UTF-16LE slot
    /// description (24 wchar, null padded) followed by the SYSTEMTIME of the save. The game
    /// reads the first 0x44 bytes of the file in <c>C_PcSave::PopulateSlotInfo</c> to show the
    /// slot title, so patching the description also requires recomputing the checksum and
    /// refreshing the slot info.
    /// </summary>
    internal static class SaveFileFormat
    {
        internal const int DescriptionBytes = 0x30;
        internal const int MaxTitleLength = 22;
        private const int MinimumBlock0Size = 0x40;   // 0x30 description + 0x10 SYSTEMTIME

        /// <summary>Checks the block chain up to the checksum and the checksum itself.</summary>
        internal static bool IsValid(byte[] data, out string reason)
        {
            reason = null;
            if (data == null || data.Length < 4 + MinimumBlock0Size + 4)
            {
                reason = "the file is too short to be a Vice City save";
                return false;
            }

            int payloadEnd = data.Length - 4;
            int position = 0;
            int blockIndex = 0;
            while (position < payloadEnd)
            {
                if (position + 4 > payloadEnd)
                {
                    reason = "block " + blockIndex + " header runs past the checksum";
                    return false;
                }

                uint size = ReadUInt32(data, position);
                if (blockIndex == 0 && size < MinimumBlock0Size)
                {
                    reason = "block 0 is too small for the slot description (" + size + " bytes)";
                    return false;
                }
                if (size == 0 || position + 4L + size > payloadEnd)
                {
                    reason = "block " + blockIndex + " size " + size + " does not fit the file";
                    return false;
                }

                position += 4 + (int)size;
                blockIndex++;
                if (blockIndex > 4096)
                {
                    reason = "too many blocks";
                    return false;
                }
            }

            if (position != payloadEnd)
            {
                reason = "the block chain does not end at the checksum";
                return false;
            }

            uint stored = ReadUInt32(data, payloadEnd);
            uint computed = ComputeChecksum(data, payloadEnd);
            if (stored != computed)
            {
                reason = "checksum mismatch (stored 0x" + stored.ToString("X8") +
                    ", computed 0x" + computed.ToString("X8") + ")";
                return false;
            }

            return true;
        }

        /// <summary>Additive checksum: the sum of <paramref name="length"/> bytes modulo 2^32.</summary>
        internal static uint ComputeChecksum(byte[] data, int length)
        {
            uint sum = 0;
            for (int i = 0; i < length; i++)
                sum += data[i];
            return sum;
        }

        /// <summary>Reads the 0x30-byte UTF-16LE description from a valid save image.</summary>
        internal static string ReadTitle(byte[] data)
        {
            string reason;
            if (!IsValid(data, out reason))
                throw InvalidFile(reason);

            return DecodeTitle(data);
        }

        private static string DecodeTitle(byte[] data)
        {
            string text = Encoding.Unicode.GetString(data, 4, DescriptionBytes);
            int end = text.IndexOf('\0');
            if (end >= 0)
                text = text.Substring(0, end);
            return text;
        }

        /// <summary>
        /// Returns a copy of <paramref name="data"/> with the slot description replaced by
        /// <paramref name="title"/> (zero-padded to 0x30 bytes) and the checksum recomputed.
        /// The input array is not modified.
        /// </summary>
        internal static byte[] PatchTitle(byte[] data, string title)
        {
            string reason;
            if (!IsValid(data, out reason))
                throw InvalidFile(reason);

            title = ValidateTitle(title, "SaveGame.SetSlotTitle");

            byte[] patched = (byte[])data.Clone();
            for (int i = 0; i < DescriptionBytes; i++)
                patched[4 + i] = 0;

            byte[] encoded = Encoding.Unicode.GetBytes(title);
            Array.Copy(encoded, 0, patched, 4, encoded.Length);

            int payloadEnd = patched.Length - 4;
            uint checksum = ComputeChecksum(patched, payloadEnd);
            WriteUInt32(patched, payloadEnd, checksum);
            return patched;
        }

        /// <summary>Validates the title text and returns it unchanged.</summary>
        internal static string ValidateTitle(string title, string operation)
        {
            if (string.IsNullOrEmpty(title))
            {
                throw new GameplayException(string.Format(
                    "{0}: the save title is empty.\n" +
                    "        Pass 1..{1} characters, for example \"Sunshine Autos\".",
                    operation, MaxTitleLength));
            }

            if (title.Length > MaxTitleLength)
            {
                throw new GameplayException(string.Format(
                    "{0}: the save title has {1} characters; the maximum is {2}.\n" +
                    "        Shorten the text; Vice City stores a 24-wchar description with a terminator.",
                    operation, title.Length, MaxTitleLength));
            }

            for (int i = 0; i < title.Length; i++)
            {
                char c = title[i];
                if (c < 0x20 || c == 0x7F)
                {
                    throw new GameplayException(string.Format(
                        "{0}: the save title contains a control character at index {1}.\n" +
                        "        Use printable text only (no newlines, tabs or nulls).",
                        operation, i));
                }
            }

            return title;
        }

        internal static string ReadFileTitle(string path)
        {
            return ReadTitle(ReadFile(path));
        }

        internal static void PatchFileTitle(string path, string title)
        {
            byte[] data = ReadFile(path);
            byte[] patched = PatchTitle(data, title);
            try
            {
                File.WriteAllBytes(path, patched);
            }
            catch (Exception ex)
            {
                throw new GameplayException(
                    "SaveGame.SetSlotTitle: could not write '" + path + "': " + ex.Message + "\n" +
                    "        Close the game menu or check file permissions and try again.", ex);
            }
        }

        private static byte[] ReadFile(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                throw new GameplayException(
                    "SaveGame: the save file '" + (path ?? "(null)") + "' does not exist.\n" +
                    "        Save once in that slot from the pause menu or pick another slot (0..7).");
            }

            try
            {
                return File.ReadAllBytes(path);
            }
            catch (Exception ex)
            {
                throw new GameplayException(
                    "SaveGame: could not read '" + path + "': " + ex.Message + "\n" +
                    "        Check that the file is readable and not locked.", ex);
            }
        }

        private static GameplayException InvalidFile(string reason)
        {
            return new GameplayException(
                "SaveGame: the save file is not a valid Vice City save (" + reason + ").\n" +
                "        Do not patch a corrupt or foreign file; load it in the game or delete the slot.");
        }

        private static uint ReadUInt32(byte[] data, int offset)
        {
            return (uint)(data[offset] | (data[offset + 1] << 8) |
                (data[offset + 2] << 16) | (data[offset + 3] << 24));
        }

        private static void WriteUInt32(byte[] data, int offset, uint value)
        {
            data[offset] = (byte)(value & 0xFF);
            data[offset + 1] = (byte)((value >> 8) & 0xFF);
            data[offset + 2] = (byte)((value >> 16) & 0xFF);
            data[offset + 3] = (byte)((value >> 24) & 0xFF);
        }
    }
}
