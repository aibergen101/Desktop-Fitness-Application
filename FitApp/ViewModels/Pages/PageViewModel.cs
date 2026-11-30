using CommunityToolkit.Mvvm.ComponentModel;
using FitApp.Services;

namespace FitApp.ViewModels.Pages;

/// <summary>
/// Base class for the seven sidebar pages. Gives each page a title.
/// Pages that don't have their own View yet are drawn with PlaceholderView (see App.xaml).
/// </summary>
public abstract class PageViewModel : ObservableObject
{
    /// <param name="titleKey">Key of the page title in the language file, e.g. "Nav_Nutrition".</param>
    protected PageViewModel(string titleKey)
    {
        Title = LanguageService.Get(titleKey);
    }

    public string Title { get; }
}

// The pages below are empty for now. Each one gets its own View and logic
// later, following the build order in the specification.

/// <summary>Nutrition: daily targets, meals, water tracker. (Build step 3)</summary>
public class NutritionViewModel() : PageViewModel("Nav_Nutrition");

/// <summary>Exercise library with technique videos. (Build step 4)</summary>
public class ExercisesViewModel() : PageViewModel("Nav_Exercises");

/// <summary>Weight chart, muscle focus, workout and calorie history. (Build step 5)</summary>
public class ProgressViewModel() : PageViewModel("Nav_Progress");

/// <summary>Month grid with planned and completed workouts. (Build step 6)</summary>
public class CalendarViewModel() : PageViewModel("Nav_Calendar");

/// <summary>Photo, body parameters, BMI, change password. (Build step 7)</summary>
public class ProfileViewModel() : PageViewModel("Nav_Profile");
