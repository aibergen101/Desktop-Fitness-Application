namespace FitApp.Models;

/// <summary>A completed workout, with its duration and the user's notes.</summary>
public class WorkoutSession
{
    public int Id { get; set; }
    public DateTime StartedAt { get; set; }
    public int DurationMinutes { get; set; }
    public string Notes { get; set; } = "";

    /// <summary>Set when the session was started from a planned workout in the calendar.</summary>
    public int? PlannedWorkoutId { get; set; }
    public PlannedWorkout? PlannedWorkout { get; set; }

    public List<WorkoutSet> Sets { get; set; } = new();
}

/// <summary>One logged set: which exercise, how many reps, with what weight.</summary>
public class WorkoutSet
{
    public int Id { get; set; }
    public int SessionId { get; set; }
    public WorkoutSession? Session { get; set; }
    public int ExerciseId { get; set; }
    public Exercise? Exercise { get; set; }
    public int SetNumber { get; set; }
    public int Reps { get; set; }
    public double WeightKg { get; set; }
}
