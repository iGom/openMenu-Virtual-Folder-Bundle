using System;
using System.IO;
using System.Linq;
using System.ComponentModel;
using System.Reflection;
using System.Threading;
using ByteSizeLib;
using GDMENUCardManager;
using GDMENUCardManager.Core;
#if WINDOWS
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
#else
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
#endif

// Use both real MainWindow grids without opening the drive picker or update checker.
internal static partial class ViewSortChecks
{
    private static MainWindow window;
    private static DataGrid grid;
    private static Manager Card => window.Manager;
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

    private static void Check(bool ok, string message)
    {
        if (!ok)
            throw new InvalidOperationException(message);
    }

    private static void Pump()
    {
#if WINDOWS
        Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
#else
        Dispatcher.UIThread.RunJobs();
#endif
    }

    private static GdItem[] Rows()
    {
        Pump();
#if WINDOWS
        return grid.Items.Cast<GdItem>().ToArray();
#else
        return grid.CollectionView.Cast<GdItem>().ToArray();
#endif
    }

    private static void Expect(params int[] numbers)
    {
        int[] actual = Rows().Select(row => row.SdNumber).ToArray();
        Check(actual.SequenceEqual(numbers),
            $"Expected [{string.Join(", ", numbers)}], got [{string.Join(", ", actual)}]");
    }

    private static void Sort(string member, ListSortDirection? expected = ListSortDirection.Ascending)
    {
        var column = grid.Columns.Single(c => c.SortMemberPath == member);
        Check(grid.CanUserSortColumns && column.CanUserSort, $"Disabled column {member}");
#if WINDOWS
        var args = new DataGridSortingEventArgs(column);
        typeof(DataGrid).GetMethod("OnSorting", Private).Invoke(grid, new object[] { args });
        Check(column.SortDirection == expected &&
            grid.Columns.Count(c => c.SortDirection.HasValue) == (expected.HasValue ? 1 : 0), "WPF indicator");
#else
        var args = new DataGridColumnEventArgs(column);
        typeof(DataGrid).GetMethod("OnColumnSorting", Private).Invoke(grid, new object[] { args });
        var sort = grid.CollectionView.SortDescriptions.SingleOrDefault();
        Check(sort?.Direction == expected && (sort == null || sort.PropertyPath == member), "Avalonia indicator");
#endif
        Check(args.Handled, "The grid would also apply its default sort");
        Check(window.CanReorder == (!expected.HasValue && !window.IsFilterActive), "Reorder guard");
        Pump();
    }

    private static void Command(string method, params object[] values)
    {
        typeof(MainWindow).GetMethod(method, Private).Invoke(window, values);
        Pump();
    }

    private static GdItem Game(int sd, string name, string folder, string serial,
        string disc, int bytes, string region, string type = "Game") => new GdItem
    {
        SdNumber = sd, Name = name, Folder = folder, Length = ByteSize.FromBytes(bytes),
        Ip = new IpBin { Name = name, Disc = disc, Region = region },
        ProductNumber = serial, DiscType = type
    };

