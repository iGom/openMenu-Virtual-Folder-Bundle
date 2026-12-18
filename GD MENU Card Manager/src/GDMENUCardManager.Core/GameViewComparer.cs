using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;

namespace GDMENUCardManager.Core
{
    // Pin menu entries once and break ties by card position only after the last key.
    public sealed class GameViewComparer : Comparer<GdItem>
    {
        private readonly GameSortKey[] _keys;
        public IReadOnlyList<GameSortKey> Keys { get; }
        public string Member => _keys[0].Member;
        public ListSortDirection Direction => _keys[0].Direction;
        private readonly Dictionary<GdItem, int> _positions = new();

        public GameViewComparer(IList<GdItem> source, string member, ListSortDirection direction)
            : this(source, new[] { new GameSortKey(member, direction) }) { }

        public GameViewComparer(IList<GdItem> source, IEnumerable<GameSortKey> keys)
        {
            _keys = keys.ToArray();
            if (_keys.Length == 0)
                throw new ArgumentException("At least one view sort key is required.", nameof(keys));
            Keys = Array.AsReadOnly(_keys);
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

        // In both grids a change of disc identity can change the pinned row.
        public IEnumerable<string> LiveProperties
        {
            get
            {
                var properties = new HashSet<string> { nameof(GdItem.SdNumber), nameof(GdItem.Ip) };
                foreach (var key in _keys)
                {
                    properties.Add(key.Member);
                    if (key.Member == nameof(GdItem.HasArtwork))
                        properties.Add(nameof(GdItem.IsArchiveMetadataPending));
                }
                return properties;
            }
        }

        public override int Compare(GdItem x, GdItem y)
        {
            if (ReferenceEquals(x, y))
                return 0;
            // Avalonia may probe past the end of a filtered view during insertion.
            if (x == null || y == null)
                return x == null ? 1 : -1;

            bool xMenu = x.SdNumber == 1 || x.IsMenuItem;
            bool yMenu = y.SdNumber == 1 || y.IsMenuItem;
            if (xMenu != yMenu)
                return xMenu ? -1 : 1;

            foreach (var key in _keys)
            {
                int result = key.Compare(x, y);
                if (result != 0)
                    return result;
            }
            return _positions[x].CompareTo(_positions[y]);
        }
    }

    public sealed record GameSortKey(string Member, ListSortDirection Direction)
    {
        internal int Compare(GdItem x, GdItem y) =>
            Member switch
            {
                nameof(GdItem.Location) => Text(x.Location, y.Location),
                nameof(GdItem.SdNumber) => Value(x.SdNumber, y.SdNumber, x.IsNotOnSdCard, y.IsNotOnSdCard),
                nameof(GdItem.Length) => Value(x.Length.Bytes, y.Length.Bytes, x.Length.Bytes == 0, y.Length.Bytes == 0),
                nameof(GdItem.Name) => Text(x.Name, y.Name),
                nameof(GdItem.Folder) => Text(x.Folder, y.Folder),
                nameof(GdItem.ArchiveSerialDisplay) => Text(x.ArchiveSerialDisplay, y.ArchiveSerialDisplay),
                nameof(GdItem.HasArtwork) => Value(x.HasArtwork, y.HasArtwork,
                    x.IsArchiveMetadataPending || !x.CanManageArtwork,
                    y.IsArchiveMetadataPending || !y.CanManageArtwork),
                nameof(GdItem.ArchiveDiscDisplay) => Disc(x.ArchiveDiscDisplay, y.ArchiveDiscDisplay),
                nameof(GdItem.ArchiveRegionDisplay) => Text(
                    GdItem.NormalizeRegion(x.ArchiveRegionDisplay), GdItem.NormalizeRegion(y.ArchiveRegionDisplay)),
                nameof(GdItem.ArchiveTypeDisplay) => Text(x.ArchiveTypeDisplay, y.ArchiveTypeDisplay),
                _ => throw new ArgumentException("Unknown view sort member", nameof(Member))
            };

        private int Text(string x, string y) =>
            Value(x, y, string.IsNullOrWhiteSpace(x), string.IsNullOrWhiteSpace(y), StringComparer.OrdinalIgnoreCase);

        private int Disc(string x, string y)
        {
            var left = ParseDisc(x);
            var right = ParseDisc(y);
            return Value(left, right, left == default, right == default);
        }

        // IpBin stores N/M. Avoid allocating a split array on every comparison.
        private static (int Number, int Count) ParseDisc(string disc)
        {
            int slash = disc?.IndexOf('/') ?? -1;
            return slash > 0 && int.TryParse(disc.AsSpan(0, slash), out int number)
                && int.TryParse(disc.AsSpan(slash + 1), out int count)
                ? (number, count) : default;
        }

        private int Value<T>(T x, T y, bool xEmpty, bool yEmpty, IComparer<T> comparer = null)
        {
            if (xEmpty || yEmpty)
                return xEmpty.CompareTo(yEmpty);

            comparer ??= Comparer<T>.Default;
            return Direction == ListSortDirection.Descending ? comparer.Compare(y, x) : comparer.Compare(x, y);
        }
    }
}
