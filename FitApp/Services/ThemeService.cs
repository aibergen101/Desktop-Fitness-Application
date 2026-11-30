using System.Windows;
using FitApp.Models;

namespace FitApp.Services;

/// <summary>
/// Switches between the Dark, Light and Performance themes while the app is running.
///
/// Each theme is a ResourceDictionary (Themes/Dark.xaml etc.) that defines the same brush names
/// (BackgroundBrush, AccentBrush, ...). Views use {DynamicResource ...}, so when we swap the
/// dictionary every color on screen updates immediately.
/// </summary>
public class ThemeService
{
    public AppTheme CurrentTheme { get; private set; } = AppTheme.Dark;

    public void Apply(AppTheme theme)
    {
        var newTheme = new ResourceDictionary
        {
            Source = new Uri($"Themes/{theme}.xaml", UriKind.Relative)
        };

        var dictionaries = Application.Current.Resources.MergedDictionaries;

        // Find the theme that is loaded now and replace it with the new one.
        var oldTheme = dictionaries.FirstOrDefault(d => d.Source?.OriginalString.Contains("Themes/") == true
                                                        && !d.Source.OriginalString.EndsWith("Styles.xaml"));
        if (oldTheme != null)
            dictionaries[dictionaries.IndexOf(oldTheme)] = newTheme;
        else
            dictionaries.Insert(0, newTheme);

        CurrentTheme = theme;
    }
}
