#if WINDOWS
using System;
using System.Linq;
using System.ComponentModel;
using System.Reflection;
using System.Windows.Controls;
using GDMENUCardManager.Core;

internal static partial class ViewSortChecks
{
    private static void Select(params GdItem[] games)
    {
        grid.SelectedItems.Clear();
        foreach (var game in games)
            grid.SelectedItems.Add(game);
    }

    private static void EditFolder(GdItem game, string text, DataGridEditAction action)
    {
        var column = grid.Columns.Single(c => c.SortMemberPath == nameof(GdItem.Folder));
        var row = new DataGridRow { DataContext = game };
        var begin = new DataGridBeginningEditEventArgs(column, row, null);
        Command("DataGrid_BeginningEdit", grid, begin);
        Check(!begin.Cancel, "Cannot edit selected folder");
        var editor = new ComboBox { IsEditable = true, Text = text };
        var end = new DataGridCellEditEndingEventArgs(column, row, editor, action);
        Command("DataGrid_CellEditEnding", grid, end);
        Check(!end.Cancel, "Unexpected validation failure");
    }

    private static void CheckInteraction()
    {
        var items = Card.ItemList;
        var history = Card.UndoManager;
        items.Clear();
        history.Clear();
        var menu = Game(1, "openMenu", "", "MENU", "1/1", 1, "J");
        var a = Game(2, "Beta", "Puzzle", "DE20", "1/1", 2, "U");
        var b = Game(3, "Alpha", "Arcade", "BC30", "1/1", 3, "E");
        var c = Game(4, "Gamma", "Other", "ZZ40", "1/1", 4, "U");
        var source = new[] { menu, a, b, c };
        foreach (var game in source)
            items.Add(game);

        Sort(nameof(GdItem.Folder));
        Select(a);
        EditFolder(a, "Discard", DataGridEditAction.Cancel);
        Check(a.Folder == "Puzzle" && !history.CanUndo, "Cancelled folder edit");
        EditFolder(a, @" Action \\ Shooter ", DataGridEditAction.Commit);
        Expect(1, 2, 3, 4);
        Check(a.Folder == @"Action\Shooter" && grid.SelectedItem == a && history.UndoCount == 1,
            "Committed folder, selection or history");
        Command("ButtonUndo_Click", null, null);
        Expect(1, 3, 4, 2);
        Check(a.Folder == "Puzzle" && history.CanRedo, "Folder undo");
        Console.WriteLine("PASS S02-02 folder commit and cancel, live sort and Undo");

        window.Filter = "a";
        Command("ButtonFilter_Click", null, null);
        Expect(3, 4, 2);
        Check(!history.CanUndo && history.CanRedo && !window.CanReorder, "Filter consumed card history");
        Select(a);
        Command("ButtonSearch_Click", null, null);
        Check(grid.SelectedItem == b, "Search wrap in sorted, filtered grid");
        b.Name = "Echo";
        Expect(4, 2);
        Check(!b.IsMatch, "Stale title match");
        b.ProductNumber = "AX30";
        Expect(3, 4, 2);
        Check(b.IsMatch, "Serial match did not return");
        window.Filter = "Beta";
        Expect(3, 4, 2);
        Check(a.IsMatch && !b.IsMatch, "Applied filter changed with search text");
        Command("ButtonFilterReset_Click", null, null);
        Check(!a.IsMatch && !window.IsFilterActive && history.CanRedo, "Reset lost Redo");
        Command("ButtonRedo_Click", null, null);
        Check(a.Folder == @"Action\Shooter", "Folder redo on wrong row");
        Command("ButtonUndo_Click", null, null);
        Console.WriteLine("PASS S02-01 live filtering, search wrap, highlights and Redo preservation");

        Select(menu, b);
        Command("ButtonRemoveGame_Click", null, null);
        Expect(1, 4, 2);
        Command("ButtonUndo_Click", null, null);
        Expect(1, 3, 4, 2);
        Check(items.SequenceEqual(source), "Undo must use the source index");
        Select(b, a);
        Command("ButtonMoveDown_Click", null, null);
        Check(items.SequenceEqual(source), "Move while sorted");
        Sort(nameof(GdItem.Folder), ListSortDirection.Descending);
        Sort(nameof(GdItem.Folder), null);
        Command("ButtonMoveDown_Click", null, null);
        Expect(1, 4, 2, 3);
        Command("ButtonUndo_Click", null, null);
        Expect(1, 2, 3, 4);
        Check(grid.SelectedItems.Count == 2 && grid.SelectedItems.Contains(b) && grid.SelectedItems.Contains(a),
            "Selection lost after reorder Undo");
        Command("ButtonRedo_Click", null, null);
        Expect(1, 4, 2, 3);
        Command("ButtonMoveUp_Click", null, null);
        Expect(1, 2, 3, 4);
        Console.WriteLine("PASS S02-03 removal, menu protection, source moves and selection across Undo/Redo");

        var reorder = typeof(MainWindow).Assembly.GetType("GDMENUCardManager.DragDropHandler")
            .GetMethod("Reorder", BindingFlags.Static | BindingFlags.NonPublic);
        object Drop(int index, params GdItem[] rows) => reorder.Invoke(null, new object[] { items, rows, index });
        Check(Drop(0, b) == null && Drop(3, menu) == null && Drop(2, b, a) == null &&
            Drop(4, new GdItem()) == null && items.SequenceEqual(source), "Invalid drop accepted");
        Check(Drop(4, b, a) != null, "Valid drop rejected");
        Expect(1, 4, 2, 3);
        Check(Drop(1, b, a) != null && items.SequenceEqual(source), "Reverse drop used click order");
        Console.WriteLine("PASS S02-04 source-order drops in both directions and invalid targets");
    }
}
#endif
