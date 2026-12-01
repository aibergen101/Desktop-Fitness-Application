using System.IO;
using FitApp.Models;
using FitApp.Services;

namespace FitApp.ViewModels.Pages;

// Small display classes used by the Exercises page. They hold values that are ready to show.

/// <summary>One muscle group (chest, back, ...) with its exercises. The list on the left is made of these.</summary>
public class MuscleGroupSection
{
    public MuscleGroupSection(MuscleGroup group, List<Exercise> exercises)
    {
        Title = ExerciseDetails.GroupName(group);
        Exercises = exercises;
    }

    public string Title { get; }
    public List<Exercise> Exercises { get; }
}

/// <summary>Everything the detail panel shows for the selected exercise.</summary>
public class ExerciseDetails
{
    public ExerciseDetails(Exercise exercise)
    {
        Exercise = exercise;
        Name = exercise.Name;
        Group = GroupName(exercise.MuscleGroup);
        IsCustom = exercise.IsCustom;

        // The texts are stored with one item per line. The steps get numbers: "1. ...", "2. ..."
        Steps = SplitLines(exercise.TechniqueSteps).Select((line, i) => $"{i + 1}. {line}").ToList();
        Tips = SplitLines(exercise.Tips).Select(line => "• " + line).ToList();
        Mistakes = SplitLines(exercise.CommonMistakes).Select(line => "• " + line).ToList();

        // The video is played only if the file really exists next to the .exe.
        // Until the team adds the clips (and for custom exercises) a placeholder is shown instead.
        if (!string.IsNullOrEmpty(exercise.VideoPath))
        {
            string fullPath = Path.Combine(AppContext.BaseDirectory, exercise.VideoPath);
            if (File.Exists(fullPath))
                VideoUri = new Uri(fullPath);
        }
    }

    public Exercise Exercise { get; }
    public string Name { get; }
    public string Group { get; }
    public bool IsCustom { get; }
    public List<string> Steps { get; }
    public List<string> Tips { get; }
    public List<string> Mistakes { get; }

    /// <summary>Full path of the looping technique video, or null when there is no video.</summary>
    public Uri? VideoUri { get; }
    public bool HasVideo => VideoUri != null;

    // Used to hide a heading when its list is empty (custom exercises may have no tips, for example).
    public bool HasSteps => Steps.Count > 0;
    public bool HasTips => Tips.Count > 0;
    public bool HasMistakes => Mistakes.Count > 0;

    /// <summary>The muscle group in the current language, e.g. "Muscle_Chest" → "Chest".</summary>
    public static string GroupName(MuscleGroup group) => LanguageService.Get("Muscle_" + group);

    private static List<string> SplitLines(string text) =>
        text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
}
