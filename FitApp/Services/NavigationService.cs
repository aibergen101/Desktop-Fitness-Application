using CommunityToolkit.Mvvm.ComponentModel;

namespace FitApp.Services;

/// <summary>
/// Decides which screen the main window shows (Welcome, Onboarding, Login or the main Shell).
///
/// How it works: MainWindow has a ContentControl bound to CurrentViewModel.
/// App.xaml has a DataTemplate for every ViewModel type that says which View to draw for it.
/// So "navigating" just means setting CurrentViewModel to a new ViewModel.
/// </summary>
public partial class NavigationService : ObservableObject
{
    [ObservableProperty]
    private ObservableObject? currentViewModel;

    public void NavigateTo(ObservableObject viewModel) => CurrentViewModel = viewModel;
}
