using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Security;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;

namespace GDMENUCardManager
{
    internal static class ThemeManager
    {
        private static ResourceDictionary _palette;
        private static string _choice = "System";
        internal static bool HighContrast { get; private set; }
        internal static bool IsDark { get; private set; }
        internal static SolidColorBrush Field { get; private set; }
        internal static event Action Changed;

        internal static void Install()
        {
            if (_palette != null)
                return;

            var app = Application.Current;
            Apply("System");
            app.Resources.MergedDictionaries.Add(new ResourceDictionary
            {
                Source = new Uri("/GDMENUCardManager;component/Themes/Controls.xaml", UriKind.Relative)
            });

            EventManager.RegisterClassHandler(typeof(Window), FrameworkElement.LoadedEvent,
                new RoutedEventHandler((sender, _) => UpdateCaption((Window)sender)));
            EventManager.RegisterClassHandler(typeof(ContextMenu), ContextMenu.OpenedEvent,
                new RoutedEventHandler(MenuOpened));
            SystemParameters.StaticPropertyChanged += ParametersChanged;
            SystemEvents.UserPreferenceChanged += PreferencesChanged;
            app.Exit += (_, _) =>
            {
                SystemParameters.StaticPropertyChanged -= ParametersChanged;
                SystemEvents.UserPreferenceChanged -= PreferencesChanged;
            };
        }

        // A shared row menu is detached while closed. It can miss the application
        // resource invalidation that reaches windows during a theme change.
        private static void MenuOpened(object sender, RoutedEventArgs e)
        {
            var menu = (ContextMenu)sender;
            var palette = _palette;
            menu.Resources.MergedDictionaries.Add(palette);
            menu.Closed += RemovePalette;

            void RemovePalette(object source, RoutedEventArgs args)
            {
                menu.Closed -= RemovePalette;
                menu.Resources.MergedDictionaries.Remove(palette);
            }
        }

        private static void ParametersChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(SystemParameters.HighContrast))
                Refresh();
        }

        private static void PreferencesChanged(object sender, UserPreferenceChangedEventArgs e) => Refresh();

        // UserPreferenceChanged can arrive off the WPF dispatcher.
        private static void Refresh()
        {
            var app = Application.Current;
            if (app != null && !app.Dispatcher.HasShutdownStarted)
                app.Dispatcher.BeginInvoke(new Action(() => Apply(_choice, true)));
        }

        private static bool WindowsUsesDarkApps()
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
                return key?.GetValue("AppsUseLightTheme") is 0;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
            {
                return false;
            }
        }

        internal static void Apply(string choice, bool force = false)
        {
            var app = Application.Current;
            if (app == null || (!force && choice == _choice && _palette != null))
                return;
            _choice = choice;
            UpdatePalette(SystemParameters.HighContrast, choice == "System" && WindowsUsesDarkApps());
        }

        // Resolve one consistent snapshot for controls, row converters and open dialogs.
        private static void UpdatePalette(bool contrast, bool darkApps)
        {
            var app = Application.Current;
            HighContrast = contrast;
            IsDark = !contrast && (_choice == "Dark" || (_choice == "System" && darkApps));

            SolidColorBrush Pick(int light, int dark, SolidColorBrush accessible)
            {
                if (contrast)
                    return accessible;
                var brush = new SolidColorBrush(FolderColorConverter.FromRgb(IsDark ? dark : light));
                brush.Freeze();
                return brush;
            }

            Field = Pick(0xffffff, 0x1b1e24, SystemColors.WindowBrush);
            var next = new ResourceDictionary
            {
                ["Theme.Window"] = Pick(0xf5f6f8, 0x22262d, SystemColors.WindowBrush),
                ["Theme.Field"] = Field,
                ["Theme.Surface"] = Pick(0xf0f2f5, 0x303641, SystemColors.WindowBrush),
                ["Theme.Text"] = Pick(0x20242b, 0xf0f3f7, SystemColors.WindowTextBrush),
                ["Theme.Muted"] = Pick(0x536071, 0xb4bfce, SystemColors.GrayTextBrush),
                ["Theme.Border"] = Pick(0x9ca6b4, 0x687485, SystemColors.WindowTextBrush),
                ["Theme.Grid"] = Pick(0xd6dce4, 0x485261, SystemColors.WindowTextBrush),
                ["Theme.Hover"] = Pick(0xdcecff, 0x394e67, SystemColors.WindowBrush),
                ["Theme.Accent"] = Pick(0x005db4, 0x86c3ff, SystemColors.HotTrackBrush),
                ["Theme.Highlight"] = IsDark ? Pick(0x205994, 0x205994, SystemColors.HighlightBrush) : SystemColors.HighlightBrush,
                ["Theme.OnHighlight"] = IsDark ? Brushes.White : SystemColors.HighlightTextBrush,
                ["Theme.Match"] = Pick(0xfbf0c4, 0x594313, SystemColors.HighlightBrush),
                ["Theme.OnMatch"] = Pick(0x202020, 0xfff5d0, SystemColors.HighlightTextBrush),
                ["Theme.Mark"] = Pick(0xffe066, 0xffd668, SystemColors.HighlightTextBrush),
                ["Theme.OnMark"] = Pick(0x151515, 0x151515, SystemColors.HighlightBrush)
            };
            var dictionaries = app.Resources.MergedDictionaries;
            if (_palette == null)
                dictionaries.Add(next);
            else
                dictionaries[dictionaries.IndexOf(_palette)] = next;
            _palette = next;
            foreach (Window window in app.Windows)
                UpdateCaption(window);
            Changed?.Invoke();
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        private static void UpdateCaption(Window window)
        {
            if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 17763))
                return;
            var handle = new WindowInteropHelper(window).Handle;
            if (handle == IntPtr.Zero)
                return;
            const int useImmersiveDarkMode = 20;
            int enabled = IsDark ? 1 : 0;
            if (DwmSetWindowAttribute(handle, useImmersiveDarkMode, ref enabled, sizeof(int)) != 0)
                DwmSetWindowAttribute(handle, 19, ref enabled, sizeof(int));
        }
    }
}
