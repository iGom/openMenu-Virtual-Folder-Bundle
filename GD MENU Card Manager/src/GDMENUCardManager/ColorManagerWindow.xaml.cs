using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace GDMENUCardManager
{
    internal sealed record ColorEntry(string Label, int Rgb, Action<int?> Change)
    {
        public string Hex => $"#{Rgb:X6}";
        public Brush Brush => new SolidColorBrush(FolderColorConverter.FromRgb(Rgb));
    }

    public partial class ColorManagerWindow : Window
    {
        private readonly MainWindow _main;

        public ColorManagerWindow(MainWindow main)
        {
            InitializeComponent();
            _main = main;
            Reload();
        }

        private void Reload()
        {
            Entries.ItemsSource = _main.ColorEntries().ToList();
            ResetButton.IsEnabled = Entries.HasItems;
            Empty.Visibility = Entries.HasItems ? Visibility.Collapsed : Visibility.Visible;
            SelectionChangedHandler(null, null);
        }

        private void SelectionChangedHandler(object sender, SelectionChangedEventArgs e)
        {
            EditButton.IsEnabled = Entries.SelectedItems.Count == 1;
            RemoveButton.IsEnabled = Entries.SelectedItems.Count > 0;
        }

        private void Edit_Click(object sender, RoutedEventArgs e)
        {
            if (Entries.SelectedItem is not ColorEntry entry)
                return;
            var picker = new RowColorPicker(entry.Label, entry.Rgb) { Owner = this };
            if (picker.ShowDialog() != true)
                return;
            entry.Change(picker.Rgb);
            _main.RefreshColors();
            Reload();
        }

        private void Remove_Click(object sender, RoutedEventArgs e)
        {
            foreach (var entry in Entries.SelectedItems.Cast<ColorEntry>().ToArray())
                entry.Change(null);
            _main.RefreshColors();
            Reload();
        }

        private void Reset_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show(this, "Remove all manual game and folder colors for all cards?",
                Title, MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes)
                return;
            _main.ResetManualColors();
            Reload();
        }

        private void Regenerate_Click(object sender, RoutedEventArgs e) => _main.RegeneratePalette();
    }
}
