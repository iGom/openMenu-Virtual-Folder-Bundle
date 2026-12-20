#if WINDOWS
using System;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Text.Json;
using GDMENUCardManager;
using GDMENUCardManager.Core;

internal static partial class ViewSortChecks
{
    private static void Extend(string member) =>
        Command("SortHeader", grid.Columns.Single(c => c.SortMemberPath == member), true);

    private static void Indicators(params string[] order)
    {
        foreach (var column in grid.Columns)
        {
            int position = Array.IndexOf(order, column.SortMemberPath);
            Check(column.SortDirection.HasValue == (position >= 0), "Unexpected sort arrow");
            bool ranked = position >= 0 && order.Length > 1;
            Check(MainWindow.GetSortPriority(column) == (ranked ? position + 1 : 0) &&
                (column.HeaderTemplate != null) == ranked, "Priority on " + column.Header);
        }
    }

    // A fixed input catches changes that a write/read round trip on the same runtime misses.
    private static void CheckStage09Preferences(string path)
    {
        const string settings = """
            {
              "Sort": [
                { "Member": "Folder", "Direction": "Ascending" },
                { "Member": "Name", "Direction": "Descending" }
              ],
              "AutomaticFolderColors": true,
              "ManualColorsOnly": true,
              "Theme": "Dark",
              "ColorIntensity": 65,
              "ColorScope": "Folder cell",
              "ColorPalette": "Cool",
              "PaletteSeed": 3123456789,
              "FolderColors": { "Arcade": 1122867 },
              "ItemColors": [{
                "Location": "0123456789ABCDEF0123456789ABCDEF0123456789ABCDEF0123456789ABCDEF",
                "Stamp": "FEDCBA9876543210FEDCBA9876543210FEDCBA9876543210FEDCBA9876543210",
                "Label": "Alpha",
                "Rgb": 4478310
              }]
            }
            """;
        File.WriteAllText(path, settings);
        Command("LoadViewPreferences", path);
        Indicators(nameof(GdItem.Folder), nameof(GdItem.Name));
        Expect(1, 10, 2, 20, 100, 0);
        Check(File.ReadAllText(path) == settings && window.Theme == "Dark" && window.ColorMode == 1 &&
            window.ColorIntensity == 65 && window.ColorScope == "Folder cell" && window.ColorPalette == "Cool",
            "Stage 09 settings changed on load");

        window.ColorIntensity = 70;
        using var old = JsonDocument.Parse(settings);
        using var saved = JsonDocument.Parse(File.ReadAllText(path));
        foreach (var property in old.RootElement.EnumerateObject())
        {
            var actual = saved.RootElement.GetProperty(property.Name);
            Check(property.Name == "ColorIntensity" ? actual.GetInt32() == 70 :
                JsonElement.DeepEquals(property.Value, actual), "Changed legacy setting " + property.Name);
        }
        Console.WriteLine("PASS NET10-01 Stage 09 view.json, sort priority, theme and color overrides after editing");
    }

    private static void CheckMultiSort()
    {
        var items = Card.ItemList;
        items.Clear();
        Card.UndoManager.Clear();
        var source = new[]
        {
            Game(1, "openMenu", "", "MENU", "1/1", 1, "J"),
            Game(2, "Alpha", "Arcade", "B2", "1/1", 10, "U"),
            Game(10, "Zulu", "Arcade", "C3", "1/1", 20, "E"),
            Game(20, "alpha", "Arcade", "A1", "1/1", 2, "J"),
            Game(100, "Bravo", "RPG", "D4", "1/1", 1, "J"),
            Game(0, "Omega", null, "E5", "1/1", 0, "U")
        };
        foreach (var game in source)
            items.Add(game);
        int changes = 0;
        items.CollectionChanged += (_, _) => changes++;
        var root = Path.Combine(Path.GetTempPath(), "gd-view-" + Guid.NewGuid().ToString("N"));
        var path = Path.Combine(root, "view.json");
        const string folder = nameof(GdItem.Folder), title = nameof(GdItem.Name), size = nameof(GdItem.Length);
        try
        {
            Command("LoadViewPreferences", path);
            Select(source[1], source[2]);
            Sort(folder);
            Extend(title);
            Indicators(folder, title);
            Expect(1, 2, 20, 10, 100, 0);
            Extend(size);
            Expect(1, 20, 2, 10, 100, 0);
            Extend(size);
            Extend(title);
            Indicators(folder, title, size);
            Expect(1, 10, 2, 20, 100, 0);
            Check(grid.SelectedItems.Count == 2 && grid.SelectedItems.Contains(source[1]) &&
                grid.SelectedItems.Contains(source[2]), "Lost selection on multi-sort");
            source[3].Name = "Zzz";
            Expect(1, 20, 10, 2, 100, 0);
            source[3].Name = "alpha";
            source[3].Length = ByteSizeLib.ByteSize.FromBytes(15);
            Expect(1, 10, 20, 2, 100, 0);
            source[3].Length = ByteSizeLib.ByteSize.FromBytes(2);
            Expect(1, 10, 2, 20, 100, 0);
            Console.WriteLine("PASS S03-01 independent directions, priorities, live keys, source ties and selection");

            string saved = File.ReadAllText(path);
            window.MenuKindSelected = MenuKind.gdMenu;
            Indicators(title, size);
            Expect(1, 10, 0, 100, 2, 20);
            window.MenuKindSelected = MenuKind.openMenu;
            Indicators(folder, title, size);
            Check(saved == File.ReadAllText(path), "Hidden sort mutated preferences");
            Extend(title);
            Indicators(folder, size);
            Extend(size);
            Indicators(folder);
            Sort(title);
            Indicators(title);
            Command("ClearViewSort_Click", null, null);
            Expect(1, 2, 10, 20, 100, 0);
            File.WriteAllText(path, saved);
            Command("LoadViewPreferences", path);
            Indicators(folder, title, size);
            Expect(1, 10, 2, 20, 100, 0);
            Command("ApplyFilterToGrid", "Alpha");
            Command("ClearViewSort_Click", null, null);
            Expect(2, 20);
            Check(window.IsFilterActive && !window.CanReorder, "Clear sort removed filter");
            Command("ClearFilterFromGrid");
            Command("LoadViewPreferences", path);
            Indicators();
            Check(window.CanReorder, "Cleared keys not persisted");
            CheckStage09Preferences(path);
            File.WriteAllText(path, @"{""Sort"":[{""Member"":""Bogus""},{""Member"":""Name""},{""Member"":""Name""},null]}");
            Command("LoadViewPreferences", path);
            Indicators(title);
            File.WriteAllText(path, "{broken");
            Command("LoadViewPreferences", path);
            Indicators();
            Expect(1, 2, 10, 20, 100, 0);
            Check(changes == 0 && items.SequenceEqual(source) && !Card.UndoManager.CanUndo &&
                !Card.UndoManager.CanRedo, "Multi-sort mutated the card");
            Console.WriteLine("PASS S03-02 key removal, menu modes, settings round trip, reset and malformed input");
        }
        finally
        {
            Command("LoadViewPreferences", (object)null);
            if (Directory.Exists(root))
                Directory.Delete(root, true);
        }
    }
}
#endif
