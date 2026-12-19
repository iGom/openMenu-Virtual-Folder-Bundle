#if WINDOWS
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using GDMENUCardManager.Core;

internal static partial class ViewSortChecks
{
    private static Expander GroupFor(GdItem item)
    {
        Pump();
        grid.Measure(new Size(1260, 670));
        grid.Arrange(new Rect(0, 0, 1260, 670));
        grid.UpdateLayout();
        Pump();
        return Visuals(grid).OfType<Expander>()
            .Single(x => x.DataContext is CollectionViewGroup group && group.Items.Contains(item));
    }

    private static void CheckGrouping()
    {
        var root = Path.Combine(Path.GetTempPath(), "groups-" + Guid.NewGuid().ToString("N"));
        string settings = Path.Combine(root, "view.json");
        var rows = FolderSample();
        var view = CollectionViewSource.GetDefaultView(Card.ItemList);
        try
        {
            Command("LoadViewPreferences", settings);
            Command("SetFolderColor", "Arcade", 0x203040);
            window.ColorMode = 1;
            Select(rows[2]);
            window.GroupByFolder = true;
            Expect(1, 2, 4, 3, 5, 6);
            Check(view.Groups.Count == 5 && grid.SelectedItem == rows[2] && !window.CanReorder,
                "Grouping changed the selection, duplicated a folder or allowed moves");
            Command("ButtonMoveDown_Click", null, null);
            Check(Card.ItemList.SequenceEqual(rows) && !Card.UndoManager.CanUndo, "Grouped move");
            var arcade = GroupFor(rows[1]);
            Check(arcade == GroupFor(rows[3]) && arcade != GroupFor(rows[4]), "Nested primary path");
            Select(rows[1], rows[2]);
            arcade.IsExpanded = false;
            Pump();
            Check(grid.SelectedItems.Count == 1 && grid.SelectedItem == rows[2], "Hidden selection retained");
            Sort(nameof(GdItem.Name));
            Check(!GroupFor(rows[1]).IsExpanded, "Expansion state lost on sort");
            window.Filter = "Zulu";
            Command("ButtonSearch_Click", null, null);
            Check(GroupFor(rows[1]).IsExpanded && grid.SelectedItem == rows[1], "Search did not reveal match");
            Command("CollapseFolders_Click", null, null);
            Check(!GroupFor(rows[1]).IsExpanded && !GroupFor(rows[5]).IsExpanded, "Collapse all");
            Command("ExpandFolders_Click", null, null);
            Check(GroupFor(rows[1]).IsExpanded && GroupFor(rows[5]).IsExpanded, "Expand all");
            Console.WriteLine("PASS S07-01 primary groups, nested paths, hidden selection, search, expansion and movement guards");

            rows[1].Folder = "RPG";
            Check(GroupFor(rows[1]) == GroupFor(rows[2]), "Live folder reassignment");
            rows[1].Folder = "Arcade";
            Check(GroupFor(rows[1]) == GroupFor(rows[3]), "Group did not return");
            Extend(nameof(GdItem.Length));
            Command("SetFolderFilter", new[] { "Arcade" }, true);
            Command("ApplyFilterToGrid", "AB");
            Check(view.Groups.Count == 2 && grid.Items.Count == 2 && GroupFor(rows[1]) != GroupFor(rows[2]),
                "Alternative match changed primary group");
            Select(rows[1]);
            Command("ResetView_Click", null, null);
            Expect(1, 2, 3, 4, 5, 6);
            Indicators();
            Check(!window.GroupByFolder && view.Groups == null && !window.IsFilterActive &&
                !window.HasFolderFilter && window.Filter == null && window.CanReorder &&
                grid.SelectedItem == rows[1], "Reset left a hidden restriction or lost the current game");
            Select();
            Command("LoadViewPreferences", settings);
            Indicators();
            Check(window.ColorMode == 1 && RowBackground(rows[1]) == System.Windows.Media.Color.FromRgb(32, 48, 64),
                "Reset changed the persisted colors");
            window.GroupByFolder = true;
            window.MenuKindSelected = MenuKind.gdMenu;
            Check(!window.GroupByFolder && window.CanReorder, "Grouped in gdMenu");
            window.MenuKindSelected = MenuKind.openMenu;
            Check(!Card.UndoManager.CanUndo && !Card.UndoManager.CanRedo && Card.ItemList.SequenceEqual(rows),
                "Presentation affected card history or order");
            Console.WriteLine("PASS S07-02..03 live groups, intersecting filters, Reset View, saved colors and source order");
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
