using System.Windows;
using FitApp.Data;
using FitApp.Services;
using FitApp.ViewModels;

namespace FitApp;

/// <summary>
/// Entry point of the app. Startup order:
/// 1. create/seed the database, 2. apply saved theme and language, 3. show the Welcome screen.
/// </summary>
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        DatabaseInitializer.Initialize();

        var settings = AppServices.Settings.Load();
        AppServices.Theme.Apply(settings.Theme);
        AppServices.Language.Apply(settings.Language);

        AppServices.Navigation.NavigateTo(new WelcomeViewModel());

        var window = new MainWindow
        {
            DataContext = AppServices.Navigation,
            FlowDirection = AppServices.Language.FlowDirection // right-to-left for Arabic
        };
        window.Show();
    }
}
