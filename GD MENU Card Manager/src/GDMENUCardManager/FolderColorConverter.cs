using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using GDMENUCardManager.Core;

namespace GDMENUCardManager
{
    public sealed class RowTextConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is not SolidColorBrush brush || (SystemParameters.HighContrast &&
                brush.Color == SystemColors.WindowColor))
                return SystemColors.WindowTextBrush;
            static double Linear(double c) => c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
            var rgb = brush.Color;
            double luminance = 0.2126 * Linear(rgb.R / 255d) + 0.7152 * Linear(rgb.G / 255d)
                + 0.0722 * Linear(rgb.B / 255d);
            return luminance > 0.179 ? Brushes.Black : Brushes.White;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
            throw new NotSupportedException();
    }

    public sealed class FolderColorConverter : IMultiValueConverter
    {
        // Resolve precedence once per data row. The active scope decides which
        // surface consumes this brush, even when WPF recycles a row or cell.
        public static readonly DependencyProperty TintBrushProperty = DependencyProperty.RegisterAttached(
            "TintBrush", typeof(Brush), typeof(FolderColorConverter));
        public static Brush GetTintBrush(DependencyObject row) => (Brush)row.GetValue(TintBrushProperty);
        public static void SetTintBrush(DependencyObject row, Brush value) => row.SetValue(TintBrushProperty, value);

        // No game objects or folder names are retained by the converter.
        private readonly Dictionary<Color, SolidColorBrush> _brushes = new();

        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            // Ip is also bound so late menu detection invalidates a recycled row.
            if (values[0] is not GdItem item || values[2] is not int number || number == 1 ||
                item.IsMenuItem || values[4] is not MainWindow window || window.ColorMode == 2 ||
                values[5] is not MenuKind.openMenu || SystemParameters.HighContrast)
                return ThemeManager.Field;

            Color color;
            if (window.ManualColor(item) is int rgb)
                color = FromRgb(rgb);
            else if (window.AutomaticFolderColors && values[1] is string folder && !string.IsNullOrWhiteSpace(folder))
            {
                color = PaletteColor(folder, ThemeManager.IsDark, window.PaletteSeed, window.ColorPalette);
            }
            else
                return ThemeManager.Field;

            color = DisplayColor(color, window.ColorIntensity);
            if (!_brushes.TryGetValue(color, out var brush))
            {
                brush = new SolidColorBrush(color);
                brush.Freeze();
                if (_brushes.Count >= 2048)
                    _brushes.Clear();
                _brushes.Add(color, brush);
            }
            return brush;
        }

        internal static Brush Sample(string folder, MainWindow window) =>
            SystemParameters.HighContrast ? ThemeManager.Field :
                new SolidColorBrush(DisplayColor(PaletteColor(folder, ThemeManager.IsDark, window.PaletteSeed,
                    window.ColorPalette), window.ColorIntensity));

        private static Color DisplayColor(Color color, int intensity)
        {
            // Blend a display copy only. A manual assignment always stores its original RGB.
            if (intensity < 100)
            {
                var neutral = ThemeManager.Field.Color;
                byte Blend(byte channel, byte background) =>
                    (byte)((channel * intensity + background * (100 - intensity) + 50) / 100);
                color = Color.FromRgb(Blend(color.R, neutral.R), Blend(color.G, neutral.G), Blend(color.B, neutral.B));
            }
            return color;
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) =>
            throw new NotSupportedException();

        // GdItem.Folder is already normalized. Use the full, case-sensitive primary
        // path, just like the folder tools. FNV-1a gives the same value across runs.
        internal static Color Tint(string folder, bool dark) => PaletteColor(folder, dark, 0);

        internal static Color FromRgb(int rgb) => Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);

        private static Color PaletteColor(string folder, bool dark, uint seed, string palette = "Classic")
        {
            uint hash = 2166136261 ^ seed;
            foreach (char ch in folder)
                hash = unchecked((hash ^ ch) * 16777619u);

            // Skip the yellow hue band used by search. Vary lightness independently
            // so nearby hues can still be distinguished without darkening text.
            int hue = (int)(hash % 330);
            if (hue >= 35)
                hue += 30;
            if (palette == "Cool")
                hue = 145 + (int)(hash % 130);
            else if (palette == "Warm")
                hue = (310 + (int)(hash % 85)) % 360;
            int shade = (int)((hash >> 16) % 3);
            int low = dark ? 30 + 5 * shade : 205 + 7 * shade;
            int high = dark ? 62 + 5 * shade : 244 + 4 * shade;
            if (palette == "Vivid")
            {
                if (dark)
                    high += 42;
                else
                    low -= 46;
            }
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
