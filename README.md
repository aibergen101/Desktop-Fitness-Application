# FitApp

An offline Windows desktop fitness app (university project). It helps people train correctly
and eat for their goal: build muscle, lose fat, keep their weight, or recompose.

Built with C# / .NET 10, WPF, MVVM (CommunityToolkit.Mvvm) and a local SQLite database (EF Core).
Everything runs offline; data is stored in `%LocalAppData%\FitApp\fitapp.db`.

## Running

1. Install the [.NET 10 SDK](https://dotnet.microsoft.com/download) and Visual Studio 2026 or JetBrains Rider.
2. Open `FitApp.sln` and run the `FitApp` project (or `dotnet run --project FitApp` on Windows).

The database is created and filled with ~100 foods and 12 exercises on the first launch.
To start over, delete the `%LocalAppData%\FitApp` folder.

## Project structure

```
FitApp/
├── Models/       entity classes, one per database table (14 tables) + Enums.cs
├── Data/         AppDbContext, DatabaseInitializer (seeding), foods.json, exercises.json
├── Services/     AuthService (PBKDF2), NavigationService, ThemeService, LanguageService,
│                 SettingsService, UnitConverter, AppServices (shared instances)
├── ViewModels/   one ViewModel per screen; Pages/ holds the seven sidebar pages
├── Views/        the XAML for each screen; Pages/ holds the sidebar pages
├── Converters/   small XAML helpers (e.g. show a panel only on its onboarding step)
├── Themes/       Dark.xaml (default), Light.xaml, Performance.xaml + shared Styles.xaml
├── Languages/    en.xaml (ar, tr, fr come at the end of the project)
└── Media/        welcome and exercise videos (.mp4), see Media/README.md
```

## How navigation works

`MainWindow` contains one `ContentControl` bound to `NavigationService.CurrentViewModel`.
`App.xaml` has a `DataTemplate` for every ViewModel that says which View draws it.
So moving to another screen is just `AppServices.Navigation.NavigateTo(new LoginViewModel())`.
After login, `ShellViewModel` does the same for the sidebar pages with its `CurrentPage`.

## Build order

1. ✅ Project skeleton: database models, seed data, navigation, themes
2. ✅ Welcome screen, onboarding, registration and login
3. Nutrition page and calculator
4. Exercise library and workout session with notes
5. Progress charts
6. Calendar
7. Profile and settings: units and languages
