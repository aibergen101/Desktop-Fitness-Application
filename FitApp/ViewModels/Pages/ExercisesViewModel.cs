using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FitApp.Models;
using FitApp.Services;

namespace FitApp.ViewModels.Pages;

/// <summary>
/// Exercises page: the exercise library.
///
///  1. On the left, all exercises grouped by muscle group (chest, back, legs, shoulders, arms, core),
///     with a search box.
///  2. On the right, the selected exercise: looping technique video (or a placeholder),
///     step-by-step technique, key tips and common mistakes.
///  3. A form to add a custom exercise. Custom exercises have no video and can be deleted.
/// </summary>
public partial class ExercisesViewModel : PageViewModel
{
    private readonly WorkoutService service = AppServices.Workouts;

    /// <summary>Every exercise in the database. Sections only holds the ones that match the search.</summary>
    private List<Exercise> allExercises = new();

    public ExercisesViewModel() : base("Nav_Exercises")
    {
        LoadExercises();

        // Show the first exercise right away, so the page is never empty.
        if (allExercises.Count > 0)
            SelectExercise(allExercises[0]);
    }

    // ==================== 1. The grouped list ====================

    [ObservableProperty]
    private string searchText = "";

    /// <summary>One section per muscle group that has at least one matching exercise.</summary>
    [ObservableProperty]
    private List<MuscleGroupSection> sections = new();

    partial void OnSearchTextChanged(string value) => ApplySearch();

    private void LoadExercises()
    {
        allExercises = service.GetExercises();
        ApplySearch();
    }

    private void ApplySearch()
    {
        var matching = allExercises
            .Where(e => string.IsNullOrWhiteSpace(SearchText) ||
                        e.Name.Contains(SearchText.Trim(), StringComparison.OrdinalIgnoreCase));

        // GroupBy puts the exercises of the same muscle group together, in the order of the enum.
        Sections = matching
            .GroupBy(e => e.MuscleGroup)
            .OrderBy(g => g.Key)
            .Select(g => new MuscleGroupSection(g.Key, g.ToList()))
            .ToList();
    }

    // ==================== 2. The selected exercise ====================

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelection))]
    private ExerciseDetails? selected;

    public bool HasSelection => Selected != null;

    /// <summary>Message under the Delete button, e.g. why an exercise can't be deleted.</summary>
    [ObservableProperty]
    private string deleteMessage = "";

    /// <summary>Called when an exercise in the list is clicked.</summary>
    [RelayCommand]
    private void SelectExercise(Exercise exercise)
    {
        Selected = new ExerciseDetails(exercise);
        DeleteMessage = "";
    }

    [RelayCommand]
    private void DeleteSelected()
    {
        if (Selected == null || !Selected.IsCustom) return;

        if (!service.DeleteCustomExercise(Selected.Exercise.Id))
        {
            DeleteMessage = LanguageService.Get("Exercises_CantDelete");
            return;
        }

        LoadExercises();
        Selected = allExercises.Count > 0 ? new ExerciseDetails(allExercises[0]) : null;
    }

    // ==================== 3. Custom exercise ====================

    /// <summary>The form is hidden until the user clicks "Add custom exercise".</summary>
    [ObservableProperty]
    private bool isCustomFormOpen;

    [ObservableProperty] private string customName = "";
    [ObservableProperty] private MuscleGroup customGroup = MuscleGroup.Chest;
    [ObservableProperty] private string customSteps = "";
    [ObservableProperty] private string customTips = "";
    [ObservableProperty] private string customMistakes = "";
    [ObservableProperty] private string customError = "";

    [RelayCommand]
    private void ToggleCustomForm()
    {
        IsCustomFormOpen = !IsCustomFormOpen;
        CustomError = "";
    }

    [RelayCommand]
    private void SaveCustomExercise()
    {
        CustomError = "";
        string name = CustomName.Trim();

        if (name.Length == 0)
        {
            CustomError = LanguageService.Get("Error_ExerciseName");
            return;
        }
        if (allExercises.Any(e => e.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
        {
            CustomError = LanguageService.Get("Error_ExerciseExists");
            return;
        }

        // Technique, tips and mistakes are optional: one item per line, like the built-in exercises.
        var exercise = service.AddCustomExercise(new Exercise
        {
            Name = name,
            MuscleGroup = CustomGroup,
            TechniqueSteps = CustomSteps.Trim(),
            Tips = CustomTips.Trim(),
            CommonMistakes = CustomMistakes.Trim()
        });

        // Show the new exercise in the list and open it.
        SearchText = "";
        LoadExercises();
        SelectExercise(exercise);

        // Clear and close the form.
        CustomName = CustomSteps = CustomTips = CustomMistakes = "";
        IsCustomFormOpen = false;
    }
}
