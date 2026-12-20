using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using GDMENUCardManager.Core;

namespace GDMENUCardManager
{
    public partial class MainWindow
    {
        public bool CanApplyViewOrder => !IsBusy && !IsFilterActive && !HasTextFilter &&
            !HasFolderFilter && (HasViewSort || GroupByFolder) && Manager.ItemList.Count > 1;

        private string ClearFiltersHint => HasTextFilter && HasFolderFilter ? "Clear the text and folder filters first."
            : HasFolderFilter ? "Clear the folder filter first." : "Clear the text filter first.";

        public string ApplyOrderHint => IsBusy ? "Wait for the current operation to finish."
            : IsFilterActive ? ClearFiltersHint
            : Manager.ItemList.Count < 2 ? "Load a list with at least two rows."
            : !HasViewSort && !GroupByFolder ? "Sort a column or group by folder first."
            : "Use the full view as the save order, including all collapsed groups. You can undo this before saving.";

        public string SaveOrderHint => IsFilterActive ? ClearFiltersHint
            : HasViewSort || GroupByFolder ? "Save uses the underlying list order. To save this view, use Apply View Order first."
            : "Save changes and rebuild the menu in the current list order.";

        private void UpdateOrderHint()
        {
            ViewSortHint.Text = HasViewSort
                ? "  •  View only. Shift+click to add or cycle a sort key."
                : GroupByFolder ? "  •  Grouping changes the view only."
                : "  •  Click a header to sort the view.";
        }

        private void NotifyOrderCommands()
        {
            RaisePropertyChanged(nameof(CanReorder));
            RaisePropertyChanged(nameof(CanApplyViewOrder));
            RaisePropertyChanged(nameof(ApplyOrderHint));
            RaisePropertyChanged(nameof(SaveOrderHint));
        }

        private void ApplyViewOrder_Click(object sender, RoutedEventArgs e) =>
            ApplyViewOrder(() => MessageBox.Show(this,
                "Use this view as the new order for the entire list?\n\n" +
                "This affects the order and future SD numbering of ALL games, including collapsed groups " +
                "and rows outside the visible area. The menu stays at SD 01.\n\n" +
                "Sorting and grouping will be cleared. You can Undo or Redo until Save Changes " +
                "renumbers the folders and rebuilds the menu.",
                "Apply View Order", MessageBoxButton.YesNo, MessageBoxImage.Warning,
                MessageBoxResult.No) == MessageBoxResult.Yes);

        private void ApplyViewOrder(Func<bool> confirm)
        {
            if (!CanApplyViewOrder || !CommitGridEdit() || dg1.Items.Filter != null)
                return;

            // ItemCollection enumerates every leaf in group order, independent of
            // virtualization, selection and the current state of each expander.
            var source = Manager.ItemList.ToList();
            var order = dg1.Items.Cast<GdItem>().ToList();
            var remaining = new HashSet<GdItem>(source, ReferenceEqualityComparer.Instance);
            if (remaining.Count != source.Count || order.Count != source.Count ||
                order.Any(item => item == null || !remaining.Remove(item)))
                return;

            // A modal prompt pumps the dispatcher. Reject a stale snapshot.
            if (!confirm())
                return;
            if (!CanApplyViewOrder || dg1.Items.Filter != null ||
                !Manager.ItemList.SequenceEqual(source, ReferenceEqualityComparer.Instance) ||
                !dg1.Items.Cast<GdItem>().SequenceEqual(order, ReferenceEqualityComparer.Instance))
            {
                ViewSortHint.Text = "  •  The list changed. Review it and apply again.";
                return;
            }

            var selected = dg1.SelectedItems.Cast<GdItem>().ToArray();
            var menu = order.FirstOrDefault(i => i.SdNumber == 1) ?? order.FirstOrDefault(i => i.IsMenuItem);
            if (menu != null && order[0] != menu)
            {
                order.Remove(menu);
                order.Insert(0, menu);
            }

            GroupByFolder = false;
            SetViewOrder(new List<GameSortKey>());
            if (!source.SequenceEqual(order, ReferenceEqualityComparer.Instance))
            {
                var change = new ListReorderOperation("Apply View Order")
                {
                    ItemList = Manager.ItemList, OldOrder = source, NewOrder = order
                };
                change.Redo();
                Manager.UndoManager.RecordChange(change);
            }
            RestoreSelection(selected);
        }
    }
}
