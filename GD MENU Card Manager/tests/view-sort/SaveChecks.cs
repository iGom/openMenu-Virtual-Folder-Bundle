using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using GDMENUCardManager;
using GDMENUCardManager.Core;
using GDMENUCardManager.Core.Interface;

// Only approve the normal save prompt for the generated test directory.
// Any unexpected request (including a delete confirmation) fails the check.
public class SavePrompts : DispatchProxy
{
    public string Root { get; set; }
    public bool Approve { get; set; } = true;
    public List<SaveProgress> Windows { get; } = new();

    protected override object Invoke(MethodInfo method, object[] args)
    {
        if (method.Name == nameof(IDependencyManager.CreateAndShowProgressWindow) && Root == Manager.sdPath)
        {
            var progress = new SaveProgress();
            Windows.Add(progress);
            return progress;
        }
        if (method.Name == nameof(IDependencyManager.ShowYesNoDialog) && Root == Manager.sdPath &&
            (string)args[1] == $"Save changes to \"{Root}\" drive?")
            return new ValueTask<bool>(Approve);
        throw new InvalidOperationException($"Unexpected save prompt: {method.Name} {string.Join(" ", args)}");
    }
}

// The 1.7.3 save path waits for a progress window even when there are no imports.
public sealed class SaveProgress : IProgressWindow
{
    private bool _canClose;
    private int _processed;

    public bool IsInitialized => true;
    public bool IsVisible { get; private set; } = true;
    public int TotalItems { get; set; }
    public string TextContent { get; set; }
    public bool IsIndeterminate { get; set; }
    public int CompletedItems { get; private set; }
    public int ProcessedItems
    {
        get => _processed;
        set
        {
            _processed = value;
            if (!IsIndeterminate && value == TotalItems && value > 0)
                CompletedItems = value;
        }
    }

    public void AllowClose() => _canClose = true;
    public void Close()
    {
        if (!_canClose || !IsVisible)
            throw new InvalidOperationException("Unexpected progress window close");
        IsVisible = false;
    }
}

internal static partial class ViewSortChecks
{
    private static void CheckSave()
    {
        var root = Path.Combine(Path.GetTempPath(), "view-sort-" + Guid.NewGuid().ToString("N"));
        var dependencies = Helper.DependencyManager;
        var prompts = DispatchProxy.Create<IDependencyManager, SavePrompts>();
        try
        {
            Directory.CreateDirectory(root);
            Helper.DependencyManager = prompts;
            Manager.debugEnabled = true;
            Card.EnableLockCheck = false;
            Card.EnableFatSort = false;
            var control = SaveCopy(Path.Combine(root, "control"), false);
            var sorted = SaveCopy(Path.Combine(root, "sorted"), true);
            Check(control.SequenceEqual(sorted), "The visible sort changed the saved files");
            Console.WriteLine("PASS S01-13 two Manager.Save calls, menu text, disc list, numbered folders and sidecars");
#if WINDOWS
            Command("ResetView_Click", null, null);
            var grouped = SaveCopy(Path.Combine(root, "grouped"), true, true);
            Check(control.SequenceEqual(grouped), "Grouping or colors changed the saved files");
            Command("ResetView_Click", null, null);
            Command("LoadViewPreferences", (object)null);
            Console.WriteLine("PASS S07-04 third Manager.Save with groups, directions and manual colors, renumber and restore");
            var applied = SaveCopy(Path.Combine(root, "applied"), true, true, true);
            Check(applied[0] != control[0] && applied[1] != control[1], "Apply missing from menu or disc list");
            Command("LoadViewPreferences", (object)null);
            Console.WriteLine("PASS S09-01 save progress, first menu item count and renumbered alternate folders");
            Console.WriteLine("PASS S09-02 cancelled save keeps Undo, first menu invalidates pre-menu snapshots");
            Console.WriteLine("PASS S08-02 explicit order reaches Manager.Save, image markers, menu, list and saved colors");
#endif
        }
        finally
        {
            Manager.sdPath = null;
            Manager.debugEnabled = false;
            Helper.DependencyManager = dependencies;
            if (Directory.Exists(root))
                Directory.Delete(root, true);
        }
    }

