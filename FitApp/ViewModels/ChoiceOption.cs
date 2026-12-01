using FitApp.Services;

namespace FitApp.ViewModels;

/// <summary>
/// One answer card in a choice list (for example "Build muscle" on the goal question).
/// Value is what gets saved (e.g. Goal.BuildMuscle); Title and Description are what the user sees.
/// </summary>
public record ChoiceOption(object Value, string Title, string Description = "")
{
    /// <summary>Builds an option whose title and description come from the language file ("Key" and "Key_Desc").</summary>
    public static ChoiceOption FromKey(object value, string key) =>
        new(value, LanguageService.Get(key), LanguageService.Get(key + "_Desc"));
}
