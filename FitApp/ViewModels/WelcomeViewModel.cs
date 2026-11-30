using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FitApp.Services;

namespace FitApp.ViewModels;

/// <summary>The first screen: slogan, background video, "Start" and "Log in".</summary>
public partial class WelcomeViewModel : ObservableObject
{
    /// <summary>Only one account per computer: Start is for new users, Log in for the existing one.</summary>
    public bool HasAccount { get; } = AppServices.Auth.HasAccount();
    public bool CanStart => !HasAccount;

    [RelayCommand]
    private void Start() => AppServices.Navigation.NavigateTo(new OnboardingViewModel());

    [RelayCommand]
    private void Login() => AppServices.Navigation.NavigateTo(new LoginViewModel());
}
