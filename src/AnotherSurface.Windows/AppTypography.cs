using System.IO;
using FontFamily = System.Windows.Media.FontFamily;

namespace AnotherSurface.Windows;

public static class AppTypography
{
    public static string FontPath { get; } =
        Path.Combine(AppContext.BaseDirectory, "Assets", "Fonts", "Cafe24Ssurround-v2.0.ttf");

    public static FontFamily Family { get; } =
        new(new Uri(AppContext.BaseDirectory), "./Assets/Fonts/#Cafe24 Ssurround");
}
