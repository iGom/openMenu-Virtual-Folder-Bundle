#if WINDOWS
using System;
using System.Reflection;
using System.Windows.Media;
using GDMENUCardManager;

internal static partial class ViewSortChecks
{
    private static void CheckPalette()
    {
        var tint = typeof(FolderColorConverter).GetMethod("Tint", BindingFlags.Static | BindingFlags.NonPublic);
        Color Sample(string folder, bool dark) => (Color)tint.Invoke(null, new object[] { folder, dark });
        // Fixed samples catch process-randomized hashing, including between separate CI runs.
        Check(Sample("Arcade", false) == Color.FromRgb(219, 243, 252), "Light Arcade tint");
        Check(Sample("Arcade", true) == Color.FromRgb(40, 63, 72), "Dark Arcade tint");
        Check(Sample(@"Action\Arcade", false) == Color.FromRgb(221, 212, 248) &&
            Sample(@"Fighting\Arcade", false) == Color.FromRgb(240, 205, 244), "Parent path ignored");
        Console.WriteLine("PASS S04-01 stable light and dark tints for full primary paths");
    }
}
#endif
