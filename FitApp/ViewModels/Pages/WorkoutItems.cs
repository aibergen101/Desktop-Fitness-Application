using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using FitApp.Models;
using FitApp.Services;

namespace FitApp.ViewModels.Pages;

// Small display classes used by the workout session and the Home page.

/// <summary>One exercise in the running workout, with the sets logged for it.</summary>
public class SessionExercise
{
    public SessionExercise(Exercise exercise)
    {
        Exercise = exercise;
    }

    public Exercise Exercise { get; }
    public string Name => Exercise.Name;
    public string Group => ExerciseDetails.GroupName(Exercise.MuscleGroup);

    /// <summary>ObservableCollection: the screen updates by itself when a set is added or removed.</summary>
    public ObservableCollection<SetRow> Sets { get; } = new();
}

/// <summary>
/// One row in the set table: set number, reps and weight.
/// Reps and weight are text, because they are bound to text boxes; they are checked when the workout is finished.
/// </summary>
public partial class SetRow : ObservableObject
{
    public SetRow(SessionExercise owner, int setNumber, string reps, string weight)
    {
        Owner = owner;
        this.setNumber = setNumber;
        this.reps = reps;
        this.weight = weight;
    }

    /// <summary>The exercise this set belongs to, so the × button knows which list to remove it from.</summary>
    public SessionExercise Owner { get; }

    [ObservableProperty] private int setNumber;
    [ObservableProperty] private string reps;
    [ObservableProperty] private string weight;
}

/// <summary>A finished workout as shown in "Recent workouts" on the Home page.</summary>
public class WorkoutSummaryRow
{
    public WorkoutSummaryRow(WorkoutSession session, bool useLbs)
    {
        // "Mon, 30 Nov 2026 · 18:05"
        DateText = session.StartedAt.ToString("ddd, d MMM yyyy · HH:mm", AppServices.Language.Culture);

        // Total volume = reps × weight, added up over all sets (a common way to measure training load).
        double volumeKg = session.Sets.Sum(s => s.Reps * s.WeightKg);
        double volume = useLbs ? UnitConverter.KgToLbs(volumeKg) : volumeKg;

        // "45 min · 12 sets · 3 450 kg"
        Details = string.Format(LanguageService.Get("Workout_SummaryDetails"),
            session.DurationMinutes, session.Sets.Count, volume, useLbs ? "lbs" : "kg");

        // "Squat, Bench press, Barbell row" (each exercise once, in the order it was done)
        Exercises = string.Join(", ", session.Sets
            .OrderBy(s => s.Id)
            .Select(s => s.Exercise?.Name ?? "")
            .Distinct());

        Notes = session.Notes;
    }

    public string DateText { get; }
    public string Details { get; }
    public string Exercises { get; }
    public string Notes { get; }
    public bool HasNotes => !string.IsNullOrWhiteSpace(Notes);
}
