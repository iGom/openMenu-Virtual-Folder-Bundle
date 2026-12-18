using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using GDMENUCardManager.Core;

namespace GDMENUCardManager
{
    // Per-user display settings. This file never contains a drive, game or card path.
    internal sealed class ViewPreferences
    {
        private static readonly JsonSerializerOptions Format = new()
        {
            WriteIndented = true,
            Converters = { new JsonStringEnumConverter() }
        };

        public List<GameSortKey> Sort { get; set; } = new();
        public bool AutomaticFolderColors { get; set; } = true;

        public static ViewPreferences Read(string path, IEnumerable<string> members)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
                return new ViewPreferences();

            try
            {
                using var stream = File.OpenRead(path);
                if (stream.Length > 65536)
                    return new ViewPreferences();
                var preferences = JsonSerializer.Deserialize<ViewPreferences>(stream, Format) ?? new ViewPreferences();
                var allowed = members.ToHashSet(StringComparer.Ordinal);
                preferences.Sort = (preferences.Sort ?? new List<GameSortKey>())
                    .Where(key => key != null && Enum.IsDefined(typeof(ListSortDirection), key.Direction)
                        && allowed.Remove(key.Member)).ToList();
                return preferences;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
            {
                Debug.WriteLine(ex);
                return new ViewPreferences();
            }
        }

        public bool Write(string path)
        {
            if (string.IsNullOrEmpty(path))
                return false;
            string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(temp, JsonSerializer.Serialize(this, Format));
                File.Move(temp, path, true);
                return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Debug.WriteLine(ex);
                try { File.Delete(temp); }
                catch (Exception cleanup) when (cleanup is IOException or UnauthorizedAccessException)
                {
                    Debug.WriteLine(cleanup);
                }
                return false;
            }
        }
    }
}