    [STAThread]
    public static void Main()
    {
#if WINDOWS
        Check(Environment.Version.Major == 10 && Environment.Is64BitProcess, "Expected the x64 .NET 10 runtime");
        foreach (var type in new[] { typeof(ViewSortChecks), typeof(MainWindow), typeof(Manager) })
        {
            var target = type.Assembly.GetCustomAttribute<System.Runtime.Versioning.TargetFrameworkAttribute>();
            Check(target?.FrameworkName == ".NETCoreApp,Version=v10.0", "Unexpected target for " + type.FullName);
        }
        Console.WriteLine($"PASS NET10-02 WPF, Core and test assemblies on x64 .NET {Environment.Version}");

        // Supply the one application icon without launching App.StartupUri.
        var application = new Application();
        application.Resources["dreamcastLogoDrawingImage"] = new System.Windows.Media.DrawingImage();
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
        window = new MainWindow();
        grid = (DataGrid)window.FindName("dg1");
#else
        AppBuilder.Configure<App>().UsePlatformDetect().SetupWithoutStarting();
        window = new MainWindow();
        grid = window.FindControl<DataGrid>("dg1");
#endif
        Console.WriteLine($"Testing {typeof(DataGrid).Assembly.GetName().Name} on {Environment.Version}");
        window.MenuKindSelected = MenuKind.openMenu;
        Pump();
        Check(grid.Columns.Count == 11 && !grid.Columns[0].CanUserSort, "Info action must not sort");
        var items = Card.ItemList;
        items.Add(new GdItem { SdNumber = 1, Name = "menu" });
        items.Add(Game(2, "Zulu", @"Arcade\Z", "Z20", "10/12", 100, "UE", "PSX"));
        items.Add(Game(10, "alpha", @"RPG\A", "A10", "2/12", 2, "j"));
        items.Add(Game(20, "echo", null, "E30", "2/3", 10, "EJ", "Other"));
        items.Add(Game(100, "Bravo", @"Arcade\Z", "B40", "1/1", 10, "JU"));
        var pending = Game(0, "ALPHA", "", "AA0", "1/1", 0, "J");
        pending.FileFormat = FileFormat.SevenZip;
        typeof(GdItem).GetProperty(nameof(GdItem.IsArchiveMetadataPending)).SetValue(pending, true);
        items.Add(pending);

        // Exercise the actual artwork lookup with an isolated, in-memory assignment.
        var path = Path.GetTempFileName();
        var art = new BoxDatManager();
        try
        {
            BoxDatManager.CreateEmptyFile(path);
            art.Load(path);
        }
        finally { File.Delete(path); }
        art.SetArtworkForSerial("B40", new byte[BoxDatManager.EntrySize]);
        var box = typeof(GdItem).GetProperty("BoxDatManagerInstance", BindingFlags.Static | BindingFlags.NonPublic);
        box.SetValue(null, art);
        Check(items[4].HasArtwork, "Missing synthetic artwork");

        var original = items.ToArray();
        var numbers = original.Select(x => x.SdNumber).ToArray();
        var history = Card.UndoManager;
        int changes = 0;
        items.CollectionChanged += (_, _) => changes++;
        void Unchanged()
        {
            Check(changes == 0 && original.SequenceEqual(items) && numbers.SequenceEqual(items.Select(x => x.SdNumber)),
                "Grid operation modified source references or SD numbers");
            Check(history.UndoCount == 0 && history.RedoCount == 0, "Grid operation modified history");
        }

        void Cycle(string key, int[] up, int[] down)
        {
            Console.WriteLine($"S01-01..07 {key}");
            Sort(key);
            Expect(up.Prepend(1).ToArray());
            Unchanged();
            Sort(key, ListSortDirection.Descending);
            Expect(down.Prepend(1).ToArray());
            Unchanged();
            Sort(key, null);
            Expect(numbers);
            Unchanged();
        }

        Cycle(nameof(GdItem.Folder), new[] { 2, 100, 10, 20, 0 }, new[] { 10, 2, 100, 20, 0 });
        Cycle(nameof(GdItem.Name), new[] { 10, 0, 100, 20, 2 }, new[] { 2, 20, 100, 10, 0 });
        Cycle(nameof(GdItem.SdNumber), new[] { 2, 10, 20, 100, 0 }, new[] { 100, 20, 10, 2, 0 });
        Cycle(nameof(GdItem.Location), new[] { 0, 2, 10, 20, 100 }, new[] { 2, 10, 20, 100, 0 });
        Cycle(nameof(GdItem.Length), new[] { 10, 20, 100, 2, 0 }, new[] { 2, 20, 100, 10, 0 });
        Cycle(nameof(GdItem.ArchiveSerialDisplay), new[] { 10, 100, 20, 2, 0 }, new[] { 2, 20, 100, 10, 0 });
        Cycle(nameof(GdItem.HasArtwork), new[] { 2, 10, 20, 100, 0 }, new[] { 100, 2, 10, 20, 0 });
        Cycle(nameof(GdItem.ArchiveDiscDisplay), new[] { 100, 20, 10, 2, 0 }, new[] { 2, 10, 20, 100, 0 });
        Cycle(nameof(GdItem.ArchiveRegionDisplay), new[] { 10, 20, 100, 2, 0 }, new[] { 2, 100, 20, 10, 0 });
        Cycle(nameof(GdItem.ArchiveTypeDisplay), new[] { 10, 100, 20, 2, 0 }, new[] { 2, 20, 10, 100, 0 });
        box.SetValue(null, null);
        Console.WriteLine("PASS S01-01..07 all 10 headers, both directions and reset");

        void CheckSelection(string step)
        {
            var selected = grid.SelectedItems.Cast<GdItem>().ToArray();
            var ids = string.Join(", ", selected.Select(item => item.SdNumber));
            Check(selected.Length == 2 && selected.Contains(original[1]) && selected.Contains(original[2]),
                $"Selection {step}: expected SD 2 and 10, got [{ids}]");
        }

        grid.SelectedItems.Clear();
        grid.SelectedItems.Add(original[1]);
        grid.SelectedItems.Add(original[2]);
        CheckSelection("before sorting");
        Sort(nameof(GdItem.Name));
        CheckSelection("after ascending Title");
#if !WINDOWS
        // Cover both a pending first layout and a grid with a current cell.
        grid.Measure(new Size(1000, 480));
        grid.Arrange(new Rect(0, 0, 1000, 480));
        Pump();
#endif
        Sort(nameof(GdItem.Name), ListSortDirection.Descending);
        CheckSelection("after descending Title");
        Sort(nameof(GdItem.Name), null);
        CheckSelection("after reset");
        Sort(nameof(GdItem.Name));
        CheckSelection("after reapplying Title");
        Command("ButtonMoveDown_Click", null, null);
        Command("ButtonMoveUp_Click", null, null);
        Sort(nameof(GdItem.Folder));
        Command("ApplyFilterToGrid", "a");
        Expect(100, 10, 0);
        Sort(nameof(GdItem.Folder), ListSortDirection.Descending);
        Expect(10, 100, 0);
        Sort(nameof(GdItem.Folder), null);
        Expect(10, 100, 0);
        Sort(nameof(GdItem.Name));
        Expect(10, 0, 100);
        Command("ClearFilterFromGrid");
        Expect(1, 10, 0, 100, 20, 2);
        Unchanged();
        Console.WriteLine("PASS S01-08..10, 12 selection, move guards, filters, key replacement and history");

        original[1].Name = "Aardvark";
        Expect(1, 2, 10, 0, 100, 20);
        original[1].Name = "Zulu";
        Expect(1, 10, 0, 100, 20, 2);
        foreach (string key in new[] { nameof(GdItem.Folder), nameof(GdItem.HasArtwork), nameof(GdItem.ArchiveTypeDisplay) })
        {
            Sort(key);
            window.MenuKindSelected = MenuKind.gdMenu;
            Expect(numbers);
            Check(window.CanReorder, $"Hidden {key} still active");
            window.MenuKindSelected = MenuKind.openMenu;
            Pump();
        }
        Unchanged();
        original[0].Ip = new IpBin { Name = "openMenu", Disc = "1/1" };
        Sort(nameof(GdItem.Name));
        Card.SortList().AsTask().GetAwaiter().GetResult();
        Check(!original.SequenceEqual(items) && history.CanUndo, "Sort List must still change card order");
        Expect(1, 10, 0, 100, 20, 2);
        history.Undo();
        Expect(1, 10, 0, 100, 20, 2);
        Check(history.CanRedo && original.SequenceEqual(items), "Undo must restore card order");
        Sort(nameof(GdItem.Name), ListSortDirection.Descending);
        Sort(nameof(GdItem.Name), null);
        Expect(numbers);
        Check(history.CanRedo, "Sorting cleared Redo");
        Console.WriteLine("PASS S01-11 live edits, hidden keys, Sort List, Undo and Redo retention");
#if WINDOWS
        CheckInteraction();
        CheckMultiSort();
        CheckPalette();
#endif
        CheckSave();
#if WINDOWS
        CheckRowColors();
        CheckManualColors();
        CheckFolderFilter();
        CheckGrouping();
        CheckApplyOrder();
        CheckAppearance();
        CheckDatabaseRetry();
        CheckDescriptorReads();
        CheckBlockReads();
        CheckTextureReads();
        CheckArchiveReads();
#endif
    }
}
