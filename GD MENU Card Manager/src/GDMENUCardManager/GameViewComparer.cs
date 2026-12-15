using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using GDMENUCardManager.Core;

namespace GDMENUCardManager
{
    // Used only by the grid's ListCollectionView. Equal keys keep the current card order.
    internal sealed class GameViewComparer : Comparer<GdItem>
    {
        private readonly string _member;
        private readonly bool _descending;
        private readonly Dictionary<GdItem, int> _positions = new();

        public GameViewComparer(IList<GdItem> source, string member, ListSortDirection direction)
        {
            _member = member;
            _descending = direction == ListSortDirection.Descending;
            UpdatePositions(source);
        }

        public void UpdatePositions(IList<GdItem> source, NotifyCollectionChangedEventArgs change = null)
        {
            // Sort List and Undo rebuild the source with Clear followed by individual Adds.
            if (change?.Action != NotifyCollectionChangedAction.Add || change.NewStartingIndex != _positions.Count)
                _positions.Clear();

            for (int i = _positions.Count; i < source.Count; i++)
                _positions[source[i]] = i;
        }

        public override int Compare(GdItem x, GdItem y)
        {
            // A cached menu row can be missing its IP.BIN name.
            bool xMenu = x.SdNumber == 1 || x.IsMenuItem;
            bool yMenu = y.SdNumber == 1 || y.IsMenuItem;
            if (xMenu != yMenu)
                return xMenu ? -1 : 1;

            int result;
            if (_member == nameof(GdItem.SdNumber))
            {
                if ((x.SdNumber == 0) != (y.SdNumber == 0))
                    return x.SdNumber == 0 ? 1 : -1;
                result = x.SdNumber.CompareTo(y.SdNumber);
            }
            else
            {
                string left = _member == nameof(GdItem.Folder) ? x.Folder : x.Name;
                string right = _member == nameof(GdItem.Folder) ? y.Folder : y.Name;
                bool leftEmpty = string.IsNullOrWhiteSpace(left);
                bool rightEmpty = string.IsNullOrWhiteSpace(right);
                if (leftEmpty != rightEmpty)
                    return leftEmpty ? 1 : -1;
                result = leftEmpty ? 0 : StringComparer.OrdinalIgnoreCase.Compare(left, right);
            }

            if (result == 0)
                return _positions[x].CompareTo(_positions[y]);
            return _descending ? -result : result;
        }
    }
}
