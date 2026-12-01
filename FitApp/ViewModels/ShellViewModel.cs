using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FitApp.Services;
using FitApp.ViewModels.Pages;

namespace FitApp.ViewModels;

/// <summary>
/// The main layout after login: a sidebar with seven pages and the selected page next to it.
/// Works like NavigationService, one level down: CurrentPage decides what is shown on the right.
///
/// It also keeps the running workout (if any). While a workout runs, the Home button shows it,
/// so the user can open another page and come back without losing the timer or the logged sets.
/// </summary>
public partial class ShellViewModel : ObservableObject
{
    public ShellViewModel()
    {
        currentPage = new HomeViewModel(this);
    }

    /// <summary>The user's name under the logo. Observable, because the Profile page can change it.</summary>
    [ObservableProperty]
    private string userName = AppServices.Auth.CurrentUser?.Name ?? "";

    /// <summary>Called by the Profile page after saving, so the sidebar shows the new name.</summary>
    public void RefreshUserName() => UserName = AppServices.Auth.CurrentUser?.Name ?? "";

    [ObservableProperty]
    private ObservableObject currentPage;

    /// <summary>The workout that is running right now, or null.</summary>
    public WorkoutSessionViewModel? ActiveWorkout { get; private set; }

    /// <summary>
    /// The name of the page that is shown, e.g. "Calendar". The sidebar buttons bind to it,
    /// so the right button is highlighted even when a page opens another page (Home → Calendar).
    /// </summary>
    [ObservableProperty]
    private string currentPageName = "Home";

    /// <summary>Called by the sidebar buttons. The parameter is the page name, e.g. "Nutrition".</summary>
    [RelayCommand]
    public void Navigate(string page)
    {
        CurrentPageName = page;
        CurrentPage = page switch
        {
            "Calendar" => new CalendarViewModel(this),
            "Exercises" => new ExercisesViewModel(),
            "Nutrition" => new NutritionViewModel(),
            "Progress" => new ProgressViewModel(),
            "Profile" => new ProfileViewModel(this),
            "Settings" => new SettingsViewModel(this),
            _ => ActiveWorkout ?? (ObservableObject)new HomeViewModel(this) // Home, or the running workout
        };
    }

    /// <summary>Called by the Home page or the Calendar when the user starts a workout.</summary>
    public void StartWorkout(WorkoutSessionViewModel workout)
    {
        ActiveWorkout = workout;
        CurrentPage = workout;
        CurrentPageName = "Home"; // the running workout lives behind the Home button
    }

    /// <summary>Called by the workout when it is finished or discarded. Goes back to a fresh Home page.</summary>
    public void EndWorkout()
    {
        ActiveWorkout = null;
        CurrentPage = new HomeViewModel(this);
        CurrentPageName = "Home";
    }

    [RelayCommand]
    private void Logout()
    {
        ActiveWorkout?.StopTimer(); // a running workout is not saved when logging out
        AppServices.Auth.Logout();
        AppServices.Navigation.NavigateTo(new LoginViewModel());
    }
}
