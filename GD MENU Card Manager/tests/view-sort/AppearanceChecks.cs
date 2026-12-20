#if WINDOWS
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;
using GDMENUCardManager;
using GDMENUCardManager.Core;

internal static partial class ViewSortChecks
{
    private static Color ColorOf(Brush brush) => ((SolidColorBrush)brush).Color;

    private static Color ThemeColor(string key) =>
        ColorOf((Brush)Application.Current.FindResource("Theme." + key));

    private static DataGridCell FolderCell(GdItem item)
    {
        RowBackground(item);
        var row = (DataGridRow)grid.ItemContainerGenerator.ContainerFromItem(item);
        return Visuals(row).OfType<DataGridCell>().Single(c => c.Column.SortMemberPath == nameof(GdItem.Folder));
    }

    private static void CheckAppearance()
    {
        var root = Path.Combine(Path.GetTempPath(), "appearance-" + Guid.NewGuid().ToString("N"));
        var settings = Path.Combine(root, "view.json");
        var about = new AboutWindow();
        Check(window.Title.Contains(about.CurrentVersion) && window.Title.Contains("View Sorting & Colors") &&
            about.MaxHeight <= SystemParameters.WorkArea.Height, "WPF build identity or About window height");
        Check(!new UpdateAvailableDialog("test", "test").UserWantsUpdate &&
            new ManualUpdateDialog("test", "test", ManualUpdateReason.UnsupportedPlatform).LatestTag == "test",
            "Update notices");
        Console.WriteLine("PASS S09-07 WPF build identification, About and both update dialogs");
        var rows = FolderSample();
        var game = rows[1];
        try
        {
            Command("LoadViewPreferences", settings);
            Check(window.Theme == "System" && window.ColorScope == "Whole row" &&
                window.ColorIntensity == 100 && window.ColorPalette == "Classic", "Appearance defaults");
            window.Theme = "Light";
            Check(RowBackground(game) == Color.FromRgb(219, 243, 252), "Light grid");
            var dialog = new AppearanceWindow(window);
            var picker = new RowColorPicker("Test", 0xfffbeb);
            var manager = new ColorManagerWindow(window);
            var filter = new FolderFilterWindow(rows.Skip(1), null, true);
            var theme = (ComboBox)dialog.FindName("ThemePicker");
            var scope = (ComboBox)dialog.FindName("ScopePicker");
            var slider = (Slider)dialog.FindName("Intensity");
            var palette = (ComboBox)dialog.FindName("PalettePicker");
            Pump();
            Check(theme.SelectedIndex == 1 && slider.Value == 100 && scope.SelectedIndex == 0, "Appearance bindings");
            theme.SelectedIndex = 2;
            Pump();
            var dark = ThemeColor("Field");
            Check(window.Theme == "Dark" && dark == Color.FromRgb(27, 30, 36) &&
                RowBackground(rows[0]) == dark && RowBackground(game) == Color.FromRgb(40, 63, 72), "Dark palette");
            foreach (Window w in new Window[] { window, dialog, picker, manager, filter })
                Check(ColorOf(w.Background) == ThemeColor("Window") && ColorOf(w.Foreground) == ThemeColor("Text"),
                    "Theme missing in " + w.GetType().Name);
            Check(ColorOf(((TextBox)picker.FindName("Hex")).Background) == dark && picker.Rgb == 0xfffbeb &&
                ColorOf(((ListBox)manager.FindName("Entries")).Background) == dark, "Picker or manager fields");
            Console.WriteLine("PASS S08-03 live theme bindings, dialog surfaces and picker colors");

            var distinct = Enumerable.Range(0, 4).Select(i =>
            {
                palette.SelectedIndex = i;
                return RowBackground(game);
            }).Distinct().Count();
            Check(distinct == 4 && window.ColorPalette == "Cool", "Palette choices ignored");
            Command("SetFolderColor", "Arcade", 0xfffbeb);
            var manual = Color.FromRgb(255, 251, 235);
            Check(RowBackground(game) == manual && ColorOf(FolderCell(game).Foreground) == Colors.Black,
                "Unreadable light row in Dark");
            scope.SelectedIndex = 1;
            Check(RowBackground(game) == dark && ColorOf(FolderCell(game).Background) == manual &&
                ColorOf(FolderCell(game).Foreground) == Colors.Black, "Folder-only contrast");
            slider.Value = 50;
            Check(ColorOf(FolderCell(game).Background) == Color.FromRgb(141, 141, 136), "Intensity blend");
            slider.Value = 0;
            Check(ColorOf(FolderCell(game).Background) == dark && ColorOf(FolderCell(game).Foreground) == Colors.White,
                "Zero intensity");
            slider.Value = 100;
            window.Filter = "Zulu";
            Check(RowBackground(game) == ThemeColor("Match") && ColorOf(FolderCell(game).Foreground) ==
                ThemeColor("OnMatch"), "Folder cell overrode search");
            Select(game);
            Check(RowBackground(game) == ThemeColor("Highlight") &&
                ColorOf(FolderCell(game).Foreground) == ThemeColor("OnHighlight"), "Selection lost");
            var run = Visuals(grid).OfType<TextBlock>().SelectMany(t => t.Inlines.OfType<Run>())
                .First(r => r.Text == "Zulu" && r.Background != null);
            Check(ColorOf(run.Background) == ThemeColor("Mark") && ColorOf(run.Foreground) == ThemeColor("OnMark"),
                "Unreadable matching text");
            Select();
            window.Filter = null;
            Check(ColorOf(FolderCell(game).Background) == manual, "Manual RGB drift");
            Console.WriteLine("PASS S08-04 dark search and selection over folder-only manual colors, inline matches and contrast");

            slider.Value = 50;
            window.Theme = "Light";
            Command("LoadViewPreferences", (object)null);
            Command("LoadViewPreferences", settings);
            Check(window.ColorScope == "Folder cell" && window.ColorPalette == "Cool" &&
                window.Theme == "Light" && window.ColorIntensity == 50, "Appearance settings did not round-trip");
            window.ColorIntensity = 100;
            Check(ColorOf(FolderCell(game).Background) == manual, "Blended color persisted instead of RGB");
            window.ColorScope = "Whole row";
            Check(RowBackground(game) == manual, "Row scope not restored");
            Console.WriteLine("PASS S08-05 four palettes, intensity, scope, saved RGB and theme round-trip");

            // Drive the same transition as Windows preference events without changing the runner's settings.
            var update = typeof(MainWindow).Assembly.GetType("GDMENUCardManager.ThemeManager")
                .GetMethod("UpdatePalette", BindingFlags.NonPublic | BindingFlags.Static);
            window.Theme = "System";
            update.Invoke(null, new object[] { false, true });
            Check(RowBackground(rows[0]) == dark && RowBackground(game) == manual, "System dark");
            update.Invoke(null, new object[] { false, false });
            Check(RowBackground(rows[0]) == Colors.White, "System light");
            window.Theme = "Dark";
            update.Invoke(null, new object[] { true, false });
            Check(window.HighContrast && RowBackground(game) == SystemColors.WindowColor &&
                RowBackground(rows[2]) == SystemColors.WindowColor &&
                ColorOf(window.Foreground) == SystemColors.WindowTextColor, "High contrast must override Dark");
            update.Invoke(null, new object[] { false, false });
            Check(!window.HighContrast && RowBackground(game) == manual && RowBackground(rows[0]) == dark,
                "Lost manual tint or forced theme after contrast mode");
            Check(Card.ItemList.SequenceEqual(rows) && !Card.UndoManager.CanUndo && !Card.UndoManager.CanRedo,
                "Changing appearance changed the card");
            Console.WriteLine("PASS S08-06 simulated Windows appearance and high contrast transitions, source and history");
            Select(game);
            CheckTemplates(dialog, theme, slider);
            Console.WriteLine("PASS S08-03b context menu reopening, nested commands, editors, scrollbars and header grips");
        }
        finally
        {
            Command("LoadViewPreferences", (object)null);
            if (Directory.Exists(root))
                Directory.Delete(root, true);
        }
    }

