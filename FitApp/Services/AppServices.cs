namespace FitApp.Services;

/// <summary>
/// One shared instance of every service, so any ViewModel can reach them,
/// e.g. AppServices.Navigation.NavigateTo(...).
/// This keeps the project simple: no dependency-injection container is needed.
/// </summary>
public static class AppServices
{
    public static NavigationService Navigation { get; } = new();
    public static AuthService Auth { get; } = new();
    public static SettingsService Settings { get; } = new();
    public static ThemeService Theme { get; } = new();
    public static LanguageService Language { get; } = new();
    public static NutritionService Nutrition { get; } = new();
    public static WorkoutService Workouts { get; } = new();
    public static ProgressService Progress { get; } = new();
    public static ProfileService Profile { get; } = new();
}
