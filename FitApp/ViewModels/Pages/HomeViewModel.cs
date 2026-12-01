using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FitApp.Models;
using FitApp.Services;

namespace FitApp.ViewModels.Pages;

/// <summary>
/// Home page: the main page after login.
///
///  1. A greeting with the user's name.
///  2. Three ways to train: today's planned workout (from the calendar), a saved workout, or an empty workout.
///  3. Two summary cards: calories eaten today against the target, and water today.
///  4. The latest finished workouts, with their notes.
/// </summary>
public partial class HomeViewModel : PageViewModel
{
    private readonly WorkoutService workouts = AppServices.Workouts;
    private readonly ShellViewModel shell;

    /// <param name="shell">The main layout. Home asks it to open the workout session.</param>
    public HomeViewModel(ShellViewModel shell) : base("Nav_Home")
    {
        this.shell = shell;
        var user = AppServices.Auth.CurrentUser ?? new UserProfile();

        // 1. "Hi, Alex"
        Greeting = string.Format(LanguageService.Get("Home_Greeting"), user.Name);

        // 2. Ways to train
        PlannedToday = workouts.GetPlannedWorkoutForToday();
        Templates = workouts.GetTemplates();
        SelectedTemplate = Templates.FirstOrDefault(); // so Start works with one click

        // 3. Today's calories and water against the targets from the Nutrition calculator
        var targets = NutritionCalculator.Calculate(user);
        CaloriesTarget = targets.Calories;
        CaloriesEaten = AppServices.Nutrition.GetCaloriesEaten(DateTime.Today);
        WaterGoalMl = targets.WaterMl;
        WaterMl = AppServices.Nutrition.GetWaterMl(DateTime.Today);

        // 4. Recent workouts
        bool useLbs = AppServices.Settings.Load().WeightUnit == WeightUnit.Lbs;
        RecentWorkouts = workouts.GetRecentSessions(5).Select(s => new WorkoutSummaryRow(s, useLbs)).ToList();
    }

    /// <summary>For example "Hi, Alex".</summary>
    public string Greeting { get; }

    // ==================== 2. Ways to train ====================

    /// <summary>Today's workout from the calendar, or null when nothing is planned (or it is already done).</summary>
    public PlannedWorkout? PlannedToday { get; }
    public bool HasPlannedToday => PlannedToday != null;

    /// <summary>"Planned for today: Push day", or a hint that nothing is planned.</summary>
    public string PlannedTodayText => PlannedToday?.WorkoutTemplate != null
        ? string.Format(LanguageService.Get("Home_PlannedToday"), PlannedToday.WorkoutTemplate.Name)
        : LanguageService.Get("Home_NothingPlanned");

    [RelayCommand]
    private void StartPlanned()
    {
        var template = PlannedToday?.WorkoutTemplate;
        if (template == null) return;
        StartWorkout(template.Name, ExercisesOf(template), PlannedToday!.Id);
    }

    /// <summary>Shown instead of the start button when nothing is planned for today.</summary>
    public bool HasNothingPlanned => PlannedToday == null;

    /// <summary>Opens the Calendar page, where the user plans workouts.</summary>
    [RelayCommand]
    private void OpenCalendar() => shell.Navigate("Calendar");

    /// <summary>The saved workouts, for the "Pick a saved workout" list.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasTemplates), nameof(HasNoTemplates))]
    private List<WorkoutTemplate> templates = new();

    public bool HasTemplates => Templates.Count > 0;
    public bool HasNoTemplates => Templates.Count == 0;

    [ObservableProperty]
    private WorkoutTemplate? selectedTemplate;

    [ObservableProperty]
    private string templateError = "";

    [RelayCommand]
    private void StartTemplate()
    {
        if (SelectedTemplate == null)
        {
            TemplateError = LanguageService.Get("Error_PickWorkout");
            return;
        }
        StartWorkout(SelectedTemplate.Name, ExercisesOf(SelectedTemplate), null);
    }

    [RelayCommand]
    private void DeleteTemplate()
    {
        if (SelectedTemplate == null)
        {
            TemplateError = LanguageService.Get("Error_PickWorkout");
            return;
        }
        workouts.DeleteTemplate(SelectedTemplate.Id);
        TemplateError = "";
        Templates = workouts.GetTemplates();
        SelectedTemplate = Templates.FirstOrDefault();
    }

    [RelayCommand]
    private void StartEmpty() => StartWorkout(LanguageService.Get("Home_EmptyWorkout"), [], null);

    /// <summary>Creates the workout session and lets the Shell show it.</summary>
    private void StartWorkout(string title, IEnumerable<Exercise> exercises, int? plannedWorkoutId) =>
        shell.StartWorkout(new WorkoutSessionViewModel(title, exercises, plannedWorkoutId, shell.EndWorkout));

    /// <summary>The exercises of a saved workout, in the order the user put them. Also used by the Calendar.</summary>
    public static IEnumerable<Exercise> ExercisesOf(WorkoutTemplate template) =>
        template.Exercises.OrderBy(e => e.Order).Where(e => e.Exercise != null).Select(e => e.Exercise!);

    // ==================== 3. Summary cards ====================

    public double CaloriesEaten { get; }
    public double CaloriesTarget { get; }
    public string CaloriesText => $"{CaloriesEaten:0} / {CaloriesTarget:0} kcal";

    public int WaterMl { get; }
    public int WaterGoalMl { get; }
    public string WaterText => $"{WaterMl} / {WaterGoalMl} ml";

    // ==================== 4. Recent workouts ====================

    public List<WorkoutSummaryRow> RecentWorkouts { get; }
    public bool HasNoWorkouts => RecentWorkouts.Count == 0;
}
