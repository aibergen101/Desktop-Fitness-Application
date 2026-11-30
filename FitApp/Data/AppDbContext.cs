using System.IO;
using FitApp.Models;
using Microsoft.EntityFrameworkCore;

namespace FitApp.Data;

/// <summary>
/// The connection to the local SQLite database. Each DbSet below is one table (14 in total).
/// Usage: create a short-lived context for each piece of work:
///     using var db = new AppDbContext();
/// </summary>
public class AppDbContext : DbContext
{
    /// <summary>%LocalAppData%\FitApp. Holds fitapp.db and the profile photo.</summary>
    public static string DataFolder { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FitApp");

    public static string DatabasePath => Path.Combine(DataFolder, "fitapp.db");

    public DbSet<UserProfile> UserProfiles => Set<UserProfile>();
    public DbSet<AppSettings> AppSettings => Set<AppSettings>();
    public DbSet<Food> Foods => Set<Food>();
    public DbSet<FoodEntry> FoodEntries => Set<FoodEntry>();
    public DbSet<MealPlan> MealPlans => Set<MealPlan>();
    public DbSet<MealPlanItem> MealPlanItems => Set<MealPlanItem>();
    public DbSet<Exercise> Exercises => Set<Exercise>();
    public DbSet<WorkoutTemplate> WorkoutTemplates => Set<WorkoutTemplate>();
    public DbSet<WorkoutTemplateExercise> WorkoutTemplateExercises => Set<WorkoutTemplateExercise>();
    public DbSet<PlannedWorkout> PlannedWorkouts => Set<PlannedWorkout>();
    public DbSet<WorkoutSession> WorkoutSessions => Set<WorkoutSession>();
    public DbSet<WorkoutSet> WorkoutSets => Set<WorkoutSet>();
    public DbSet<WaterEntry> WaterEntries => Set<WaterEntry>();
    public DbSet<WeightEntry> WeightEntries => Set<WeightEntry>();

    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        Directory.CreateDirectory(DataFolder); // make sure the folder exists
        options.UseSqlite($"Data Source={DatabasePath}");
    }

    protected override void OnModelCreating(ModelBuilder model)
    {
        // Most relationships are found automatically from the "...Id" properties.
        // These two are written out because their names don't follow the usual pattern.
        model.Entity<WorkoutTemplateExercise>()
            .HasOne(e => e.Template)
            .WithMany(t => t.Exercises)
            .HasForeignKey(e => e.TemplateId);

        model.Entity<WorkoutSet>()
            .HasOne(s => s.Session)
            .WithMany(s => s.Sets)
            .HasForeignKey(s => s.SessionId);
    }
}
