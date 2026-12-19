#if WINDOWS
using System;
using System.Linq;
using System.Windows.Controls;
using GDMENUCardManager.Core;

internal static partial class ViewSortChecks
{
    private static void CheckApplyOrder()
    {
        var rows = FolderSample();
        rows[3].Name = "Aardvark";
        var button = (Button)window.FindName("ApplyOrderButton");
        int prompts = 0;
        void Attempt(bool answer) => Command("ApplyViewOrder", new Func<bool>(() => { prompts++; return answer; }));

        Sort(nameof(GdItem.Length));
        Extend(nameof(GdItem.Name));
        Expect(1, 4, 3, 5, 6, 2);
        Command("ApplyFilterToGrid", "AB");
        Check(!button.IsEnabled, "Text filter allowed Apply");
        Attempt(true);
        Command("ClearFilterFromGrid");
        Command("SetFolderFilter", new[] { "Arcade" }, true);
        Check(!button.IsEnabled, "Folder filter allowed Apply");
        Attempt(true);
        Command("ClearFilterFromGrid");
        window.IsBusy = true;
        Attempt(true);
        window.IsBusy = false;
        Check(prompts == 0 && Card.ItemList.SequenceEqual(rows), "Unsafe Apply prompted or changed source");

        window.GroupByFolder = true;
        GroupFor(rows[1]).IsExpanded = false;
        Expect(1, 4, 2, 3, 5, 6);
        var applied = Rows();
        Select(rows[2]);
        Attempt(false);
        Check(button.IsEnabled && prompts == 1 && window.HasViewSort && window.GroupByFolder &&
            Card.ItemList.SequenceEqual(rows) && !Card.UndoManager.CanUndo, "Cancelled Apply");
        Attempt(true);
        Indicators();
        Check(prompts == 2 && !window.GroupByFolder && !button.IsEnabled && window.CanReorder &&
            Card.ItemList.SequenceEqual(applied) && Rows().SequenceEqual(applied) && grid.SelectedItem == rows[2] &&
            rows.Select(i => i.SdNumber).SequenceEqual(Enumerable.Range(1, 6)) &&
            rows[2].AlternativeFolders.SequenceEqual(new[] { "Arcade", "Favorites" }) &&
            Card.UndoManager.UndoCount == 1, "Apply changed identities, numbers, folders, selection or history");
        Command("ResetView_Click", null, null);
        Check(Rows().SequenceEqual(applied), "Reset undid explicit source order");
        Command("ButtonUndo_Click", null, null);
        Check(Rows().SequenceEqual(rows) && grid.SelectedItem == rows[2], "Undo Apply");
        Sort(nameof(GdItem.SdNumber));
        Attempt(true);
        Check(Card.UndoManager.CanRedo && !Card.UndoManager.CanUndo && !window.HasViewSort, "No-op lost Redo");
        Command("ButtonRedo_Click", null, null);
        Check(Rows().SequenceEqual(applied) && grid.SelectedItem == rows[2], "Redo Apply");
        Console.WriteLine("PASS S08-01 filters, confirmation, full group order, SD identities, Reset, Undo and Redo");

        // A row can arrive while a modal prompt dispatches messages. Never
        // replay the older snapshot over a newly added or pending image.
        rows = FolderSample();
        window.GroupByFolder = true;
        var pending = Game(0, "Zulu", "Arcade", "AB2", "1/1", 1, "J");
        Command("ApplyViewOrder", new Func<bool>(() =>
        {
            Card.ItemList.Add(pending);
            return true;
        }));
        Check(Card.ItemList.SequenceEqual(rows.Append(pending)) && !Card.UndoManager.CanUndo &&
            window.GroupByFolder && window.CanApplyViewOrder, "Stale confirmation discarded a new image");
        Expect(1, 2, 4, 0, 3, 5, 6);
        var grouped = Rows();
        Attempt(true);
        Check(grouped.SequenceEqual(Card.ItemList) && !window.GroupByFolder && !window.HasViewSort &&
            Card.ItemList[3] == pending && pending.SdNumber == 0, "Group-only order with duplicate title or serial");
        Console.WriteLine("PASS S08-01b stale confirmation, grouping without sort and pending game with matching metadata");
    }
}
#endif
