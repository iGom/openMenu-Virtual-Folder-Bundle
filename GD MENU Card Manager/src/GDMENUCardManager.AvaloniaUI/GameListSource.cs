using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using Avalonia.Collections;
using Avalonia.Threading;
using GDMENUCardManager.Core;

namespace GDMENUCardManager
{
    // A read-only bridge. A source index is valid for an incremental grid
    // notification only while the grid shows the entire list in card order.
    internal sealed class GameListSource : IEnumerable<GdItem>, INotifyCollectionChanged, IDisposable
    {
        private readonly ObservableCollection<GdItem> _items;
        private readonly HashSet<GdItem> _tracked = new();
        private bool _pending;
        private bool _disposed;

        public DataGridCollectionView View { get; }
        public GameViewComparer Sort { get; private set; }
        public event NotifyCollectionChangedEventHandler CollectionChanged;
        public event Action FilterEmptied;

        public GameListSource(ObservableCollection<GdItem> items)
        {
            _items = items;
            View = new DataGridCollectionView(this);
            _items.CollectionChanged += ItemsChanged;
            foreach (var item in items)
                Track(item);
        }

        // Expose the actual path/direction to the native header arrows. The
        // comparer already handles descending keys without reversing menu/ties.
        private sealed class GameSortDescription : DataGridSortDescription
        {
            public override string PropertyPath { get; }
            public override ListSortDirection Direction { get; }
            public override IComparer<object> Comparer { get; }

            public GameSortDescription(GameViewComparer sort)
            {
                PropertyPath = sort.Member;
                Direction = sort.Direction;
                Comparer = System.Collections.Generic.Comparer<object>.Create(
                    (x, y) => sort.Compare((GdItem)x, (GdItem)y));
            }
        }

        public void ToggleSort(string member)
        {
            var direction = GameViewComparer.NextDirection(Sort?.Member == member ? Sort.Direction : null);
            SetSort(direction.HasValue ? new GameViewComparer(_items, member, direction.Value) : null);
        }

        public void ClearSort() => SetSort(null);

        private void SetSort(GameViewComparer sort)
        {
            using (View.DeferRefresh())
            {
                Sort = sort;
                View.SortDescriptions.Clear();
                if (sort != null)
                    View.SortDescriptions.Add(new GameSortDescription(sort));
            }
        }

        public IEnumerator<GdItem> GetEnumerator() => _items.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        private void Track(GdItem item)
        {
            if (_tracked.Add(item))
                item.PropertyChanged += ItemChanged;
        }

        private void UntrackAll()
        {
            foreach (var item in _tracked)
                item.PropertyChanged -= ItemChanged;
            _tracked.Clear();
        }

        private void ItemsChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.Action == NotifyCollectionChangedAction.Reset)
            {
                UntrackAll();
                foreach (var item in _items)
                    Track(item);
            }
            else if (e.Action != NotifyCollectionChangedAction.Move)
            {
                if (e.OldItems != null)
                    foreach (GdItem item in e.OldItems)
                        if (_tracked.Remove(item))
                            item.PropertyChanged -= ItemChanged;
                if (e.NewItems != null)
                    foreach (GdItem item in e.NewItems)
                        Track(item);
            }

            Sort?.UpdatePositions(_items, e);
            if (_pending || Sort != null || View.Filter != null || e.Action == NotifyCollectionChangedAction.Move)
                QueueRefresh();
            else
                CollectionChanged?.Invoke(this, e);
        }

        private void ItemChanged(object sender, PropertyChangedEventArgs e)
        {
            bool affectsFilter = View.Filter != null &&
                e.PropertyName is nameof(GdItem.Name) or nameof(GdItem.ProductNumber);
            if (affectsFilter || Sort?.LiveProperties.Contains(e.PropertyName) == true)
                QueueRefresh();
        }

        // Collapse a batch (including Clear + Add in Undo) into one refresh.
        // Title and Folder are two-way bindings. Never move a row mid-keystroke.
        private void QueueRefresh()
        {
            if (_pending)
                return;
            _pending = true;
            Dispatcher.UIThread.Post(Flush);
        }

        public void Flush()
        {
            if (!_pending || _disposed || View.IsEditingItem)
                return;

            _pending = false;
            View.Refresh();
            if (View.Filter != null && View.IsEmpty)
                FilterEmptied?.Invoke();
        }

        public void Dispose()
        {
            _disposed = true;
            _items.CollectionChanged -= ItemsChanged;
            UntrackAll();
        }
    }
}
