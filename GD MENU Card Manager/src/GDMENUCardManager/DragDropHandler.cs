using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using GDMENUCardManager.Core;
using GongSolutions.Wpf.DragDrop;

namespace GDMENUCardManager
{
    internal class DropResult
    {
        public bool IsReorder { get; set; }
        public bool IsAdd { get; set; }
        public List<GdItem> OldOrder { get; set; }
        public List<GdItem> NewOrder { get; set; }
        public List<(GdItem Item, int Index)> AddedItems { get; set; } = new List<(GdItem, int)>();
        public List<string> UnsupportedRedumpGdi { get; } = new List<string>();
    }

    internal static class DragDropHandler
    {
        private static bool IsMenu(GdItem item) => item.SdNumber == 1 || item.IsMenuItem;

        private static bool CanInsert(ObservableCollection<GdItem> items, int index) =>
            index >= 0 && index <= items.Count && (index > 0 || items.Count == 0 || !IsMenu(items[0]));

        public static void DragOver(IDropInfo dropInfo, Manager manager)
        {
            dropInfo.Effects = DragDropEffects.None;
            if (!CanInsert(manager.ItemList, dropInfo.UnfilteredInsertIndex))
                return;

            if (dropInfo.DragInfo == null)
            {
                if (dropInfo.Data is DataObject data && data.ContainsFileDropList())
                    dropInfo.Effects = DragDropEffects.Copy;
            }
            else if (DefaultDropHandler.CanAcceptData(dropInfo))
            {
                var games = DefaultDropHandler.ExtractData(dropInfo.Data).OfType<GdItem>();
                if (!games.Any(IsMenu))
                    dropInfo.Effects = DragDropEffects.Move;
            }

            if (dropInfo.Effects != DragDropEffects.None)
                dropInfo.DropTargetAdorner = DropTargetAdorners.Insert;
        }

        internal static DropResult Reorder(ObservableCollection<GdItem> items, IEnumerable<GdItem> dragged, int index)
        {
            // Gong supplies the selection in click order, possibly from an earlier sorted view.
            var selection = dragged.ToHashSet();
            if (!CanInsert(items, index) || selection.Count == 0 || selection.Any(IsMenu))
                return null;
            var moved = items.Where(selection.Contains).ToList();
            if (moved.Count != selection.Count)
                return null;

            int target = index - items.Take(index).Count(selection.Contains);
            var order = items.Where(item => !selection.Contains(item)).ToList();
            order.InsertRange(target, moved);
            if (order.SequenceEqual(items))
                return null;

            var result = new DropResult { IsReorder = true, OldOrder = items.ToList(), NewOrder = order };
            foreach (var game in moved)
                items.Remove(game);
            foreach (var game in moved)
                items.Insert(target++, game);
            return result;
        }

        public static async Task<DropResult> Drop(IDropInfo dropInfo, Manager manager, Func<int, IProgress<string>> addProgressFactory = null)
        {
            var invalid = new List<string>();
            var result = new DropResult();

            var insertIndex = dropInfo.UnfilteredInsertIndex;
            if (!CanInsert(manager.ItemList, insertIndex))
                return null;

            if (dropInfo.DragInfo == null)
            {
                // External file drop, so adding new items.
                if (!(dropInfo.Data is DataObject data) || !data.ContainsFileDropList())
                    return null;

                result.IsAdd = true;

                var droppedFiles = data.GetFileDropList().Cast<string>().ToList();
                var companions = await ImageHelper.GetCompanionFilePathsAsync(droppedFiles);
                var addPaths = droppedFiles
                    .Where(path => !companions.Contains(path))
                    .ToArray();
                var added = await manager.AddGames(
                    addPaths,
                    insertIndex,
                    AddGamesUndoProfile.WpfExternalDrop,
                    addProgressFactory?.Invoke(addPaths.Length));
                result.AddedItems.AddRange(added.AddedItems);
                result.UnsupportedRedumpGdi.AddRange(added.UnsupportedRedumpGdi);
                invalid.AddRange(added.InvalidDetails.Select(failure =>
                    $"{failure.Path} - {failure.Message}"));
            }
            else
            {
                return Reorder(manager.ItemList,
                    DefaultDropHandler.ExtractData(dropInfo.Data).OfType<GdItem>(), insertIndex);
            }

            if (invalid.Any())
            {
                // The result gets discarded when this throws, so fold any rejected
                // redump GDIs into the same list instead of losing them
                foreach (var name in result.UnsupportedRedumpGdi)
                    invalid.Add($"{name} - {LegacyRedumpGdiDetector.ShortMessage}");

                throw new InvalidDropException(string.Join(Environment.NewLine + Environment.NewLine, invalid));
            }

            return result;
        }
    }

    internal class InvalidDropException : Exception
    {
        public InvalidDropException(string message) : base(message)
        {
        }
    }
}
