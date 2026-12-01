namespace FitApp.Models;

/// <summary>A saved workout: a named list of exercises.</summary>
public class WorkoutTemplate
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public List<WorkoutTemplateExercise> Exercises { get; set; } = new();
}

/// <summary>One exercise inside a saved workout, with its position in the list.</summary>
public class WorkoutTemplateExercise
{
    public int Id { get; set; }
    public int TemplateId { get; set; }
    public WorkoutTemplate? Template { get; set; }
    public int ExerciseId { get; set; }
    public Exercise? Exercise { get; set; }
    public int Order { get; set; }
}
