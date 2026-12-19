using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using GDMENUCardManager.Core;

namespace GDMENUCardManager
{
    public partial class FolderFilterWindow : Window
    {
        private sealed class Option
        {
            public string Path { get; init; }
            public string Label => Path.Length == 0 ? "(No folder)" : Path;
            public bool Primary { get; init; }
            public bool Chosen { get; set; }
        }

        private readonly List<Option> _options;
        public bool IncludeAlternatives => Alternatives.IsChecked == true;
        public string[] SelectedPaths => _options.Where(o => o.Chosen && (o.Primary || IncludeAlternatives))
            .Select(o => o.Path).ToArray();

        public FolderFilterWindow(IEnumerable<GdItem> games, ISet<string> selected, bool includeAlternatives)
        {
            InitializeComponent();
            var primary = games.Select(g => g.Folder ?? "").ToHashSet(StringComparer.Ordinal);
            _options = primary.Concat(games.SelectMany(g => g.AlternativeFolders))
                .Distinct(StringComparer.Ordinal).OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
                .Select(f => new Option { Path = f, Primary = primary.Contains(f), Chosen = selected?.Contains(f) == true })
                .ToList();
            Alternatives.IsChecked = includeAlternatives;
            PathsChanged(null, null);
        }

        private void PathsChanged(object sender, RoutedEventArgs e)
        {
            if (_options == null)
                return;
            string query = Find.Text.Trim();
            Folders.ItemsSource = _options.Where(o => (o.Primary || IncludeAlternatives) &&
                o.Label.Contains(query, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        private void SelectShown_Click(object sender, RoutedEventArgs e)
        {
            foreach (Option option in Folders.Items)
                option.Chosen = true;
            Folders.Items.Refresh();
        }

        private void Clear_Click(object sender, RoutedEventArgs e)
        {
            foreach (var option in _options)
                option.Chosen = false;
            Folders.Items.Refresh();
        }

        private void Apply_Click(object sender, RoutedEventArgs e) => DialogResult = true;
    }
}
