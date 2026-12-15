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

        // In both grids a change of disc identity can change the pinned row.
        public IEnumerable<string> LiveProperties
        {
            get
            {
                yield return Member;
                if (Member != nameof(GdItem.SdNumber))
                    yield return nameof(GdItem.SdNumber);
                yield return nameof(GdItem.Ip);
                if (Member == nameof(GdItem.HasArtwork))
                    yield return nameof(GdItem.IsArchiveMetadataPending);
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

            int result = Member switch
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
            return result != 0 ? result : _positions[x].CompareTo(_positions[y]);
        }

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
