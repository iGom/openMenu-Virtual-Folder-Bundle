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
    // Local display settings. Store virtual folder names and titles, never physical paths.
    internal sealed class ViewPreferences
    {
        private static readonly JsonSerializerOptions Format = new()
        {
            WriteIndented = true,
            Converters = { new JsonStringEnumConverter() }
        };

        public List<GameSortKey> Sort { get; set; } = new();
        public bool AutomaticFolderColors { get; set; } = true;
        public bool ManualColorsOnly { get; set; }
        public string Theme { get; set; } = "System";
        public int ColorIntensity { get; set; } = 100;
        public string ColorScope { get; set; } = "Whole row";
        public string ColorPalette { get; set; } = "Classic";
        public uint PaletteSeed { get; set; }
        public Dictionary<string, int> FolderColors { get; set; } = new(StringComparer.Ordinal);
        public List<ItemColor> ItemColors { get; set; } = new();

        public static ViewPreferences Read(string path, IEnumerable<string> members)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
                return new ViewPreferences();

            try
            {
                using var stream = File.OpenRead(path);
                if (stream.Length > 16 * 1024 * 1024)
                    return new ViewPreferences();
                var preferences = JsonSerializer.Deserialize<ViewPreferences>(stream, Format) ?? new ViewPreferences();
                if (preferences.Theme is not ("Light" or "Dark"))
                    preferences.Theme = "System";
                if (preferences.ColorIntensity is < 0 or > 100)
                    preferences.ColorIntensity = 100;
                if (preferences.ColorScope != "Folder cell")
                    preferences.ColorScope = "Whole row";
                if (preferences.ColorPalette is not ("Vivid" or "Warm" or "Cool"))
                    preferences.ColorPalette = "Classic";
                var allowed = members.ToHashSet(StringComparer.Ordinal);
                preferences.Sort = (preferences.Sort ?? new List<GameSortKey>())
                    .Where(key => key != null && Enum.IsDefined(typeof(ListSortDirection), key.Direction)
                        && allowed.Remove(key.Member)).ToList();
                preferences.FolderColors = (preferences.FolderColors ?? new Dictionary<string, int>())
                    .Where(p => !string.IsNullOrWhiteSpace(p.Key) && p.Value is >= 0 and <= 0xffffff)
                    .ToDictionary(p => p.Key, p => p.Value, StringComparer.Ordinal);
                preferences.ItemColors ??= new List<ItemColor>();
                preferences.ItemColors.RemoveAll(c => c?.Location?.Length != 64 || c.Stamp?.Length != 64 ||
                    c.Rgb is < 0 or > 0xffffff);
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
