namespace FitApp.ViewModels;

/// <summary>
/// One answer card in a choice list (for example "Build muscle" on the goal question).
/// Value is what gets saved (e.g. Goal.BuildMuscle); Title and Description are what the user sees.
/// </summary>
public record ChoiceOption(object Value, string Title, string Description = "");
