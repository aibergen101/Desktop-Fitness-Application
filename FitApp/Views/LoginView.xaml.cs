using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using FitApp.ViewModels;

namespace FitApp.Views;

public partial class LoginView : UserControl
{
    public LoginView()
    {
        InitializeComponent();
        Loaded += (_, _) => PasswordInput.Focus();
    }

    private LoginViewModel? ViewModel => DataContext as LoginViewModel;

    /// <summary>
    /// WPF doesn't allow binding PasswordBox.Password (so the password isn't kept in memory as a bound
    /// property everywhere). We copy it to the ViewModel by hand instead.
    /// </summary>
    private void PasswordInput_PasswordChanged(object sender, RoutedEventArgs e)
    {
        if (ViewModel != null) ViewModel.Password = PasswordInput.Password;
    }

    private void PasswordInput_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) ViewModel?.LoginCommand.Execute(null);
    }
}
