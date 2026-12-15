using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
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

            if (View.Filter != null || e.Action == NotifyCollectionChangedAction.Move)
                QueueRefresh();
            else
                CollectionChanged?.Invoke(this, e);
        }

        private void ItemChanged(object sender, PropertyChangedEventArgs e)
        {
            if (View.Filter != null && e.PropertyName is nameof(GdItem.Name) or nameof(GdItem.ProductNumber))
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
