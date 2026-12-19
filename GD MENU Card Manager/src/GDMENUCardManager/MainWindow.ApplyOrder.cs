using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using GDMENUCardManager.Core;

namespace GDMENUCardManager
{
    public partial class MainWindow
    {
        public bool CanApplyViewOrder => !IsBusy && !IsFilterActive && _appliedText == null &&
            !HasFolderFilter && (HasViewSort || GroupByFolder) && Manager.ItemList.Count > 1;

        private void NotifyOrderCommands()
        {
            RaisePropertyChanged(nameof(CanReorder));
            RaisePropertyChanged(nameof(CanApplyViewOrder));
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
            if (!confirm() || !CanApplyViewOrder || dg1.Items.Filter != null ||
                !Manager.ItemList.SequenceEqual(source, ReferenceEqualityComparer.Instance) ||
                !dg1.Items.Cast<GdItem>().SequenceEqual(order, ReferenceEqualityComparer.Instance))
                return;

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
