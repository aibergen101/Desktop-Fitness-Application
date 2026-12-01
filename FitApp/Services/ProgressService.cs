using FitApp.Data;
using FitApp.Models;
using Microsoft.EntityFrameworkCore;

namespace FitApp.Services;

/// <summary>
/// Reads the data the Progress page turns into charts: weigh-ins, finished workouts and calories per day.
/// Like the other services, each method opens a short-lived database connection.
/// </summary>
public class ProgressService
{
    // ===== Weight =====

    /// <summary>Every weigh-in, oldest first (the order the line chart draws them in).</summary>
    public List<WeightEntry> GetWeightEntries()
    {
        using var db = new AppDbContext();
        return db.WeightEntries.OrderBy(w => w.Date).ThenBy(w => w.Id).ToList();
    }

    /// <summary>
    /// Saves today's weight. There is at most one weigh-in per day: logging again on the same day
    /// replaces the earlier value. The profile's current weight is updated too, so the nutrition
    /// targets (which depend on the weight) are recalculated everywhere.
    /// </summary>
    public void LogWeight(double weightKg)
    {
        using var db = new AppDbContext();
        var today = DateTime.Today;

        var entry = db.WeightEntries.FirstOrDefault(w => w.Date == today);
        if (entry == null)
            db.WeightEntries.Add(new WeightEntry { Date = today, WeightKg = weightKg });
        else
            entry.WeightKg = weightKg;

        var user = db.UserProfiles.FirstOrDefault();
        if (user != null) user.CurrentWeightKg = weightKg;
        db.SaveChanges();

        // The logged-in user object in memory is a separate copy, so update it as well.
        if (AppServices.Auth.CurrentUser != null)
            AppServices.Auth.CurrentUser.CurrentWeightKg = weightKg;
    }

    // ===== Workouts =====

    /// <summary>All workouts started on or after the given day, newest first, with their sets and exercises.</summary>
    public List<WorkoutSession> GetSessionsSince(DateTime fromDay)
    {
        using var db = new AppDbContext();
        return db.WorkoutSessions
            .Include(s => s.Sets)
            .ThenInclude(set => set.Exercise)
            .Where(s => s.StartedAt >= fromDay.Date)
            .OrderByDescending(s => s.StartedAt)
            .ToList();
    }

    // ===== Calories =====

    /// <summary>
    /// Calories eaten on each day from fromDay to toDay (both included), oldest first.
    /// Days without any food get 0, so the chart always has one bar per day.
    /// </summary>
    public List<(DateTime Day, double Kcal)> GetDailyCalories(DateTime fromDay, DateTime toDay)
    {
        using var db = new AppDbContext();

        // One query for the whole range, then add up the calories per day in memory.
        var kcalPerDay = db.FoodEntries
            .Include(e => e.Food)
            .Where(e => e.Date >= fromDay.Date && e.Date <= toDay.Date)
            .ToList()
            .GroupBy(e => e.Date.Date)
            .ToDictionary(g => g.Key,
                          g => g.Sum(e => NutritionCalculator.ForAmount(e.Food?.KcalPer100g ?? 0, e.Grams)));

        var result = new List<(DateTime, double)>();
        for (var day = fromDay.Date; day <= toDay.Date; day = day.AddDays(1))
        {
            result.Add((day, kcalPerDay.GetValueOrDefault(day)));
        }
        return result;
    }
}
