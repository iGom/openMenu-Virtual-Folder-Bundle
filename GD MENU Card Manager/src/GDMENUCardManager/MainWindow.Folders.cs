using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Data;
using GDMENUCardManager.Core;

namespace GDMENUCardManager
{
    public partial class MainWindow
    {
        // A null set means unrestricted. The empty string is the explicit "No folder" choice.
        private HashSet<string> _filteredFolders;
        private bool _includeAlternatives;
        private string _appliedText;

        public string AppliedTextFilter => _appliedText;
        public bool HasTextFilter => _appliedText != null;
        public bool HasFolderFilter => _filteredFolders != null;
        public string FolderFilterCaption => !HasFolderFilter ? "Folder Filter…" :
            $"Folder Filter ({_filteredFolders.Count})…";
        public string FolderFilterHint => !HasFolderFilter ? "Choose folders to show" :
            string.Join(Environment.NewLine, _filteredFolders.Select(f => f.Length == 0 ? "(No folder)" : f))
            + (_includeAlternatives ? Environment.NewLine + "Includes alternative folders" : "");

        private bool MatchesFolders(GdItem item) => !HasFolderFilter ||
            (IsGame(item) && (_filteredFolders.Contains(item.Folder ?? "") ||
                (_includeAlternatives && item.AlternativeFolders.Any(_filteredFolders.Contains))));

        private bool MatchesView(object value) => value is GdItem item && MatchesFolders(item) &&
            (_appliedText == null || FilterInItem(item, _appliedText));

        private GdItem _contextGame;

        private void ShowFolder_Click(object sender, RoutedEventArgs e)
        {
            if (IsGame(_contextGame))
                SetFolderFilter(new[] { _contextGame.Folder ?? "" }, _includeAlternatives);
        }

        private void SelectFolder_Click(object sender, RoutedEventArgs e)
        {
            if (!IsGame(_contextGame) || !CommitGridEdit())
                return;

            string path = _contextGame.Folder ?? "";
            var matches = dg1.Items.Cast<GdItem>().Where(i => IsGame(i) &&
                ((i.Folder ?? "") == path || (_includeAlternatives && i.AlternativeFolders.Contains(path)))).ToArray();
            dg1.SelectedItems.Clear();
            foreach (var game in matches)
            {
                if (_groups != null)
                    _groups.For(game).Expanded = true;
                dg1.SelectedItems.Add(game);
            }
        }

        private void ChooseFolders_Click(object sender, RoutedEventArgs e)
        {
            if (!CommitGridEdit())
                return;
            var picker = new FolderFilterWindow(Manager.ItemList.Where(IsGame), _filteredFolders, _includeAlternatives)
            {
                Owner = this
            };
            if (picker.ShowDialog() == true)
                SetFolderFilter(picker.SelectedPaths, picker.IncludeAlternatives);
        }

        private void ClearFolders_Click(object sender, RoutedEventArgs e) => SetFolderFilter(null, false);

        private void ClearTextFilter_Click(object sender, RoutedEventArgs e)
        {
            if (!HasTextFilter || !CommitGridEdit())
                return;
            // The search box can already contain a different, unapplied query.
            if (Filter?.Trim() == _appliedText)
                Filter = null;
            _appliedText = null;
            RefreshFilters();
        }

        private void ApplyFilterToGrid(string filterText)
        {
            if (!CommitGridEdit())
                return;
            _appliedText = filterText;
            Filter = filterText;
            RefreshFilters();
        }

        private void SetFolderFilter(string[] folders, bool includeAlternatives)
        {
            if (!CommitGridEdit())
                return;
            _filteredFolders = folders?.Length > 0 && MenuKindSelected == MenuKind.openMenu
                ? folders.Select(f => f ?? "").ToHashSet(StringComparer.Ordinal) : null;
            _includeAlternatives = HasFolderFilter && includeAlternatives;
            RefreshFilters();
        }

        private void ClearFilterFromGrid()
        {
            if (!CommitGridEdit())
                return;
            _appliedText = null;
            _filteredFolders = null;
            _includeAlternatives = false;
            Filter = null;
            RefreshFilters();
        }

        private void RefreshFilters()
        {
            var view = (ListCollectionView)CollectionViewSource.GetDefaultView(Manager.ItemList);
            bool active = _appliedText != null || HasFolderFilter;
            using (view.DeferRefresh())
            {
                view.LiveFilteringProperties.Clear();
                if (_appliedText != null)
                {
                    view.LiveFilteringProperties.Add(nameof(GdItem.Name));
                    view.LiveFilteringProperties.Add(nameof(GdItem.ProductNumber));
                }
                if (HasFolderFilter)
                {
                    view.LiveFilteringProperties.Add(nameof(GdItem.Folder));
                    view.LiveFilteringProperties.Add(nameof(GdItem.SdNumber));
                    view.LiveFilteringProperties.Add(nameof(GdItem.Ip));
                    if (_includeAlternatives)
                        view.LiveFilteringProperties.Add(nameof(GdItem.AlternativeFolders));
                }
                // One predicate per source object, even for multiple matching paths.
                view.Filter = active ? MatchesView : null;
                view.IsLiveFiltering = active;
            }
            IsFilterActive = active;
            RaisePropertyChanged(nameof(AppliedTextFilter));
            RaisePropertyChanged(nameof(HasTextFilter));
            RaisePropertyChanged(nameof(HasFolderFilter));
            RaisePropertyChanged(nameof(FolderFilterCaption));
            RaisePropertyChanged(nameof(FolderFilterHint));
        }
    }
}
