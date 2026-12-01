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
│                 SettingsService, UnitConverter, NutritionCalculator (formulas),
│                 NutritionService (food log, water, meal plans),
│                 WorkoutService (exercises, saved workouts, sessions),
│                 ProgressService (weigh-ins, workouts and calories for the charts),
│                 ProfileService (profile edits, photo), AppServices (shared instances)
├── ViewModels/   one ViewModel per screen; Pages/ holds the seven sidebar pages
├── Views/        the XAML for each screen; Pages/ holds the sidebar pages
├── Converters/   small XAML helpers (e.g. show a panel only on its onboarding step)
├── Themes/       Dark.xaml (default), Light.xaml, Performance.xaml + shared Styles.xaml
├── Languages/    en.xaml, ar.xaml, tr.xaml, fr.xaml (the same keys in every file)
└── Media/        welcome and exercise videos (.mp4), see Media/README.md
```

## How navigation works

`MainWindow` contains one `ContentControl` bound to `NavigationService.CurrentViewModel`.
`App.xaml` has a `DataTemplate` for every ViewModel that says which View draws it.
So moving to another screen is just `AppServices.Navigation.NavigateTo(new LoginViewModel())`.
After login, `ShellViewModel` does the same for the sidebar pages with its `CurrentPage`.

## Workouts

- **Home** offers three ways to train: today's planned workout (from the Calendar), a saved workout, or an empty workout.
- **Workout session** (`WorkoutSessionViewModel`): a timer, a set table (reps and weight) per exercise,
  add/remove exercises, notes, and "Save as a workout" to reuse the exercise list. Finish saves a
  `WorkoutSession` with its `WorkoutSet` rows. While a workout runs, the Shell keeps it, so the Home
  button brings it back after visiting another page.
- **Exercises**: the library grouped by muscle group, with a looping technique video
  (`Media/Exercises/*.mp4`, placeholder until the clips are added), steps, tips and common mistakes.
  Users can add custom exercises (no video) and delete them while they are unused.

## Calendar

The Calendar page (`CalendarViewModel`) is a custom month grid: an `ItemsControl` with a 7-column
`UniformGrid` that holds 42 `CalendarDay` squares (6 weeks, Monday first). The standard WPF `Calendar`
is not used because it is hard to style and can't show text inside a day.

- Each day shows its **planned** workout (accent color), a **✓** when a workout was done, or **Missed**
  when a past plan was never done. Days of the previous and next month are faded; today's number is circled.
- Click a day to see it in the panel on the right:
  - **Today and later**: plan a saved workout (one plan per day; planning again replaces it), or remove the plan.
  - **Today**: start the planned workout. Home's "Start today's workout" button uses the same plan.
  - **Today and earlier**: the workouts that were done, with their duration, sets, volume and notes.
- A finished session stores the `PlannedWorkoutId` it was started from, which is how a plan counts as done.
- Home shows "Open the Calendar" when nothing is planned for today.

## Build order

1. ✅ Project skeleton: database models, seed data, navigation, themes
2. ✅ Welcome screen, onboarding, registration and login
3. ✅ Nutrition page and calculator
4. ✅ Exercise library and workout session with notes
5. ✅ Progress charts
6. ✅ Calendar
7. ✅ Profile and settings: units and languages

## Nutrition calculation

All formulas are in `Services/NutritionCalculator.cs` (pure maths, no database or UI):

| Step | Formula |
|---|---|
| BMR (Mifflin-St Jeor) | 10·weight + 6.25·height − 5·age + 5 (male) / −161 (female) |
| TDEE | BMR × activity factor (1.2 / 1.375 / 1.55 / 1.725 / 1.9) |
| Calorie target | TDEE +10 % build muscle, +5 % stronger, −20 % lose weight, −10 % recomposition, ±0 maintain; "fix my diet" / "plan my meals" use the target weight (−15 % / +10 % / ±0) |
| Protein | 2.2 g/kg in a calorie deficit, otherwise 1.8 g/kg |
| Fat | 0.9 g/kg |
| Carbs | the calories left: (target − protein·4 − fat·9) / 4 |
| Water | 35 ml/kg, rounded to 50 ml |

Example: man, 25 years, 180 cm, 80 kg, moderate activity, build muscle →
BMR 1805 kcal, TDEE 2798 kcal, target 3078 kcal, 144 g protein, 72 g fat, 463 g carbs, 2800 ml water.

## Progress

The Progress page (`ProgressViewModel`) draws its charts with [LiveCharts2](https://livecharts.dev)
(NuGet package `LiveChartsCore.SkiaSharpView.WPF`, works offline):

- **Weight**: a line of every weigh-in, with the target weight as a dashed line. "Today's weight" logs
  a new weigh-in (one per day) and also updates the profile weight, so the nutrition targets follow it.
- **Muscle focus**: a donut chart of how many sets each muscle group got, with a small table next to it.
- **Workout history**: number of workouts, total and average time, total volume (reps × weight) and the list of workouts.
- **Calorie history**: calories eaten per day as bars, with the daily target as a dashed line.

The last three follow the "Last 7 days / Last 30 days" switch. The chart colors are read from the current theme
(`ChartStyle`), so they match Dark, Light and Performance.

## Profile

The Profile page (`ProfileViewModel`) shows everything from onboarding, all editable: photo, name, sex, age,
height, current and target weight, goal, experience, activity level and workout preference.

- **Your numbers** shows the BMI (with its category) and the daily targets. They are recalculated while you type,
  with the same `NutritionCalculator` the Nutrition page uses, so you see the effect before saving.
- **Save changes** writes the profile. Nothing else needs updating: Nutrition, Home and Progress calculate their
  targets from the profile each time they open. A changed current weight is also saved as today's weigh-in,
  exactly like "Today's weight" on the Progress page, so the two always agree.
- **Change password** checks the current password, then stores a new salted PBKDF2 hash.
- Numbers are shown in the units chosen in Settings. A box you don't touch keeps its exact stored value,
  so switching to lbs and saving never makes the weight drift by rounding.

## Settings and languages

Every choice on the Settings page is applied and saved straight away:

- **Theme**: Dark, Light or Performance (`ThemeService` swaps the color dictionary).
- **Units**: kg/lbs and cm/in. The database always stores kg and cm; pages only convert what they show.
- **Language**: English, Arabic, Turkish or French. `LanguageService` swaps the text dictionary
  (`Languages/xx.xaml`), and for Arabic it sets `FlowDirection="RightToLeft"` on the window, which mirrors
  every page. Charts, videos and the profile photo stay left-to-right so they aren't drawn mirrored.
  Dates (month and day names) follow the app language too.

The built-in foods and exercises come from `foods.json` and `exercises.json` and stay in English.
