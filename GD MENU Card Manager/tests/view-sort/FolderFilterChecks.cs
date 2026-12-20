#if WINDOWS
using System;
using System.Linq;
using System.Windows.Controls;
using System.Windows.Documents;
using GDMENUCardManager;
using GDMENUCardManager.Core;

internal static partial class ViewSortChecks
{
    private static GdItem[] FolderSample()
    {
        var rows = new[]
        {
            Game(1, "openMenu", "", "MENU", "1/1", 1, "J"),
            Game(2, "Zulu", "Arcade", "AB2", "1/1", 1, "J"),
            Game(3, "Alpha", "RPG", "AB3", "1/1", 1, "U"),
            Game(4, "Delta", "Arcade", "X4", "1/1", 1, "E"),
            Game(5, "Bravo", @"Arcade\Shooters", "X5", "1/1", 1, "J"),
            Game(6, "Charlie", null, "X6", "1/1", 1, "J")
        };
        rows[2].AlternativeFolders = new() { "Arcade", "Favorites" };
        rows[3].AlternativeFolders = new() { "Favorites" };
        Card.ItemList.Clear();
        Card.UndoManager.Clear();
        foreach (var game in rows)
            Card.ItemList.Add(game);
        Select();
        return rows;
    }

    private static void CheckFolderFilter()
    {
        var source = FolderSample();
        Sort(nameof(GdItem.Name));
        Command("SetFolderFilter", new[] { "Arcade" }, false);
        Expect(4, 2);
        Command("SetFolderFilter", new[] { "Arcade", "Favorites" }, true);
        Expect(3, 4, 2);
        Command("ButtonMoveUp_Click", null, null);
        Check(!window.CanReorder && window.HasFolderFilter, "Moves enabled under folder filter");
        Command("ApplyFilterToGrid", "AB");
        Expect(3, 2);
        var count = (Run)window.FindName("FilteredRowCount");
        window.Filter = "Delta";
        Pump();
        Check(count.Text == "2" && window.AppliedTextFilter == "AB", "Lost the active filter while searching");
        Command("ClearTextFilter_Click", null, null);
        Expect(3, 4, 2);
        Check(count.Text == "3" && window.Filter == "Delta" && source[3].IsMatch && !window.HasTextFilter &&
            window.HasFolderFilter && window.IsFilterActive, "Text reset lost query or folder filter");
        Command("ApplyFilterToGrid", "AB");
        Console.WriteLine("PASS S09-04 applied text, filtered row count and independent text reset during search");
        source[2].AlternativeFolders = new() { "Other" };
        Expect(2);
        source[2].AlternativeFolders = new() { "Arcade", "Favorites" };
        Expect(3, 2);
        source[1].Folder = "Other";
        Expect(3);
        source[1].Folder = "Arcade";
        Command("ClearFolders_Click", null, null);
        Check(!window.HasFolderFilter && window.IsFilterActive, "Folder reset lost text filter");
        Expect(3, 2);
        Command("ClearFilterFromGrid");
        Command("SetFolderFilter", new[] { "" }, false);
        Expect(6);
        Command("SetFolderFilter", new[] { "Arcade", "Favorites" }, true);
        var extra = Game(7, "Echo", "Arcade", "X7", "1/1", 1, "J");
        Card.ItemList.Insert(2, extra);
        Expect(3, 4, 7, 2);
        Card.ItemList.Remove(extra);
        Expect(3, 4, 2);
        Console.WriteLine("PASS S06-01 exact and alternative paths, no duplicates, text intersection, live edits and insertion");

        var picker = new FolderFilterWindow(source.Skip(1), null, true);
        ((TextBox)picker.FindName("Find")).Text = "fav";
        typeof(FolderFilterWindow).GetMethod("SelectShown_Click", Private).Invoke(picker, new object[] { null, null });
        Check(picker.SelectedPaths.SequenceEqual(new[] { "Favorites" }), "Additional-only folder choice");
        Select(source[1]);
        Command("ContextMenu_Opened", grid.FindResource("rowmenu"), null);
        Command("ShowFolder_Click", null, null);
        Expect(3, 4, 2);
        Command("SelectFolder_Click", null, null);
        Check(grid.SelectedItems.Cast<GdItem>().ToHashSet().SetEquals(source.Skip(1).Take(3)), "Wrong selection");
        window.MenuKindSelected = MenuKind.gdMenu;
        Check(!window.IsFilterActive && !window.HasFolderFilter, "Invisible folder filter");
        window.MenuKindSelected = MenuKind.openMenu;
        Select(source[1]);
        Command("ContextMenu_Opened", grid.FindResource("rowmenu"), null);
        Command("ShowFolder_Click", null, null);
        Command("ClearViewSort_Click", null, null);
        Expect(2, 4);
        Command("SelectFolder_Click", null, null);
        Check(grid.SelectedItems.Count == 2 && !window.CanReorder, "Primary-only selection or guard");
        Command("ClearFilterFromGrid");
        Expect(1, 2, 3, 4, 5, 6);
        Check(window.CanReorder && Card.ItemList.SequenceEqual(source) && !Card.UndoManager.CanUndo &&
            !Card.UndoManager.CanRedo, "Folder operations mutated the card");
        Console.WriteLine("PASS S06-02..03 folder picker search, row commands, mode change and history");
    }
}
#endif
