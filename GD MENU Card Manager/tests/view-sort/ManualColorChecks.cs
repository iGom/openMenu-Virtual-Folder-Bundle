#if WINDOWS
using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using GDMENUCardManager;
using GDMENUCardManager.Core;

internal static partial class ViewSortChecks
{
    private static void AwaitCommand(string name, params object[] args)
    {
        var task = (Task)typeof(MainWindow).GetMethod(name, Private).Invoke(window, args);
        while (!task.IsCompleted)
        {
            Pump();
            Thread.Sleep(5);
        }
        task.GetAwaiter().GetResult();
        Pump();
    }

    private static void CheckManualColors()
    {
        var root = Path.Combine(Path.GetTempPath(), "colors-" + Guid.NewGuid().ToString("N"));
        var local = Path.Combine(root, "prefs", "view.json");
        var items = Card.ItemList;
        items.Clear();
        Card.UndoManager.Clear();

        GdItem Add(int number, byte track)
        {
            var item = Game(number, "Duplicate", "Arcade", "SAME", "1/1", 5, "J");
            item.FullFolderPath = Path.Combine(root, number.ToString("00"));
            Directory.CreateDirectory(item.FullFolderPath);
            item.ImageFiles.Add("disc.gdi");
            File.WriteAllText(Path.Combine(item.FullFolderPath, "disc.gdi"), "identical");
            File.WriteAllBytes(Path.Combine(item.FullFolderPath, "track03.bin"), new[] { track });
            items.Add(item);
            return item;
        }

        try
        {
            Command("LoadViewPreferences", local);
            var a = Add(2, 1);
            var b = Add(3, 2);
            Select();
            var automatic = RowBackground(a);
            Command("SetFolderColor", "Arcade", 0xaabbcc);
            var folder = Color.FromRgb(170, 187, 204);
            Check(RowBackground(b) == folder, "Folder override");
            AwaitCommand("SetItemColors", new[] { a, b }, 0x101820);
            var manual = Color.FromRgb(16, 24, 32);
            Check(RowBackground(a) == manual && RowBackground(b) == manual, "Multiple games");
            var row = (DataGridRow)grid.ItemContainerGenerator.ContainerFromItem(a);
            Check(((SolidColorBrush)row.Foreground).Color == Colors.White, "Dark row text");
            AwaitCommand("SetItemColors", new[] { b }, null);
            Check(RowBackground(b) == folder, "Reset one game");
            Command("RegeneratePalette");
            window.ColorMode = 2;
            Check(RowBackground(a) == SystemColors.WindowColor, "Disabled overrides");
            window.ColorMode = 1;
            b.Folder = "Other";
            Check(RowBackground(a) == manual && RowBackground(b) == SystemColors.WindowColor, "Manual only");
            b.Folder = a.Folder;
            window.Filter = "Duplicate";
            Check(RowBackground(a) == Color.FromRgb(251, 240, 196), "Search over manual");
            Select(a);
            Check(RowBackground(a) == SystemColors.HighlightColor, "Selection over manual");
            Select();
            window.Filter = null;
            Console.WriteLine("PASS S05-02 manual assignment, fallback, contrast, search, selection and all modes");

            Directory.Move(a.FullFolderPath, Path.Combine(root, "09"));
            a.FullFolderPath = Path.Combine(root, "09");
            a.SdNumber = 9;
            AwaitCommand("RefreshSavedColors");
            items.Clear();
            a = Add(9, 1);
            b = Add(3, 2);
            Command("LoadViewPreferences", local);
            AwaitCommand("RestoreItemColors");
            Check(window.ColorMode == 1 && RowBackground(a) == manual && RowBackground(b) == folder,
                "Reload with identical serial, title, disc and descriptor");
            File.WriteAllBytes(Path.Combine(a.FullFolderPath, "track03.bin"), new byte[] { 2 });
            Command("LoadViewPreferences", local);
            AwaitCommand("RestoreItemColors");
            Check(RowBackground(a) == folder, "Replacement image inherited another pressing's color");
            Check(!File.ReadAllText(local).Contains(root, StringComparison.OrdinalIgnoreCase), "Physical path stored");
            Console.WriteLine("PASS S05-01 refreshed identity after renumber, reload and same-slot image replacement");

            var picker = new RowColorPicker("Test", 0xabcdef);
            var hex = (TextBox)picker.FindName("Hex");
            var apply = (Button)picker.FindName("Apply");
            hex.Text = "#0123ef";
            Check(picker.Rgb == 0x0123ef && apply.IsEnabled, "HEX input");
            hex.Text = "#GGGGGG";
            Check(!apply.IsEnabled, "Invalid HEX accepted");
            var red = (TextBox)picker.FindName("Red");
            red.Text = "256";
            Check(!apply.IsEnabled, "Invalid channel accepted");
            red.Text = "255";
            Check(picker.Rgb == 0xff23ef && apply.IsEnabled, "RGB input");
            var manager = new ColorManagerWindow(window);
            Check(((ListBox)manager.FindName("Entries")).Items.Count == 2, "Saved assignment list");
            var menu = (ContextMenu)grid.FindResource("rowmenu");
            Select(a, b);
            Command("ContextMenu_Opened", menu, null);
            Select();
            Command("ResetManualColors");
            window.ColorMode = 0;
            var regenerated = RowBackground(a);
            Check(regenerated != automatic, "Palette seed ignored");
            Command("LoadViewPreferences", local);
            Check(RowBackground(a) == regenerated && RowBackground(b) == regenerated, "Saved palette or reset");
            Check(items.SequenceEqual(new[] { a, b }) && !Card.UndoManager.CanUndo && !Card.UndoManager.CanRedo,
                "Colors affected card state");
            Console.WriteLine("PASS S05-03..04 picker validation, row menu, color manager, reset and palette persistence");
        }
        finally
        {
            Command("LoadViewPreferences", (object)null);
            if (Directory.Exists(root))
                Directory.Delete(root, true);
        }
    }
}
#endif
