using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Windows.Data;
using GDMENUCardManager.Core;

namespace GDMENUCardManager
{
    // Share expansion state across the group containers recreated by a sort or filter.
    internal sealed class FolderGroup : INotifyPropertyChanged
    {
        public string Label { get; }
        public bool IsMenu { get; }
        public event PropertyChangedEventHandler PropertyChanged;
        private bool _expanded = true;

        public FolderGroup(string label, bool isMenu = false)
        {
            Label = label;
            IsMenu = isMenu;
        }

        public bool Expanded
        {
            get => _expanded;
            set
            {
                if (IsMenu || value == _expanded)
                    return;
                _expanded = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Expanded)));
            }
        }
    }

    internal sealed class FolderGroups : GroupDescription
    {
        private readonly FolderGroup _menu = new FolderGroup("Menu", true);
        private readonly Dictionary<string, FolderGroup> _groups = new(StringComparer.Ordinal);

        public override object GroupNameFromItem(object item, int level, CultureInfo culture) =>
            item is GdItem game ? For(game) : _menu;

        public FolderGroup For(GdItem item)
        {
            if (item.SdNumber == 1 || item.IsMenuItem)
                return _menu;
            string path = item.Folder ?? "";
            if (!_groups.TryGetValue(path, out var group))
                _groups.Add(path, group = new FolderGroup(path.Length == 0 ? "(No folder)" : path));
            return group;
        }

        public void ExpandAll(bool expanded)
        {
            foreach (var group in _groups.Values)
                group.Expanded = expanded;
        }
    }
}
