using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace SliceRush.EditorTools
{
    /// <summary>
    /// Unpacks a .unitypackage straight into the project. The file is a gzipped tar with one folder
    /// per asset, holding "pathname" (where it goes), "asset" (its contents) and "asset.meta".
    /// </summary>
    internal static class UnityPackageExtractor
    {
        // Positions inside a 512-byte tar header.
        private const int BlockSize = 512;
        private const int NameLength = 100;
        private const int SizeOffset = 124;
        private const int SizeLength = 12;
        private const int OctalBase = 8;

        /// <summary>Extracts every asset. Each one must belong inside <paramref name="targetFolder"/>.</summary>
        public static void Extract(string packagePath, string targetFolder)
        {
            Dictionary<string, byte[]> entries = ReadTar(packagePath);
            foreach (KeyValuePair<string, byte[]> entry in entries)
            {
                if (!entry.Key.EndsWith("/pathname", StringComparison.Ordinal))
                {
                    continue;
                }

                string id = entry.Key.Substring(0, entry.Key.LastIndexOf('/'));
                string path = Encoding.UTF8.GetString(entry.Value).Split('\n')[0].Trim();
                WriteAsset(entries, id, path, targetFolder);
            }
        }

        private static void WriteAsset(Dictionary<string, byte[]> entries, string id, string path, string targetFolder)
        {
            bool isTargetItself = path == targetFolder.TrimEnd('/');
            if (!isTargetItself && (!path.StartsWith(targetFolder, StringComparison.Ordinal) || path.Contains("..")))
            {
                throw new InvalidDataException($"The package tries to write outside {targetFolder}: {path}");
            }

            if (entries.TryGetValue(id + "/asset", out byte[] contents))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllBytes(path, contents);
            }
            else
            {
                Directory.CreateDirectory(path);
            }

            File.WriteAllBytes(path + ".meta", entries[id + "/asset.meta"]);
        }

        private static Dictionary<string, byte[]> ReadTar(string packagePath)
        {
            byte[] tar;
            using (FileStream file = File.OpenRead(packagePath))
            using (var gzip = new GZipStream(file, CompressionMode.Decompress))
            using (var memory = new MemoryStream())
            {
                gzip.CopyTo(memory);
                tar = memory.ToArray();
            }

            var entries = new Dictionary<string, byte[]>();
            int position = 0;
            while (position + BlockSize <= tar.Length && tar[position] != 0)
            {
                string name = ReadText(tar, position, NameLength);
                int size = Convert.ToInt32(ReadText(tar, position + SizeOffset, SizeLength).Trim(), OctalBase);
                position += BlockSize;

                var contents = new byte[size];
                Array.Copy(tar, position, contents, 0, size);
                entries[name.StartsWith("./", StringComparison.Ordinal) ? name.Substring(2) : name] = contents;

                // Contents are padded to a whole number of blocks.
                position += (size + BlockSize - 1) / BlockSize * BlockSize;
            }

            return entries;
        }

        private static string ReadText(byte[] data, int offset, int length)
        {
            int end = Array.IndexOf(data, (byte)0, offset, length);
            return Encoding.ASCII.GetString(data, offset, (end < 0 ? offset + length : end) - offset);
        }
    }
}
