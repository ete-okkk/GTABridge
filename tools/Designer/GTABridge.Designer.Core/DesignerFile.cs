using System;
using System.IO;
using System.Text;

namespace GTABridge.Designer.Core
{
    /// <summary>
    /// Reads and writes a source file keeping its encoding and byte-order mark, and writes only
    /// when the text actually changed.
    /// </summary>
    /// <remarks>
    /// The designer patches <c>*.Designer.cs</c> and <c>*.cs</c> files that the modder also edits
    /// by hand. Rewriting them with the wrong encoding would corrupt accented comments, and a
    /// write that does not change anything would touch the file timestamp. Both files go through
    /// this helper so the save path has the same guarantee everywhere.
    /// </remarks>
    internal static class DesignerFile
    {
        /// <summary>
        /// Reads <paramref name="path"/>, passes the text to <paramref name="update"/> and writes
        /// the result only when it differs. Returns whether the file was written.
        /// </summary>
        /// <exception cref="DesignerException">The path is empty, the file is missing or cannot be read.</exception>
        public static bool Update(string path, Func<string, string> update)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new DesignerException("No source file was given.");
            if (update == null)
                throw new ArgumentNullException(nameof(update));

            string full = FullPath(path);
            string text = Read(full);

            string updated = update(text);
            if (string.Equals(updated, text, StringComparison.Ordinal))
                return false;

            Write(full, updated);
            return true;
        }

        /// <summary>Reads <paramref name="path"/> with the encoding its byte-order mark declares.</summary>
        /// <exception cref="DesignerException">The file is missing or cannot be read.</exception>
        public static string Read(string path)
        {
            string full = FullPath(path);
            if (!File.Exists(full))
                throw new DesignerException("The source file does not exist: " + full);

            byte[] bytes;
            try
            {
                bytes = File.ReadAllBytes(full);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                throw new DesignerException("The source file could not be read: " + full, ex);
            }

            int preamble;
            Encoding encoding = DetectEncoding(bytes, out preamble);
            return encoding.GetString(bytes, preamble, bytes.Length - preamble);
        }

        private static string FullPath(string path)
        {
            try
            {
                return Path.GetFullPath(path);
            }
            catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException ||
                                       ex is PathTooLongException)
            {
                throw new DesignerException("Invalid source file path: " + path, ex);
            }
        }

        private static void Write(string full, string text)
        {
            // The encoding is read again from the file so the BOM and the code page survive a
            // previous write by another tool.
            byte[] bytes;
            try
            {
                bytes = File.ReadAllBytes(full);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                throw new DesignerException("The source file could not be read: " + full, ex);
            }

            int preamble;
            Encoding encoding = DetectEncoding(bytes, out preamble);

            byte[] body = encoding.GetBytes(text);
            byte[] head = encoding.GetPreamble();
            byte[] output = new byte[head.Length + body.Length];
            Buffer.BlockCopy(head, 0, output, 0, head.Length);
            Buffer.BlockCopy(body, 0, output, head.Length, body.Length);

            try
            {
                File.WriteAllBytes(full, output);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                throw new DesignerException("The source file could not be written: " + full, ex);
            }
        }

        private static Encoding DetectEncoding(byte[] bytes, out int preamble)
        {
            if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
            {
                preamble = 3;
                return new UTF8Encoding(true);
            }

            if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
            {
                preamble = 2;
                return new UnicodeEncoding(false, true);
            }

            if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
            {
                preamble = 2;
                return new UnicodeEncoding(true, true);
            }

            preamble = 0;
            return new UTF8Encoding(false);
        }
    }
}