    private static List<string> SaveCopy(string path, bool sorted, bool grouped = false, bool apply = false)
    {
        Directory.CreateDirectory(path);
        Manager.sdPath = path;
        var prompts = (SavePrompts)Helper.DependencyManager;
        prompts.Root = path;
        prompts.Windows.Clear();
        File.WriteAllText(Path.Combine(path, "GDEMU.INI"), "image_tests = 0");
        Card.ItemList.Clear();
        Card.UndoManager.Clear();
        // Simulate a card before its first menu is generated. The game files
        // are identity markers. All disc metadata is already loaded.
        var games = new[]
        {
            Game(2, "Zulu", "Arcade", "ZZ20", "2/2", 4, "J"),
            Game(10, "Alpha", "RPG", "AA10", "1/1", 4, "U"),
            Game(100, "Bravo", "Arcade", "BB40", "1/2", 4, "E")
        };
        games[2].AlternativeFolders = new() { "Favorites", @"Action\Arcade" };
        foreach (var game in games)
        {
            game.FullFolderPath = Path.Combine(path, game.SdNumber.ToString("00"));
            Directory.CreateDirectory(game.FullFolderPath);
            game.ImageFiles.Add("disc.cdi");
            File.WriteAllText(Path.Combine(game.FullFolderPath, game.ImageFile), game.ProductNumber);
            Card.ItemList.Add(game);
        }

#if WINDOWS
        string settings = Path.Combine(Path.GetDirectoryName(path), apply ? "applied.json" : "local.json");
        if (grouped)
        {
            Command("LoadViewPreferences", settings);
            Command("SetFolderColor", "Arcade", 0xaabbcc);
            AwaitCommand("SetItemColors", new[] { games[2] }, 0x334455);
        }
#endif
        Expect(2, 10, 100);
        if (sorted)
        {
#if WINDOWS
            // RPG first, then the two Arcade games in title order.
            Sort(nameof(GdItem.Folder));
            Sort(nameof(GdItem.Folder), ListSortDirection.Descending);
            Extend(nameof(GdItem.Name));
            if (grouped)
            {
                window.GroupByFolder = true;
                Command("CollapseFolders_Click", null, null);
            }
#else
            Sort(nameof(GdItem.Name));
#endif
            Expect(10, 100, 2);
        }

        var expected = games;
#if WINDOWS
        if (apply)
        {
            expected = new[] { games[1], games[2], games[0] };
            Command("ApplyViewOrder", new Func<bool>(() => true));
            Check(Card.ItemList.SequenceEqual(expected) && !window.HasViewSort && !window.GroupByFolder &&
                games.Select(g => g.SdNumber).SequenceEqual(new[] { 2, 10, 100 }) &&
                !File.Exists(Path.Combine(path, "DISCLIST.TXT")), "Apply before Save");
            foreach (var game in games)
                Check(File.ReadAllText(Path.Combine(path, game.SdNumber.ToString("00"), "disc.cdi")) ==
                    game.ProductNumber, "Apply renumbered or moved an image early");
        }
#endif
        bool SaveOnce()
        {
            string temp = Path.GetDirectoryName(path);
            Task<bool> saving;
#if WINDOWS
            if (apply)
                saving = (Task<bool>)typeof(MainWindow).GetMethod("SaveCardAsync", Private)
                    .Invoke(window, new object[] { temp });
            else
#endif
                saving = Card.Save(temp);
            while (!saving.IsCompleted)
            {
                Pump();
                Thread.Sleep(5);
            }
            Pump();
            return saving.GetAwaiter().GetResult();
        }

        if (apply)
        {
            prompts.Approve = false;
            Check(!SaveOnce() && Card.UndoManager.CanUndo && Card.ItemList.SequenceEqual(expected) &&
                !Directory.Exists(Path.Combine(path, "01")) && !File.Exists(Path.Combine(path, "DISCLIST.TXT")),
                "Declining Save changed the card or dropped Apply history");
            prompts.Approve = true;
        }
        Check(SaveOnce(), "Save was cancelled");
        if (apply)
            Check(!Card.UndoManager.CanUndo && !Card.UndoManager.CanRedo, "Stale history could remove SD 01");
        Check(prompts.Windows.Any(w => w.CompletedItems == games.Length) &&
            prompts.Windows.All(w => !w.IsVisible), "Incomplete save progress or leaked window");
        Check(Card.ItemList[0].IsMenuItem && Card.ItemList.Skip(1).SequenceEqual(expected), "Saved source order");
        Check(Card.ItemList.Select(x => x.SdNumber).SequenceEqual(new[] { 1, 2, 3, 4 }), "Saved SD numbers");
        if (sorted && !apply)
            Expect(1, 3, 4, 2);
        else
            Expect(1, 2, 3, 4);

#if WINDOWS
        if (grouped)
        {
            if (!apply)
                AwaitCommand("RefreshSavedColors");
            Command("LoadViewPreferences", settings);
            AwaitCommand("RestoreItemColors");
            var color = typeof(MainWindow).GetMethod("ManualColor", Private);
            Check((int)color.Invoke(window, new object[] { games[2] }) == 0x334455 &&
                (int)color.Invoke(window, new object[] { games[0] }) == 0xaabbcc, "Lost color after actual Save");
        }
#endif
        var menu = File.ReadAllText(Path.Combine(path, "MENU_DEBUG.TXT"));
        Check(File.ReadLines(Path.Combine(path, "MENU_DEBUG.TXT")).Contains("num_items=4"),
            "First menu count should include SD 01");
        var result = new List<string> { menu, File.ReadAllText(Path.Combine(path, "DISCLIST.TXT")) };
        if (apply)
        {
            Check(Directory.GetFiles(path, "disc.cdi", SearchOption.AllDirectories).Length == expected.Length,
                "Extra or missing CD images after Apply and Save");
            int last = -1;
            foreach (var item in expected)
            {
                int index = result[1].IndexOf(item.ProductNumber, StringComparison.Ordinal);
                Check(index > last, "Wrong disc list order for " + item.ProductNumber);
                last = index;
            }
        }
        for (int i = 0; i < games.Length; i++)
        {
            var number = (i + 2).ToString("00");
            var game = expected[i];
            Check(menu.Contains($"{number}.name={game.Name}") &&
                menu.Contains($"{number}.disc={game.Disc}") &&
                menu.Contains($"{number}.product={game.ProductNumber}"), $"Wrong menu entry {number}");
            foreach (string file in new[] { "disc.cdi", "name.txt", "serial.txt", "disc.txt", "folder.txt" })
                result.Add(File.ReadAllText(Path.Combine(path, number, file)));
            Check(result[^5] == game.ProductNumber, $"Wrong image marker in {number}");
            if (game == games[2])
            {
                Check(game.AlternativeFolders.SequenceEqual(new[] { "Favorites", @"Action\Arcade" }),
                    "Reordering changed alternate folders");
                for (int alt = 0; alt < game.AlternativeFolders.Count; alt++)
                {
                    string value = File.ReadAllText(Path.Combine(path, number, Constants.FolderAltTextFiles[alt])).Trim();
                    Check(value == game.AlternativeFolders[alt] && menu.Contains($"{number}.folder_alt{alt + 1}={value}"),
                        $"Wrong alternate folder for {number}");
                }
            }
        }
        return result;
    }
}
