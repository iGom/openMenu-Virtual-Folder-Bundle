#if WINDOWS
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using GDMENUCardManager.Core;
using System.Windows.Media;
using GDMENUCardManager;

internal static partial class ViewSortChecks
{
    private static IEnumerable<DependencyObject> Visuals(DependencyObject parent)
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            yield return child;
            foreach (var next in Visuals(child))
                yield return next;
        }
    }

    private static void CheckHeader(string member, string rank)
    {
        var header = Visuals(grid).OfType<DataGridColumnHeader>()
            .Single(h => h.Column?.SortMemberPath == member);
        Check(Visuals(header).OfType<TextBlock>().Any(t => t.Text == rank),
            "Missing rendered priority for " + member);
    }

    private static Color RowBackground(GdItem item)
    {
        Pump();
        grid.Measure(new Size(1280, 500));
        grid.Arrange(new Rect(0, 0, 1280, 500));
        grid.UpdateLayout();
        Pump();
        var row = (DataGridRow)grid.ItemContainerGenerator.ContainerFromItem(item);
        Check(row?.Background is SolidColorBrush, "No WPF background for " + item.Name);
        return ((SolidColorBrush)row.Background).Color;
    }

    private static void CheckRowColors()
    {
        var items = Card.ItemList;
        Command("ClearViewSort_Click", null, null);
        items.Clear();
        Card.UndoManager.Clear();
        var menu = Game(1, "openMenu", "Arcade", "MENU", "1/1", 1, "J");
        var a = Game(2, "Zulu", "Arcade", "SAME", "1/2", 2, "J");
        var b = Game(3, "Alpha", "Arcade", "SAME", "2/2", 3, "J");
        var c = Game(4, "Bravo", @"Action\Arcade", "SAME", "1/1", 4, "J");
        var other = Game(0, "None", null, "BLANK", "1/1", 5, "E");
        var source = new[] { menu, a, b, c, other };
        foreach (var game in source)
            items.Add(game);
        a.AlternativeFolders.Add(c.Folder);
        Select();
        var neutral = SystemColors.WindowColor;
        var arcade = RowBackground(a);
        Check(RowBackground(menu) == neutral && RowBackground(other) == neutral, "Menu or unassigned tint");
        Check(arcade == RowBackground(b) && arcade != neutral && arcade != RowBackground(c),
            "Primary path should determine the composite row background");

        Sort(nameof(GdItem.Folder));
        Extend(nameof(GdItem.Name));
        Expect(1, 4, 3, 2, 0);
        Check(RowBackground(a) == arcade, "Display order changed color");
        CheckHeader(nameof(GdItem.Folder), "1");
        CheckHeader(nameof(GdItem.Name), "2");
        a.AlternativeFolders.Clear();
        a.Folder = c.Folder;
        Check(RowBackground(a) == RowBackground(c), "Folder reassignment did not recolor");
        a.Folder = b.Folder;
        window.Filter = "Zulu";
        Check(RowBackground(a) == Color.FromRgb(251, 240, 196), "Search must override folder color");
        Select(a);
        Check(RowBackground(a) == SystemColors.HighlightColor, "Selection must override search");
        Select();
        window.Filter = null;
        Check(RowBackground(a) == arcade, "Clearing selection and search lost the folder color");
        window.MenuKindSelected = MenuKind.gdMenu;
        Check(RowBackground(a) == neutral, "Folder colors leaked into gdMenu");
        window.MenuKindSelected = MenuKind.openMenu;
        Check(RowBackground(a) == arcade, "openMenu tint did not return");
        Console.WriteLine("PASS S04-02 WPF row backgrounds, shared serial, menu, folder changes, sorting, search and selection");

        var root = Path.Combine(Path.GetTempPath(), "gd-colors-" + Guid.NewGuid().ToString("N"));
        var path = Path.Combine(root, "view.json");
        try
        {
            Command("LoadViewPreferences", path);
            Sort(nameof(GdItem.Name));
            window.AutomaticFolderColors = false;
            Check(RowBackground(a) == neutral, "Folder colors still active");
            Command("LoadViewPreferences", (object)null);
            Check(RowBackground(a) == arcade, "Default color setting");
            Command("LoadViewPreferences", path);
            Indicators(nameof(GdItem.Name));
            Check(!window.AutomaticFolderColors && RowBackground(a) == neutral, "Color switch not persisted");
            window.AutomaticFolderColors = true;
            Check(RowBackground(a) == arcade && items.SequenceEqual(source) &&
                items.Select(x => x.SdNumber).SequenceEqual(new[] { 1, 2, 3, 4, 0 }) &&
                !Card.UndoManager.CanUndo && !Card.UndoManager.CanRedo, "Colors changed card state");
            Console.WriteLine("PASS S04-03 local color switch persists alongside sort keys without changing card history");
        }
        finally
        {
            Command("LoadViewPreferences", (object)null);
            if (Directory.Exists(root))
                Directory.Delete(root, true);
        }
    }

    private static void CheckPalette()
    {
        var tint = typeof(FolderColorConverter).GetMethod("Tint", BindingFlags.Static | BindingFlags.NonPublic);
        Color Sample(string folder, bool dark) => (Color)tint.Invoke(null, new object[] { folder, dark });
        // Fixed samples catch process-randomized hashing, including between separate CI runs.
        Check(Sample("Arcade", false) == Color.FromRgb(219, 243, 252), "Light Arcade tint");
        Check(Sample("Arcade", true) == Color.FromRgb(40, 63, 72), "Dark Arcade tint");
        Check(Sample(@"Action\Arcade", false) == Color.FromRgb(221, 212, 248) &&
            Sample(@"Fighting\Arcade", false) == Color.FromRgb(240, 205, 244), "Parent path ignored");
        Console.WriteLine("PASS S04-01 stable light and dark tints for full primary paths");
    }
}
#endif
