using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using GDMENUCardManager.Core;

namespace GDMENUCardManager
{
    public partial class MainWindow
    {
        private FolderGroups _groups;

        public bool GroupByFolder
        {
            get => _groups != null;
            set
            {
                if (value == GroupByFolder || (value && MenuKindSelected != MenuKind.openMenu))
                    return;
                if (!CommitGridEdit())
                {
                    RaisePropertyChanged();
                    return;
                }
                var view = (ListCollectionView)CollectionViewSource.GetDefaultView(Manager.ItemList);
                using (view.DeferRefresh())
                {
                    view.GroupDescriptions.Clear();
                    view.LiveGroupingProperties.Clear();
                    _groups = value ? new FolderGroups() : null;
                    if (value)
                    {
                        view.GroupDescriptions.Add(_groups);
                        view.LiveGroupingProperties.Add(nameof(GdItem.Folder));
                        view.LiveGroupingProperties.Add(nameof(GdItem.SdNumber));
                        view.LiveGroupingProperties.Add(nameof(GdItem.Ip));
                    }
                    view.IsLiveGrouping = value;
                }
                RaisePropertyChanged();
                UpdateOrderHint();
                NotifyOrderCommands();
            }
        }

        private void ResetView_Click(object sender, RoutedEventArgs e)
        {
            if (IsBusy || !CommitGridEdit())
                return;

            var selected = dg1.SelectedItems.Cast<GdItem>().ToArray();
            GroupByFolder = false;
            ClearFilterFromGrid();
            // Clear the saved preference too, even for keys currently hidden by gdMenu.
            SetViewOrder(new List<GameSortKey>());
            RestoreSelection(selected);
        }

        private void ExpandFolders_Click(object sender, RoutedEventArgs e) => _groups?.ExpandAll(true);

        private void CollapseFolders_Click(object sender, RoutedEventArgs e)
        {
            if (_groups == null || !CommitGridEdit())
                return;
            dg1.SelectedItems.Clear();
            _groups.ExpandAll(false);
        }

        private void FolderCollapsed(object sender, RoutedEventArgs e)
        {
            if (sender is not Expander expander || expander.DataContext is not CollectionViewGroup group)
                return;
            // Do not allow a later Delete or batch edit to affect invisible rows.
            foreach (var item in dg1.SelectedItems.Cast<GdItem>().ToArray())
                if (group.Items.Contains(item))
                    dg1.SelectedItems.Remove(item);
        }
    }
}
