using System.Globalization;
using System.Windows;
using FitApp.Models;

namespace FitApp.Services;

/// <summary>
/// Loads the text of the app in the chosen language.
///
/// Every piece of text lives in Languages/en.xaml, ar.xaml, tr.xaml and fr.xaml under the same keys.
/// Views show it with {DynamicResource Key}; code uses LanguageService.Get("Key").
/// Swapping the dictionary updates every {DynamicResource} on screen at once, like the themes do.
/// </summary>
public class LanguageService
{
    public AppLanguage CurrentLanguage { get; private set; } = AppLanguage.English;

    /// <summary>Arabic is written right-to-left, so the whole layout is mirrored.</summary>
    public FlowDirection FlowDirection =>
        CurrentLanguage == AppLanguage.Arabic ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;

    /// <summary>
    /// The culture of the current language, used to write month and day names
    /// (e.g. "December" / "Aralık"), so they match the app language and not the Windows language.
    /// </summary>
    public CultureInfo Culture => CurrentLanguage switch
    {
        AppLanguage.Arabic => new CultureInfo("ar-EG"), // an Arabic culture that uses the Gregorian calendar
        AppLanguage.Turkish => new CultureInfo("tr-TR"),
        AppLanguage.French => new CultureInfo("fr-FR"),
        _ => new CultureInfo("en-GB")
    };

    public void Apply(AppLanguage language)
    {
        string code = language switch
        {
            AppLanguage.Arabic => "ar",
            AppLanguage.Turkish => "tr",
            AppLanguage.French => "fr",
            _ => "en"
        };

        ResourceDictionary newStrings;
        try
        {
            newStrings = new ResourceDictionary { Source = new Uri($"Languages/{code}.xaml", UriKind.Relative) };
        }
        catch (System.IO.IOException)
        {
            // The translation file is missing, so fall back to English.
            newStrings = new ResourceDictionary { Source = new Uri("Languages/en.xaml", UriKind.Relative) };
            language = AppLanguage.English;
        }

        var dictionaries = Application.Current.Resources.MergedDictionaries;
        var old = dictionaries.FirstOrDefault(d => d.Source?.OriginalString.Contains("Languages/") == true);
        if (old != null)
            dictionaries[dictionaries.IndexOf(old)] = newStrings;
        else
            dictionaries.Add(newStrings);

        CurrentLanguage = language;

        // Arabic: mirror the whole window. Every control inside inherits the direction from it.
        // (At startup the window doesn't exist yet; App.xaml.cs sets it when it creates the window.)
        if (Application.Current.MainWindow != null)
            Application.Current.MainWindow.FlowDirection = FlowDirection;
    }

    /// <summary>Returns the text for a key in the current language (or the key itself if it is missing).</summary>
    public static string Get(string key) =>
        Application.Current.TryFindResource(key) as string ?? key;
}
