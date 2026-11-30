using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FitApp.Services;

namespace FitApp.ViewModels;

/// <summary>Password screen for the existing account.</summary>
public partial class LoginViewModel : ObservableObject
{
    public string Greeting { get; } =
        string.Format(LanguageService.Get("Login_Greeting"), AppServices.Auth.GetAccountName());

    /// <summary>Set from the view's code-behind, because a PasswordBox can't be data-bound (for security).</summary>
    public string Password { get; set; } = "";

    [ObservableProperty]
    private string errorMessage = "";

    [RelayCommand]
    private void Login()
    {
        if (AppServices.Auth.Login(Password))
            AppServices.Navigation.NavigateTo(new ShellViewModel());
        else
            ErrorMessage = LanguageService.Get("Login_WrongPassword");
    }

    [RelayCommand]
    private void Back() => AppServices.Navigation.NavigateTo(new WelcomeViewModel());
}
