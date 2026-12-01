using FitApp.Data;
using FitApp.Models;
using Microsoft.EntityFrameworkCore;

namespace FitApp.Services;

/// <summary>
/// Reads and saves everything about training: the exercise library, saved workouts (templates),
/// today's planned workout and the completed workout sessions with their sets and notes.
/// Like NutritionService, each method opens a short-lived database connection.
/// </summary>
public class WorkoutService
{
    // ===== Exercise library =====

    /// <summary>All built-in and custom exercises, sorted by muscle group and then by name.</summary>
    public List<Exercise> GetExercises()
    {
        using var db = new AppDbContext();
        return db.Exercises.OrderBy(e => e.MuscleGroup).ThenBy(e => e.Name).ToList();
    }

    /// <summary>Saves an exercise the user created. Custom exercises have no video.</summary>
    public Exercise AddCustomExercise(Exercise exercise)
    {
        exercise.IsCustom = true;
        exercise.VideoPath = null;
        using var db = new AppDbContext();
        db.Exercises.Add(exercise);
        db.SaveChanges();
        return exercise;
    }

    /// <summary>
    /// Deletes a custom exercise. Returns false (and deletes nothing) when the exercise is a built-in one,
    /// or when it is already used in a logged set or a saved workout, so no history is lost.
    /// </summary>
    public bool DeleteCustomExercise(int exerciseId)
    {
        using var db = new AppDbContext();
        var exercise = db.Exercises.Find(exerciseId);
        if (exercise == null || !exercise.IsCustom) return false;

        bool isUsed = db.WorkoutSets.Any(s => s.ExerciseId == exerciseId)
                   || db.WorkoutTemplateExercises.Any(t => t.ExerciseId == exerciseId);
        if (isUsed) return false;

        db.Exercises.Remove(exercise);
        db.SaveChanges();
        return true;
    }

    // ===== Saved workouts (templates) =====

    /// <summary>All saved workouts with their exercises, in the order the user put them.</summary>
    public List<WorkoutTemplate> GetTemplates()
    {
        using var db = new AppDbContext();
        return db.WorkoutTemplates
            .Include(t => t.Exercises.OrderBy(e => e.Order)) // the exercises, in order
            .ThenInclude(e => e.Exercise)                    // and the Exercise row of each one
            .OrderBy(t => t.Name)
            .ToList();
    }

    /// <summary>
    /// Saves a list of exercises as a workout with the given name.
    /// If a workout with that name already exists, its exercise list is replaced
    /// (this is how the user adds or removes exercises in a saved workout).
    /// </summary>
    public void SaveTemplate(string name, List<int> exerciseIds)
    {
        using var db = new AppDbContext();
        var template = db.WorkoutTemplates
            .Include(t => t.Exercises)
            .FirstOrDefault(t => t.Name.ToLower() == name.ToLower());

        if (template == null)
        {
            template = new WorkoutTemplate { Name = name };
            db.WorkoutTemplates.Add(template);
        }
        else
        {
            template.Exercises.Clear(); // the old list is replaced by the new one below
        }

        for (int i = 0; i < exerciseIds.Count; i++)
        {
            template.Exercises.Add(new WorkoutTemplateExercise { ExerciseId = exerciseIds[i], Order = i + 1 });
        }

        db.SaveChanges();
    }

    /// <summary>Deletes a saved workout. Completed sessions stay in the history.</summary>
    public void DeleteTemplate(int templateId)
    {
        using var db = new AppDbContext();
        var template = db.WorkoutTemplates.Include(t => t.Exercises).FirstOrDefault(t => t.Id == templateId);
        if (template == null) return;

        // Calendar days that planned this workout are removed too.
        // Sessions that were started from such a day keep their sets and notes; they only lose the link.
        var planned = db.PlannedWorkouts.Where(p => p.WorkoutTemplateId == templateId).ToList();
        var plannedIds = planned.Select(p => p.Id).ToList();
        foreach (var session in db.WorkoutSessions.Where(s => s.PlannedWorkoutId != null && plannedIds.Contains(s.PlannedWorkoutId.Value)))
        {
            session.PlannedWorkoutId = null;
        }

        db.PlannedWorkouts.RemoveRange(planned);
        db.WorkoutTemplates.Remove(template); // its exercise list is removed with it
        db.SaveChanges();
    }

    // ===== Calendar =====

    /// <summary>
    /// The workout planned for today in the calendar, if it hasn't been done yet. Null otherwise.
    /// (The calendar page itself comes in build step 6.)
    /// </summary>
    public PlannedWorkout? GetPlannedWorkoutForToday()
    {
        using var db = new AppDbContext();
        var today = DateTime.Today;
        return db.PlannedWorkouts
            .Include(p => p.WorkoutTemplate)                       // the saved workout
            .ThenInclude(t => t!.Exercises.OrderBy(e => e.Order))   // its exercises, in order
            .ThenInclude(e => e.Exercise)
            .Where(p => p.Date == today)
            .Where(p => !db.WorkoutSessions.Any(s => s.PlannedWorkoutId == p.Id)) // not done yet
            .FirstOrDefault();
    }

    // ===== Workout sessions =====

    /// <summary>Saves a finished workout. EF Core also saves its sets because they are in session.Sets.</summary>
    public void SaveSession(WorkoutSession session)
    {
        using var db = new AppDbContext();
        db.WorkoutSessions.Add(session);
        db.SaveChanges();
    }

    /// <summary>The latest finished workouts, newest first, with their sets and exercises.</summary>
    public List<WorkoutSession> GetRecentSessions(int count)
    {
        using var db = new AppDbContext();
        return db.WorkoutSessions
            .Include(s => s.Sets)
            .ThenInclude(set => set.Exercise)
            .OrderByDescending(s => s.StartedAt)
            .Take(count)
            .ToList();
    }
}
