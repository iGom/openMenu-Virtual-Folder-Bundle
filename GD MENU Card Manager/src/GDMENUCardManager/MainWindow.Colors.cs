using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using GDMENUCardManager.Core;

namespace GDMENUCardManager
{
    public partial class MainWindow
    {
        public string Theme
        {
            get => _preferences.Theme;
            set
            {
                if (value is not ("System" or "Light" or "Dark") || Theme == value)
                    return;
                _preferences.Theme = value;
                ThemeManager.Apply(value);
                RaisePropertyChanged();
                SaveViewPreferences();
            }
        }

        private void Appearance_Click(object sender, RoutedEventArgs e)
        {
            if (!IsBusy && CommitGridEdit())
                new AppearanceWindow(this) { Owner = this }.ShowDialog();
        }

        public bool HighContrast => SystemParameters.HighContrast;
        public IEnumerable<System.Windows.Media.Brush> PaletteSamples =>
            new[] { "Arcade", "Racing", "RPG", "Sports", "Puzzle", "Action" }
                .Select(path => FolderColorConverter.Sample(path, this));

        private void ThemeChanged() => RefreshColors(false);

        private readonly Dictionary<GdItem, ItemColor> _activeColors = new();
        public int ColorRevision { get; private set; }
        internal uint PaletteSeed => _preferences.PaletteSeed;

        public int ColorIntensity
        {
            get => _preferences.ColorIntensity;
            set
            {
                if (value is < 0 or > 100 || value == ColorIntensity)
                    return;
                _preferences.ColorIntensity = value;
                RefreshColors();
            }
        }

        public string ColorScope
        {
            get => _preferences.ColorScope;
            set
            {
                if (value is not ("Whole row" or "Folder cell") || value == ColorScope)
                    return;
                _preferences.ColorScope = value;
                RefreshColors();
            }
        }

        public string ColorPalette
        {
            get => _preferences.ColorPalette;
            set
            {
                if (value is not ("Classic" or "Vivid" or "Warm" or "Cool") || value == ColorPalette)
                    return;
                _preferences.ColorPalette = value;
                RefreshColors();
            }
        }

        // Preserve the stage 04 preference. Disabled wins over the manual-only setting.
        public int ColorMode
        {
            get => !_preferences.AutomaticFolderColors ? 2 : _preferences.ManualColorsOnly ? 1 : 0;
            set
            {
                if (value is < 0 or > 2 || value == ColorMode)
                    return;
                _preferences.AutomaticFolderColors = value != 2;
                _preferences.ManualColorsOnly = value == 1;
                RefreshColors();
            }
        }

        public bool AutomaticFolderColors
        {
            get => ColorMode == 0;
            set => ColorMode = value ? 0 : 2;
        }

        internal void RefreshColors(bool save = true)
        {
            ColorRevision++;
            RaisePropertyChanged(nameof(ColorMode));
            RaisePropertyChanged(nameof(ColorScope));
            RaisePropertyChanged(nameof(ColorIntensity));
            RaisePropertyChanged(nameof(ColorPalette));
            RaisePropertyChanged(nameof(AutomaticFolderColors));
            RaisePropertyChanged(nameof(ColorRevision));
            RaisePropertyChanged(nameof(PaletteSamples));
            RaisePropertyChanged(nameof(HighContrast));
            if (save)
                SaveViewPreferences();
        }

        internal int? ManualColor(GdItem item)
        {
            if (_activeColors.TryGetValue(item, out var assignment))
                return assignment.Rgb;
            if (!string.IsNullOrEmpty(item.Folder) && _preferences.FolderColors.TryGetValue(item.Folder, out int folder))
                return folder;
            return null;
        }

        private static bool IsGame(GdItem item) => item != null && item.SdNumber != 1 && !item.IsMenuItem;

        private async Task RestoreItemColors()
        {
            if (_preferences.ItemColors.Count == 0)
                return;

            var saved = _preferences.ItemColors.ToLookup(c => c.Location);
            var candidates = Manager.ItemList.Where(IsGame)
                .Where(i => !_activeColors.ContainsKey(i) && saved.Contains(ItemColor.Address(i))).ToArray();
            var restored = await Task.Run(() => candidates.Select(i =>
            {
                string stamp = ItemColor.Sample(i);
                return (Item: i, Color: saved[ItemColor.Address(i)].FirstOrDefault(c => c.Stamp == stamp));
            }).ToList());
            foreach (var pair in restored)
                if (pair.Color != null)
                    _activeColors[pair.Item] = pair.Color;
            RefreshColors(false);
        }

        // Keep references through Undo and Sort List. After a successful card save the
        // same objects can have new numeric folders or newly converted image files.
        private async Task RefreshSavedColors()
        {
            if (_activeColors.Count == 0)
                return;
            var games = Manager.ItemList.Where(_activeColors.ContainsKey).ToArray();
            var updates = await Task.Run(() => games.Select(i =>
                (Item: i, Address: ItemColor.Address(i), Stamp: ItemColor.Sample(i))).ToArray());
            foreach (var update in updates)
            {
                var assignment = _activeColors[update.Item];
                if (update.Stamp == null)
                    continue;
                assignment.Location = update.Address;
                assignment.Stamp = update.Stamp;
                assignment.Label = update.Item.Name;
                if (!_preferences.ItemColors.Contains(assignment))
                    _preferences.ItemColors.Add(assignment);
            }
            RefreshColors();
        }

