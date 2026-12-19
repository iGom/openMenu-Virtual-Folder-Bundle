using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using GDMENUCardManager.Core;

namespace GDMENUCardManager
{
    // Numeric folders and metadata are not identities. Look up just the known paths,
    // then verify the image before reusing a saved color. Never scan uncolored games.
    internal sealed class ItemColor
    {
        public string Location { get; set; }
        public string Stamp { get; set; }
        public string Label { get; set; }
        public int Rgb { get; set; }

        public static string Address(GdItem item)
        {
            if (string.IsNullOrEmpty(item.FullFolderPath) || string.IsNullOrEmpty(item.ImageFile))
                return null;
            string name = Path.Combine(item.FullFolderPath, item.ImageFile).ToUpperInvariant();
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(name + "\0" + item.SelectedArchiveEntry?.FullName)));
        }

        public static string Sample(GdItem item)
        {
            if (Address(item) == null)
                return null;
            try
            {
                var path = Path.Combine(item.FullFolderPath, item.ImageFile);
                var files = new[] { path }.AsEnumerable();
                // Lazy card loading may only list the descriptor. Include track data,
                // since two pressings can have identical GDI text and IP metadata.
                if (item.SdNumber > 0 && Path.GetExtension(path).ToLowerInvariant() is ".gdi" or ".cue" or ".ccd" or ".mds")
                {
                    files = files.Concat(Directory.EnumerateFiles(item.FullFolderPath)
                        .Where(f => Path.GetExtension(f).ToLowerInvariant() is ".bin" or ".raw" or ".iso" or ".img" or ".sub" or ".mdf" or ".wav")
                        .OrderBy(f => f, StringComparer.OrdinalIgnoreCase));
                }
                using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                byte[] buffer = new byte[4096];
                foreach (var file in files)
                {
                    using var image = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read);
                    long length = image.Length;
                    hash.AppendData(BitConverter.GetBytes(length));
                    long last = Math.Max(0, length - buffer.Length);
                    foreach (long position in new[] { 0L, last / 2, last }.Distinct())
                    {
                        image.Position = position;
                        int count = (int)Math.Min(buffer.Length, length - position);
                        int read = 0;
                        while (read < count)
                        {
                            int n = image.Read(buffer, read, count - read);
                            if (n == 0)
                                return null;
                            read += n;
                        }
                        hash.AppendData(buffer, 0, count);
                    }
                }
                return Convert.ToHexString(hash.GetHashAndReset());
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            {
                return null;
            }
        }
    }
}
