using System.Windows;
using System.Windows.Controls;
using FitApp.ViewModels.Pages;

namespace FitApp.Views.Pages;

public partial class ProfileView : UserControl
{
    public ProfileView()
    {
        InitializeComponent();

        // When the ViewModel reports a successful password change, empty the three password boxes.
        DataContextChanged += (_, e) =>
        {
            if (e.OldValue is ProfileViewModel oldVm) oldVm.PasswordChanged -= ClearPasswords;
            if (e.NewValue is ProfileViewModel newVm) newVm.PasswordChanged += ClearPasswords;
        };
    }

    private ProfileViewModel? ViewModel => DataContext as ProfileViewModel;

    // PasswordBox can't be data-bound in WPF, so we copy each value into the ViewModel by hand.
    private void CurrentPasswordInput_PasswordChanged(object sender, RoutedEventArgs e)
    {
        if (ViewModel != null) ViewModel.CurrentPassword = CurrentPasswordInput.Password;
    }

    private void NewPasswordInput_PasswordChanged(object sender, RoutedEventArgs e)
    {
        if (ViewModel != null) ViewModel.NewPassword = NewPasswordInput.Password;
    }

    private void ConfirmPasswordInput_PasswordChanged(object sender, RoutedEventArgs e)
    {
        if (ViewModel != null) ViewModel.ConfirmNewPassword = ConfirmPasswordInput.Password;
    }

    private void ClearPasswords()
    {
        CurrentPasswordInput.Clear();
        NewPasswordInput.Clear();
        ConfirmPasswordInput.Clear();
    }
}
