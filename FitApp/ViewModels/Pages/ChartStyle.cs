using System.Windows;
using System.Windows.Media;
using FitApp.Models;
using FitApp.Services;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using LiveChartsCore.SkiaSharpView.Painting.Effects;
using SkiaSharp;

namespace FitApp.ViewModels.Pages;

/// <summary>
/// Colors and paints for the LiveCharts2 charts on the Progress page.
///
/// LiveCharts2 draws with SkiaSharp, so it can't use the WPF theme brushes directly.
/// We read the colors of the current theme (AccentBrush, TextBrush, ...) and turn them into SkiaSharp colors.
/// The Progress page is created again every time it is opened, so after switching the theme
/// the charts pick up the new colors.
/// </summary>
public static class ChartStyle
{
    /// <summary>Reads a color from the current theme, e.g. Theme("AccentBrush").</summary>
    public static SKColor Theme(string brushKey)
    {
        var color = Application.Current.TryFindResource(brushKey) is SolidColorBrush brush
            ? brush.Color
            : Colors.Gray;
        return new SKColor(color.R, color.G, color.B, color.A);
    }

    /// <summary>The main line / bar color: the accent color of the theme.</summary>
    public static SolidColorPaint Accent(float thickness = 2) => new(Theme("AccentBrush")) { StrokeThickness = thickness };

    /// <summary>A dashed line in the subtle text color, used for "target" lines (target weight, calorie target).</summary>
    public static SolidColorPaint TargetLine() => new(Theme("SubtleTextBrush"))
    {
        StrokeThickness = 2,
        PathEffect = new DashEffect([6, 6])
    };

    /// <summary>Text on the axes, in the legend and in tooltips.</summary>
    public static SolidColorPaint Text() => new(Theme("SubtleTextBrush"));

    /// <summary>Thin horizontal grid lines, kept quiet so the data stands out.</summary>
    public static SolidColorPaint GridLines() => new(Theme("BorderBrush")) { StrokeThickness = 1 };

    /// <summary>
    /// One fixed color per muscle group, so Chest is always the same color, whatever the period.
    /// The colors are a colorblind-friendly set; the Light theme uses slightly darker versions.
    /// </summary>
    public static SKColor MuscleColor(MuscleGroup group)
    {
        bool light = AppServices.Theme.CurrentTheme == AppTheme.Light;
        string hex = group switch
        {
            MuscleGroup.Chest => light ? "#257de0" : "#338ced",     // blue
            MuscleGroup.Back => light ? "#f47230" : "#e76624",      // orange
            MuscleGroup.Legs => light ? "#00b894" : "#00a888",      // aqua
            MuscleGroup.Shoulders => light ? "#f2a600" : "#d28e05", // yellow
            MuscleGroup.Arms => light ? "#ee7fac" : "#e24d8b",      // magenta
            _ => light ? "#6a4ce2" : "#9887ef"                      // Core: violet
        };
        return SKColor.Parse(hex);
    }

    /// <summary>An axis with quiet labels and grid lines in the theme colors.</summary>
    public static Axis Axis(Func<double, string> labeler, bool showGrid) => new()
    {
        Labeler = labeler,
        LabelsPaint = Text(),
        SeparatorsPaint = showGrid ? GridLines() : null,
        TextSize = 12
    };
}
