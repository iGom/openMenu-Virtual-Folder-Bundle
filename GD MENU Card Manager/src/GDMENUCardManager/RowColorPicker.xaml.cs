using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace GDMENUCardManager
{
    public partial class RowColorPicker : Window
    {
        private bool _updating;
        public int Rgb { get; private set; }

        public RowColorPicker(string label, int initial)
        {
            InitializeComponent();
            TargetLabel.Text = label;
            int[] palette =
            {
                0xffd8d8, 0xffdfbf, 0xffedac, 0xd6f1bf, 0xb4ebe6, 0xc6e3ff, 0xe0d4ff, 0xffd2ee,
                0xf48585, 0xffab62, 0xfcd34d, 0x86cf78, 0x55c7bf, 0x75abed, 0xad94ed, 0xe58abb,
                0xa53040, 0xa7531f, 0x88640b, 0x276746, 0x016569, 0x254e88, 0x553483, 0x84295d,
                0xffffff, 0xf1f5f9, 0xd0dce7, 0xadbcca, 0x768699, 0x475569, 0x263143, 0x101820
            };
            foreach (int rgb in palette)
            {
                var button = new Button
                {
                    Margin = new Thickness(3), Height = 26, ToolTip = $"#{rgb:X6}",
                    Background = new SolidColorBrush(FolderColorConverter.FromRgb(rgb))
                };
                button.Click += (_, _) => ShowColor(rgb);
                Swatches.Children.Add(button);
            }
            ShowColor(initial);
        }

        private void ShowColor(int rgb, bool keepHex = false, bool keepChannels = false)
        {
            _updating = true;
            Rgb = rgb;
            var color = FolderColorConverter.FromRgb(rgb);
            Preview.Background = new SolidColorBrush(color);
            Sample.Foreground = (Brush)new RowTextConverter().Convert(Preview.Background, typeof(Brush), null, null);
            if (!keepHex)
                Hex.Text = $"#{rgb:X6}";
            if (!keepChannels)
            {
                Red.Text = color.R.ToString();
                Green.Text = color.G.ToString();
                Blue.Text = color.B.ToString();
            }
            Apply.IsEnabled = true;
            _updating = false;
        }

        private void HexChanged(object sender, TextChangedEventArgs e)
        {
            if (_updating || Apply == null)
                return;
            var digits = Hex.Text.Trim();
            if (digits.StartsWith("#"))
                digits = digits.Substring(1);
            if (digits.Length == 6 && int.TryParse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out int rgb))
                ShowColor(rgb, keepHex: true);
            else
                Apply.IsEnabled = false;
        }

        private void RgbChanged(object sender, TextChangedEventArgs e)
        {
            if (_updating || Apply == null)
                return;
            if (byte.TryParse(Red.Text, out byte r) && byte.TryParse(Green.Text, out byte g) && byte.TryParse(Blue.Text, out byte b))
                ShowColor((r << 16) | (g << 8) | b, keepChannels: true);
            else
                Apply.IsEnabled = false;
        }

        private void More_Click(object sender, RoutedEventArgs e)
        {
            using var picker = new System.Windows.Forms.ColorDialog
            {
                Color = System.Drawing.Color.FromArgb(255, (Rgb >> 16) & 255, (Rgb >> 8) & 255, Rgb & 255),
                FullOpen = true
            };
            if (picker.ShowDialog(new Win32Window(this)) == System.Windows.Forms.DialogResult.OK)
                ShowColor(picker.Color.ToArgb() & 0xffffff);
        }

        private void Apply_Click(object sender, RoutedEventArgs e) => DialogResult = true;
    }
}
