namespace FitApp.Models;

/// <summary>An exercise in the library, with its technique description.</summary>
public class Exercise
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public MuscleGroup MuscleGroup { get; set; }

    // Each of these holds several lines of text, one step/tip/mistake per line.
    public string TechniqueSteps { get; set; } = "";
    public string Tips { get; set; } = "";
    public string CommonMistakes { get; set; } = "";

    /// <summary>Relative path to the looping technique video. Null for custom exercises.</summary>
    public string? VideoPath { get; set; }
    public bool IsCustom { get; set; }
}