    private static void CheckTemplates(Window dialog, ComboBox theme, Slider slider)
    {
        Check(grid.TryFindResource(new ComponentResourceKey(typeof(DataGrid), "DataGridSelectAllButtonStyle"))
            is Style, "Grid selection corner resource");
        var menu = (ContextMenu)grid.FindResource("rowmenu");
        var sub = menu.Items.OfType<MenuItem>().Single(item => item.Name == "RowColorMenu");
        // Simulate menu lifecycle events and lay out actual containers without a desktop popup.
        foreach (string choice in new[] { "Light", "Dark" })
        {
            window.Theme = choice;
            menu.RaiseEvent(new RoutedEventArgs(ContextMenu.OpenedEvent, menu));
            try
            {
                Layout(menu);
                Check(ColorOf(menu.Background) == ThemeColor("Surface"),
                    $"{choice} context menu surface {menu.Background}, expected {ThemeColor("Surface")}");
                Check(sub.Visibility == Visibility.Visible && sub.Template.FindName("PART_Popup", sub) is Popup,
                    $"Submenu template missing in {choice}, visibility {sub.Visibility}");
            }
            finally { menu.RaiseEvent(new RoutedEventArgs(ContextMenu.ClosedEvent, menu)); }
        }

        static void Layout(FrameworkElement control)
        {
            control.Measure(new Size(750, 800));
            control.Arrange(new Rect(control.DesiredSize));
            control.UpdateLayout();
            Pump();
        }

        var editor = new ComboBox { IsEditable = true, Text = "Arcade" };
        var bar = new ScrollBar { Orientation = Orientation.Horizontal };
        var header = Visuals(grid).OfType<DataGridColumnHeader>()
            .Single(h => h.Column?.SortMemberPath == nameof(GdItem.SdNumber));
        Layout(new StackPanel { Children = { editor, bar } });
        Layout((FrameworkElement)dialog.Content);
        Check(ColorOf(header.Background) == ThemeColor("Surface") &&
            header.Template.FindName("PART_RightHeaderGripper", header) is Thumb, "Header or resize grip");
        Check(bar.Template.FindName("PART_Track", bar) is Track track && !track.IsDirectionReversed &&
            track.Orientation == Orientation.Horizontal && slider.Template.FindName("PART_Track", slider) is Track,
            "Horizontal scroll or intensity track");
        Check(editor.Template.FindName("PART_EditableTextBox", editor) is TextBox text &&
            ColorOf(text.Background) == ThemeColor("Field") && theme.Template.FindName("PART_Popup", theme) is Popup,
            "Folder editor or dropdown");
    }
}
#endif
