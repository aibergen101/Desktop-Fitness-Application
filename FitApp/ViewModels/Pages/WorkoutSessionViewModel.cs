using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FitApp.Models;
using FitApp.Services;

namespace FitApp.ViewModels.Pages;

/// <summary>
/// A running workout, opened from the Home page.
///
///  1. A timer records how long the workout takes.
///  2. For each exercise the user logs sets: reps and weight.
///  3. Exercises can be added or removed during the workout.
///  4. Notes: how it felt or what to change next time.
///  5. Finish saves everything to the database; Discard throws it away.
///  6. The exercise list can be saved as a workout, to pick it again next time.
///
/// While a workout is running, ShellViewModel keeps it alive, so the user can look at another page
/// (e.g. the technique of an exercise) and come back through Home without losing anything.
/// </summary>
public partial class WorkoutSessionViewModel : ObservableObject
{
    private readonly WorkoutService service = AppServices.Workouts;
    private readonly DispatcherTimer timer;
    private readonly int? plannedWorkoutId;

    /// <summary>Called when the workout is finished or discarded, so the Shell can go back to Home.</summary>
    private readonly Action onClosed;

    /// <param name="title">Shown at the top, e.g. "Push day" or "Empty workout".</param>
    /// <param name="startExercises">The exercises to begin with (from a saved workout), or an empty list.</param>
    /// <param name="plannedWorkoutId">Set when the workout was started from today's calendar entry.</param>
    /// <param name="onClosed">What to do when the workout ends.</param>
    public WorkoutSessionViewModel(string title, IEnumerable<Exercise> startExercises, int? plannedWorkoutId, Action onClosed)
    {
        Title = title;
        this.plannedWorkoutId = plannedWorkoutId;
        this.onClosed = onClosed;

        // Weights are typed in the unit chosen in Settings and stored in kg.
        useLbs = AppServices.Settings.Load().WeightUnit == WeightUnit.Lbs;

        foreach (var exercise in startExercises)
            AddExerciseToWorkout(exercise);

        AllExercises = service.GetExercises();

        // If the workout was started from a saved workout, saving the list again updates that one.
        TemplateName = plannedWorkoutId == null && Exercises.Count > 0 ? title : "";

        // 1. The timer: ticks every second and updates the clock on screen.
        StartedAt = DateTime.Now;
        timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        timer.Tick += (_, _) => OnPropertyChanged(nameof(ElapsedText));
        timer.Start();
    }

    public string Title { get; }

    // ==================== 1. Timer ====================

    public DateTime StartedAt { get; }

    /// <summary>"12:34", or "1:02:05" after an hour.</summary>
    public string ElapsedText
    {
        get
        {
            var elapsed = DateTime.Now - StartedAt;
            return elapsed.TotalHours >= 1 ? elapsed.ToString(@"h\:mm\:ss") : elapsed.ToString(@"mm\:ss");
        }
    }

    /// <summary>Stops the clock. Called when the workout ends or the user logs out.</summary>
    public void StopTimer() => timer.Stop();

    // ==================== 2. Exercises and sets ====================

    private readonly bool useLbs;

    /// <summary>"kg" or "lbs", shown above the weight column.</summary>
    public string WeightUnitText => useLbs ? "lbs" : "kg";

    public ObservableCollection<SessionExercise> Exercises { get; } = new();

    [ObservableProperty]
    private string errorText = "";

    /// <summary>Adds a new set under an exercise. It copies the previous set, because sets are often the same.</summary>
    [RelayCommand]
    private void AddSet(SessionExercise exercise)
    {
        var last = exercise.Sets.LastOrDefault();
        exercise.Sets.Add(new SetRow(exercise, exercise.Sets.Count + 1, last?.Reps ?? "", last?.Weight ?? ""));
    }

    [RelayCommand]
    private void RemoveSet(SetRow set)
    {
        var sets = set.Owner.Sets;
        sets.Remove(set);

        // Number the remaining sets again: 1, 2, 3, ...
        for (int i = 0; i < sets.Count; i++)
            sets[i].SetNumber = i + 1;
    }

    // ==================== 3. Add or remove exercises ====================

    /// <summary>The exercise library, for the "Add exercise" list.</summary>
    public List<Exercise> AllExercises { get; }

