using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using GDMENUCardManager.Core;

namespace GDMENUCardManager
{
    public partial class MainWindow
    {
        private string _preferencesPath;
        private ViewPreferences _preferences = new();

        private void LoadViewPreferences(string path)
        {
            _preferencesPath = path;
            _preferences = ViewPreferences.Read(path,
                dg1.Columns.Where(c => c.CanUserSort).Select(c => c.SortMemberPath));
            ThemeManager.Apply(_preferences.Theme);
            RaisePropertyChanged(nameof(Theme));
            ApplyAvailableKeys();
            _activeColors.Clear();
            RefreshColors(false);
        }

        private void SaveViewPreferences()
        {
            if (_preferencesPath != null && !_preferences.Write(_preferencesPath))
                ViewSortHint.Text = "  •  View settings could not be saved. Changes apply to this session.";
        }

        public bool HasViewSort => _viewSort != null;

        private void DataGrid_Sorting(object sender, DataGridSortingEventArgs e)
        {
            e.Handled = true;
            SortHeader(e.Column, (Keyboard.Modifiers & ModifierKeys.Shift) != 0);
        }

        private void SortHeader(DataGridColumn column, bool extend)
        {
            if (!column.CanUserSort || column.Visibility != Visibility.Visible || !CommitGridEdit())
                return;

            var keys = _viewSort?.Keys.ToList() ?? new List<GameSortKey>();
            string member = column.SortMemberPath;
            if (!extend && (keys.Count != 1 || keys[0].Member != member))
                keys.Clear();

            int index = keys.FindIndex(key => key.Member == member);
            if (index < 0)
                keys.Add(new GameSortKey(member, ListSortDirection.Ascending));
            else if (GameViewComparer.NextDirection(keys[index].Direction) is ListSortDirection next)
                keys[index] = new GameSortKey(member, next);
            else
                keys.RemoveAt(index);

            SetViewOrder(keys);
        }

        private void ClearViewSort_Click(object sender, RoutedEventArgs e)
        {
            if (CommitGridEdit())
                SetViewOrder(new List<GameSortKey>());
        }

        private void SetViewOrder(List<GameSortKey> keys)
        {
            _preferences.Sort = keys;
            ApplyAvailableKeys();
            SaveViewPreferences();
        }

        private void ApplyAvailableKeys()
        {
            // Menu detection passes through None during a reload. Temporarily hide
            // unsupported keys without overwriting the user's saved openMenu order.
            var visible = dg1.Columns.Where(c => c.Visibility == Visibility.Visible && c.CanUserSort)
                .Select(c => c.SortMemberPath).ToHashSet();
            var keys = _preferences.Sort.Where(k => visible.Contains(k.Member)).ToList();
            if (keys.SequenceEqual(_viewSort?.Keys ?? Array.Empty<GameSortKey>()))
                return;
            if (!CommitGridEdit())
                dg1.CancelEdit(DataGridEditingUnit.Row);

            var view = (ListCollectionView)CollectionViewSource.GetDefaultView(Manager.ItemList);
            using (view.DeferRefresh())
            {
                _viewSort = keys.Count == 0 ? null : new GameViewComparer(Manager.ItemList, keys);
                view.CustomSort = _viewSort;
                view.LiveSortingProperties.Clear();
                if (_viewSort != null)
                    foreach (var property in _viewSort.LiveProperties)
                        view.LiveSortingProperties.Add(property);
                view.IsLiveSorting = HasViewSort;
            }

            foreach (var column in dg1.Columns)
            {
                int index = keys.FindIndex(k => k.Member == column.SortMemberPath);
                column.SortDirection = index < 0 ? null : keys[index].Direction;
                bool ranked = index >= 0 && keys.Count > 1;
                SetSortPriority(column, ranked ? index + 1 : 0);
                column.HeaderTemplate = ranked ? (DataTemplate)FindResource("RankedSortHeader") : null;
            }

            ViewSortHint.Text = HasViewSort
                ? "  •  Display only. Shift+click to add or cycle a sort key."
                : "  •  Click a header to sort the view.";
            RaisePropertyChanged(nameof(HasViewSort));
            NotifyOrderCommands();
        }

        // Keep Header unchanged. The existing edit and metadata handlers read its value.
        public static readonly DependencyProperty SortPriorityProperty = DependencyProperty.RegisterAttached(
            "SortPriority", typeof(int), typeof(MainWindow), new PropertyMetadata(0));
        public static int GetSortPriority(DependencyObject target) => (int)target.GetValue(SortPriorityProperty);
        public static void SetSortPriority(DependencyObject target, int priority) =>
            target.SetValue(SortPriorityProperty, priority);
    }
}
