#if WINDOWS
using System;
using System.IO;
using System.Linq;
using System.Windows.Controls;
using System.Windows.Documents;
using GDMENUCardManager;
using GDMENUCardManager.Core;

internal static partial class ViewSortChecks
{
    private static void CheckDatabaseRetry()
    {
        var root = Path.Combine(Path.GetTempPath(), "view-retry-" + Guid.NewGuid().ToString("N"));
        var previous = Manager.sdPath;
        try
        {
            Manager.sdPath = Path.Combine(root, "card");
            foreach (string number in new[] { "01", "02", "03" })
            {
                string folder = Directory.CreateDirectory(Path.Combine(Manager.sdPath, number)).FullName;
                File.WriteAllText(Path.Combine(folder, "disc.cdi"), "image " + number);
            }
            var db = DiscDatabase.GetPath(Manager.sdPath);
            const string json = @"{""version"":1,""items"":{
                ""01"":{""name"":""openMenu"",""serial"":""MENU""},
                ""02"":{""name"":""Zulu"",""serial"":""Z2"",""folder"":""Arcade""},
                ""03"":{""name"":""Alpha"",""serial"":""A3"",""folder"":""RPG"",""altFolders"":[""Arcade""]}}}";
            File.WriteAllText(db, json);
            Command("LoadViewPreferences", Path.Combine(root, "view.json"));
            AwaitCommand("LoadCardWithRetryAsync", new Func<DiscDatabaseInUseException, bool>(error => throw error));
            Expect(1, 2, 3);
            var old = Card.ItemList[2];
            AwaitCommand("SetItemColors", new[] { old }, 0x123456);
            Sort(nameof(GdItem.Name));
            window.GroupByFolder = true;
            Command("SetFolderFilter", new[] { "Arcade" }, false);
            Expect(2);

            int attempts = 0;
            using (var locked = File.Open(db, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                AwaitCommand("LoadCardWithRetryAsync", new Func<DiscDatabaseInUseException, bool>(error =>
                {
                    Check(++attempts == 1 && error.DatabasePath == db, "Wrong locked database or repeated retry");
                    var dialog = new LockedFilesDialog(error.DatabasePath, error.Message);
                    Check(((Run)dialog.FindName("HeaderRun")).Text.Contains("DISCDB.JSON") &&
                        (string)((Button)dialog.FindName("RetryButton")).Content == "Retry" &&
                        (string)((Button)dialog.FindName("CancelButton")).Content == "Quit", "Database dialog actions");
                    locked.Dispose();
                    return true;
                }));
            }
            Expect(1, 3, 2);
            var game = Card.ItemList[2];
            var color = typeof(MainWindow).GetMethod("ManualColor", Private);
            Check(attempts == 1 && Card.IsDiscDbMode && File.ReadAllText(db) == json &&
                !window.IsFilterActive && !window.GroupByFolder && window.HasViewSort &&
                old != game && game.AlternativeFolders.SequenceEqual(new[] { "Arcade" }) &&
                (int)color.Invoke(window, new object[] { game }) == 0x123456,
                "Database retry lost view state, extra folders or the reloaded game's color");
            Console.WriteLine("PASS S09-06 DISCDB.JSON sharing violation, WPF retry, metadata and restored colors");
        }
        finally
        {
            Manager.sdPath = previous;
            Command("LoadViewPreferences", (object)null);
            if (Directory.Exists(root))
                Directory.Delete(root, true);
        }
    }
}
#endif
