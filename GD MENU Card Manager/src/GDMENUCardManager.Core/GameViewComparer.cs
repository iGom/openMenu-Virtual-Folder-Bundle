using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;

namespace GDMENUCardManager.Core
{
    // One display key. Equal keys keep the current card order in either direction.
    public sealed class GameViewComparer : Comparer<GdItem>
    {
        public string Member { get; }
        public ListSortDirection Direction { get; }
        private readonly Dictionary<GdItem, int> _positions = new();

        public GameViewComparer(IList<GdItem> source, string member, ListSortDirection direction)
        {
            Member = member;
            Direction = direction;
            UpdatePositions(source);
        }

        public static ListSortDirection? NextDirection(ListSortDirection? current) => current switch
        {
            null => ListSortDirection.Ascending,
            ListSortDirection.Ascending => ListSortDirection.Descending,
            _ => null
        };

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
            if (Member == nameof(GdItem.SdNumber))
            {
                if ((x.SdNumber == 0) != (y.SdNumber == 0))
                    return x.SdNumber == 0 ? 1 : -1;
                result = x.SdNumber.CompareTo(y.SdNumber);
            }
            else
            {
                string left = Member == nameof(GdItem.Folder) ? x.Folder : x.Name;
                string right = Member == nameof(GdItem.Folder) ? y.Folder : y.Name;
                bool leftEmpty = string.IsNullOrWhiteSpace(left);
                bool rightEmpty = string.IsNullOrWhiteSpace(right);
                if (leftEmpty != rightEmpty)
                    return leftEmpty ? 1 : -1;
                result = leftEmpty ? 0 : StringComparer.OrdinalIgnoreCase.Compare(left, right);
            }

            if (result == 0)
                return _positions[x].CompareTo(_positions[y]);
            return Direction == ListSortDirection.Descending ? -result : result;
        }
    }
}