        private async Task SetItemColors(GdItem[] games, int? rgb)
        {
            var targets = games.Where(IsGame).Distinct().ToArray();
            if (targets.Length == 0)
                return;
            var assignments = rgb.HasValue ? await Task.Run(() => targets.Select(i => new ItemColor
            {
                Location = ItemColor.Address(i), Stamp = ItemColor.Sample(i), Label = i.Name, Rgb = rgb.Value
            }).ToArray()) : null;
            bool temporary = false;
            for (int index = 0; index < targets.Length; index++)
            {
                var item = targets[index];
                if (_activeColors.Remove(item, out var previous))
                    _preferences.ItemColors.Remove(previous);
                if (assignments == null)
                    continue;
                var assignment = assignments[index];
                _activeColors[item] = assignment;
                if (assignment.Stamp == null)
                {
                    temporary = true;
                    continue;
                }
                _preferences.ItemColors.RemoveAll(c => c.Location == assignment.Location && c.Stamp == assignment.Stamp);
                _preferences.ItemColors.Add(assignment);
            }
            RefreshColors();
            if (temporary)
                ViewSortHint.Text = "  •  Some images could not be read. Their colors are temporary.";
        }

        private void SetFolderColor(string folder, int? rgb)
        {
            if (string.IsNullOrWhiteSpace(folder))
                return;
            if (rgb.HasValue)
                _preferences.FolderColors[folder] = rgb.Value;
            else
                _preferences.FolderColors.Remove(folder);
            RefreshColors();
        }

        private void ConfigureRowColors(ContextMenu menu)
        {
            var colors = menu.Items.OfType<MenuItem>().First(m => m.Name == "RowColorMenu");
            colors.Visibility = MenuKindSelected == MenuKind.openMenu && IsGame(_contextGame)
                ? Visibility.Visible : Visibility.Collapsed;
            menu.Items.OfType<Separator>().First(m => m.Name == "ColorSeparator").Visibility = colors.Visibility;
            if (colors.Visibility != Visibility.Visible)
                return;

            var selected = dg1.SelectedItems.Cast<GdItem>().Where(IsGame).ToArray();
            string folder = _contextGame.Folder;
            foreach (var entry in colors.Items.OfType<MenuItem>())
            {
                entry.IsEnabled = (string)entry.Tag switch
                {
                    "Folder" => !string.IsNullOrEmpty(folder),
                    "ResetFolder" => !string.IsNullOrEmpty(folder) && _preferences.FolderColors.ContainsKey(folder),
                    "ResetItem" => _activeColors.ContainsKey(_contextGame),
                    "Selection" => selected.Length > 1,
                    "ResetSelection" => selected.Length > 1 && selected.Any(_activeColors.ContainsKey),
                    _ => true
                };
            }
        }

        private async void RowColor_Click(object sender, RoutedEventArgs e)
        {
            var game = _contextGame;
            if (IsBusy || !IsGame(game) || !CommitGridEdit())
                return;
            string action = (string)((MenuItem)sender).Tag;
            bool folder = action.EndsWith("Folder", StringComparison.Ordinal);
            var games = action.EndsWith("Selection", StringComparison.Ordinal)
                ? dg1.SelectedItems.Cast<GdItem>().Where(IsGame).ToArray() : new[] { game };
            int? rgb = null;
            if (!action.StartsWith("Reset", StringComparison.Ordinal))
            {
                var title = folder ? $"Folder  •  {game.Folder}" :
                    games.Length > 1 ? $"{games.Length} selected games" : game.Name;
                var initial = folder ? _preferences.FolderColors.GetValueOrDefault(game.Folder, 0xc6e3ff) :
                    ManualColor(game) ?? 0xc6e3ff;
                var picker = new RowColorPicker(title, initial) { Owner = this };
                if (picker.ShowDialog() != true)
                    return;
                rgb = picker.Rgb;
            }

            IsBusy = true;
            try
            {
                if (folder)
                    SetFolderColor(game.Folder, rgb);
                else
                    await SetItemColors(games, rgb);
            }
            finally { IsBusy = false; }
        }

        private void ManageColors_Click(object sender, RoutedEventArgs e)
        {
            if (CommitGridEdit())
                new ColorManagerWindow(this) { Owner = this }.ShowDialog();
        }

        internal IEnumerable<ColorEntry> ColorEntries()
        {
            foreach (var pair in _preferences.FolderColors.OrderBy(p => p.Key, StringComparer.Ordinal))
                yield return new ColorEntry($"Folder  •  {pair.Key}", pair.Value, rgb =>
                {
                    if (rgb.HasValue)
                        _preferences.FolderColors[pair.Key] = rgb.Value;
                    else
                        _preferences.FolderColors.Remove(pair.Key);
                });

            var live = _activeColors.ToLookup(p => p.Value, p => p.Key);
            foreach (var entry in _preferences.ItemColors.Union(_activeColors.Values).OrderBy(c => c.Label))
            {
                var game = live[entry].FirstOrDefault(i => Manager.ItemList.Contains(i));
                var hint = game == null ? entry.Location?.Substring(0, 8) :
                    game.SdNumber > 0 ? $"SD {game.SdNumber:00}" : "New";
                yield return new ColorEntry($"Game  •  {game?.Name ?? entry.Label}  ({hint})", entry.Rgb, rgb =>
                {
                    if (rgb.HasValue)
                        entry.Rgb = rgb.Value;
                    else
                    {
                        _preferences.ItemColors.Remove(entry);
                        foreach (var item in live[entry])
                            _activeColors.Remove(item);
                    }
                });
            }
        }

        internal void ResetManualColors()
        {
            _activeColors.Clear();
            _preferences.ItemColors.Clear();
            _preferences.FolderColors.Clear();
            RefreshColors();
        }

        internal void RegeneratePalette()
        {
            _preferences.PaletteSeed = unchecked(_preferences.PaletteSeed + 2654435769u);
            RefreshColors();
        }
    }
}
