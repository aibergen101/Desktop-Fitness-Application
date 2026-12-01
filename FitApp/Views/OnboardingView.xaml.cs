using System.Windows;
using System.Windows.Controls;
using FitApp.ViewModels;

namespace FitApp.Views;

public partial class OnboardingView : UserControl
{
    public OnboardingView()
    {
        InitializeComponent();
    }

    private OnboardingViewModel? ViewModel => DataContext as OnboardingViewModel;

    // PasswordBox can't be data-bound in WPF, so we copy its value into the ViewModel by hand.
    private void PasswordInput_PasswordChanged(object sender, RoutedEventArgs e)
    {
        if (ViewModel != null) ViewModel.Password = PasswordInput.Password;
    }

    private void ConfirmInput_PasswordChanged(object sender, RoutedEventArgs e)
    {
        if (ViewModel != null) ViewModel.ConfirmPassword = ConfirmInput.Password;
    }
}
