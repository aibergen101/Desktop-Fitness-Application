namespace FitApp.Models;

/// <summary>A workout planned for a day in the calendar.</summary>
public class PlannedWorkout
{
    public int Id { get; set; }
    public DateTime Date { get; set; }
    public int WorkoutTemplateId { get; set; }
    public WorkoutTemplate? WorkoutTemplate { get; set; }
}