    [ObservableProperty]
    private Exercise? exerciseToAdd;

    [RelayCommand]
    private void AddExercise()
    {
        if (ExerciseToAdd == null) return;
        AddExerciseToWorkout(ExerciseToAdd);
        ExerciseToAdd = null;
    }

    [RelayCommand]
    private void RemoveExercise(SessionExercise exercise) => Exercises.Remove(exercise);

    /// <summary>Adds an exercise with one empty set, so the user can start typing right away.</summary>
    private void AddExerciseToWorkout(Exercise exercise)
    {
        var item = new SessionExercise(exercise);
        item.Sets.Add(new SetRow(item, 1, "", ""));
        Exercises.Add(item);
    }

    // ==================== 4. Notes ====================

    [ObservableProperty]
    private string notes = "";

    // ==================== 5. Finish or discard ====================

    [RelayCommand]
    private void Finish()
    {
        ErrorText = "";
        var sets = new List<WorkoutSet>();

        foreach (var exercise in Exercises)
        {
            int setNumber = 0;
            foreach (var row in exercise.Sets)
            {
                // A completely empty row is simply skipped (e.g. a set the user didn't do).
                if (string.IsNullOrWhiteSpace(row.Reps) && string.IsNullOrWhiteSpace(row.Weight))
                    continue;

                // Reps: a whole number from 1 to 1000.
                if (!int.TryParse(row.Reps.Trim(), out int reps) || reps < 1 || reps > 1000)
                {
                    ErrorText = string.Format(LanguageService.Get("Error_Reps"), exercise.Name, row.SetNumber);
                    return;
                }

                // Weight: empty means bodyweight (0). Otherwise 0 to 1000 in the user's unit.
                double weight = 0;
                if (!string.IsNullOrWhiteSpace(row.Weight) &&
                    (!TryParseNumber(row.Weight, out weight) || weight < 0 || weight > 1000))
                {
                    ErrorText = string.Format(LanguageService.Get("Error_SetWeight"), exercise.Name, row.SetNumber);
                    return;
                }

                setNumber++;
                sets.Add(new WorkoutSet
                {
                    ExerciseId = exercise.Exercise.Id,
                    SetNumber = setNumber,
                    Reps = reps,
                    WeightKg = useLbs ? UnitConverter.LbsToKg(weight) : weight // always stored in kg
                });
            }
        }

        if (sets.Count == 0)
        {
            ErrorText = LanguageService.Get("Error_NoSets");
            return;
        }

        var duration = DateTime.Now - StartedAt;
        service.SaveSession(new WorkoutSession
        {
            StartedAt = StartedAt,
            DurationMinutes = Math.Max(1, (int)Math.Round(duration.TotalMinutes)),
            Notes = Notes.Trim(),
            PlannedWorkoutId = plannedWorkoutId,
            Sets = sets
        });

        StopTimer();
        onClosed();
    }

    [RelayCommand]
    private void Discard()
    {
        // A simple Yes/No question, so a mis-click doesn't throw away a whole workout.
        var answer = MessageBox.Show(LanguageService.Get("Workout_DiscardQuestion"), LanguageService.Get("AppName"),
            MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (answer != MessageBoxResult.Yes) return;

        StopTimer();
        onClosed();
    }

    // ==================== 6. Save as a workout ====================

    [ObservableProperty]
    private string templateName = "";

    [ObservableProperty]
    private string templateMessage = "";

    /// <summary>Saves the current exercise list under a name. An existing workout with that name is updated.</summary>
    [RelayCommand]
    private void SaveAsTemplate()
    {
        if (string.IsNullOrWhiteSpace(TemplateName))
        {
            TemplateMessage = LanguageService.Get("Error_TemplateName");
            return;
        }
        if (Exercises.Count == 0)
        {
            TemplateMessage = LanguageService.Get("Error_TemplateEmpty");
            return;
        }

        service.SaveTemplate(TemplateName.Trim(), Exercises.Select(e => e.Exercise.Id).ToList());
        TemplateMessage = LanguageService.Get("Workout_TemplateSaved");
    }

    /// <summary>Reads a number typed by the user. Accepts both "2.5" and "2,5".</summary>
    private static bool TryParseNumber(string text, out double value) =>
        double.TryParse(text.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
}
