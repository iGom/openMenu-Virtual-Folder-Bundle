using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using GDMENUCardManager.Core;

namespace GDMENUCardManager
{
    public sealed class FolderColorConverter : IMultiValueConverter
    {
        // Cache only the finite set of tints, never game objects or folder names.
        private readonly Dictionary<Color, SolidColorBrush> _brushes = new();

        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            // Ip is also bound so late menu detection invalidates a recycled row.
            if (values[0] is not GdItem item || values[1] is not string folder ||
                string.IsNullOrWhiteSpace(folder) || values[2] is not int number || number == 1 ||
                item.IsMenuItem || values[4] is not true || values[5] is not MenuKind.openMenu ||
                SystemParameters.HighContrast)
                return SystemColors.WindowBrush;

            var background = SystemColors.WindowColor;
            bool dark = 299 * background.R + 587 * background.G + 114 * background.B < 128000;
            Color color = Tint(folder, dark);
            if (!_brushes.TryGetValue(color, out var brush))
            {
                brush = new SolidColorBrush(color);
                brush.Freeze();
                _brushes.Add(color, brush);
            }
            return brush;
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) =>
            throw new NotSupportedException();

        // GdItem.Folder is already normalized. Use the full, case-sensitive primary
        // path, just like the folder tools. FNV-1a gives the same value across runs.
        internal static Color Tint(string folder, bool dark)
        {
            uint hash = 2166136261;
            foreach (char ch in folder)
                hash = unchecked((hash ^ ch) * 16777619u);

            // Skip the yellow hue band used by search. Vary lightness independently
            // so nearby hues can still be distinguished without darkening text.
            int hue = (int)(hash % 330);
            if (hue >= 35)
                hue += 30;
            int shade = (int)((hash >> 16) % 3);
            int low = dark ? 30 + 5 * shade : 205 + 7 * shade;
            int high = dark ? 62 + 5 * shade : 244 + 4 * shade;
            int delta = (high - low) * (hue % 60) / 60;
            byte lo = (byte)low, hi = (byte)high;
            byte rise = (byte)(low + delta), fall = (byte)(high - delta);
            return (hue / 60) switch
            {
                0 => Color.FromRgb(hi, rise, lo),
                1 => Color.FromRgb(fall, hi, lo),
                2 => Color.FromRgb(lo, hi, rise),
                3 => Color.FromRgb(lo, fall, hi),
                4 => Color.FromRgb(rise, lo, hi),
                _ => Color.FromRgb(hi, lo, fall)
            };
        }
    }
}
