using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FitApp.Services;
using FitApp.ViewModels.Pages;

namespace FitApp.ViewModels;

/// <summary>
/// The main layout after login: a sidebar with seven pages and the selected page next to it.
/// Works like NavigationService, one level down: CurrentPage decides what is shown on the right.
/// </summary>
public partial class ShellViewModel : ObservableObject
{
    public string UserName { get; } = AppServices.Auth.CurrentUser?.Name ?? "";

    [ObservableProperty]
    private ObservableObject currentPage = new HomeViewModel();

    /// <summary>Called by the sidebar buttons. The parameter is the page name, e.g. "Nutrition".</summary>
    [RelayCommand]
    private void Navigate(string page)
    {
        CurrentPage = page switch
        {
            "Calendar" => new CalendarViewModel(),
            "Exercises" => new ExercisesViewModel(),
            "Nutrition" => new NutritionViewModel(),
            "Progress" => new ProgressViewModel(),
            "Profile" => new ProfileViewModel(),
            "Settings" => new SettingsViewModel(),
            _ => new HomeViewModel()
        };
    }

    [RelayCommand]
    private void Logout()
    {
        AppServices.Auth.Logout();
        AppServices.Navigation.NavigateTo(new LoginViewModel());
    }
}
