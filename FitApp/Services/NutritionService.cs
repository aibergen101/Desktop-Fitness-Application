using FitApp.Data;
using FitApp.Models;
using Microsoft.EntityFrameworkCore;

namespace FitApp.Services;

/// <summary>
/// Reads and saves everything the Nutrition page needs: foods, what was eaten, water and meal plans.
/// Each method opens a short-lived database connection, does its work and closes it again.
///
/// Dates: we always store the day only (DateTime.Date, time = 00:00), so "all entries of a day"
/// is a simple equality check.
/// </summary>
public class NutritionService
{
    // ===== Foods =====

    /// <summary>All built-in and custom foods, sorted by name.</summary>
    public List<Food> GetFoods()
    {
        using var db = new AppDbContext();
        return db.Foods.OrderBy(f => f.Name).ToList();
    }

    /// <summary>Saves a food the user created themselves and returns it (with its new Id).</summary>
    public Food AddCustomFood(Food food)
    {
        food.IsCustom = true;
        using var db = new AppDbContext();
        db.Foods.Add(food);
        db.SaveChanges();
        return food;
    }

    // ===== What the user ate =====

    /// <summary>All foods eaten on a day, with the Food loaded so we can read its name and values.</summary>
    public List<FoodEntry> GetEntries(DateTime day)
    {
        using var db = new AppDbContext();
        return db.FoodEntries
            .Include(e => e.Food)          // also load the linked Food row
            .Where(e => e.Date == day.Date)
            .OrderBy(e => e.Id)            // in the order they were added
            .ToList();
    }

    public void AddEntry(DateTime day, MealType meal, int foodId, double grams)
    {
        using var db = new AppDbContext();
        db.FoodEntries.Add(new FoodEntry { Date = day.Date, MealType = meal, FoodId = foodId, Grams = grams });
        db.SaveChanges();
    }

    public void DeleteEntry(int entryId)
    {
        using var db = new AppDbContext();
        var entry = db.FoodEntries.Find(entryId);
        if (entry == null) return;
        db.FoodEntries.Remove(entry);
        db.SaveChanges();
    }

    /// <summary>Total calories eaten on a day. Also handy for the Home and Progress pages later.</summary>
    public double GetCaloriesEaten(DateTime day) =>
        GetEntries(day).Sum(e => NutritionCalculator.ForAmount(e.Food?.KcalPer100g ?? 0, e.Grams));

    // ===== Water =====

    /// <summary>Total millilitres drunk on a day.</summary>
    public int GetWaterMl(DateTime day)
    {
        using var db = new AppDbContext();
        return db.WaterEntries.Where(w => w.Date == day.Date).Sum(w => w.AmountMl);
    }

    public void AddWater(DateTime day, int amountMl)
    {
        using var db = new AppDbContext();
        db.WaterEntries.Add(new WaterEntry { Date = day.Date, AmountMl = amountMl });
        db.SaveChanges();
    }

    /// <summary>Removes the last water entry of the day (an "undo" for a mis-click).</summary>
    public void RemoveLastWater(DateTime day)
    {
        using var db = new AppDbContext();
        var last = db.WaterEntries.Where(w => w.Date == day.Date).OrderByDescending(w => w.Id).FirstOrDefault();
        if (last == null) return;
        db.WaterEntries.Remove(last);
        db.SaveChanges();
    }

    // ===== Meal plans (saved days) =====

    public List<MealPlan> GetMealPlans()
    {
        using var db = new AppDbContext();
        return db.MealPlans.Include(p => p.Items).OrderBy(p => p.Name).ToList();
    }

    /// <summary>Copies every food eaten on the day into a new meal plan with the given name.</summary>
    public void SaveDayAsMealPlan(string name, DateTime day)
    {
        using var db = new AppDbContext();
        var plan = new MealPlan { Name = name };

        foreach (var entry in db.FoodEntries.Where(e => e.Date == day.Date))
        {
            plan.Items.Add(new MealPlanItem { MealType = entry.MealType, FoodId = entry.FoodId, Grams = entry.Grams });
        }

        db.MealPlans.Add(plan); // EF Core also saves the items because they are in plan.Items
        db.SaveChanges();
    }

    /// <summary>Adds every food of the meal plan to the given day, in the same meals.</summary>
    public void ApplyMealPlan(int mealPlanId, DateTime day)
    {
        using var db = new AppDbContext();
        var items = db.MealPlanItems.Where(i => i.MealPlanId == mealPlanId).ToList();

        foreach (var item in items)
        {
            db.FoodEntries.Add(new FoodEntry { Date = day.Date, MealType = item.MealType, FoodId = item.FoodId, Grams = item.Grams });
        }
        db.SaveChanges();
    }

    public void DeleteMealPlan(int mealPlanId)
    {
        using var db = new AppDbContext();
        var plan = db.MealPlans.Include(p => p.Items).FirstOrDefault(p => p.Id == mealPlanId);
        if (plan == null) return;
        db.MealPlans.Remove(plan); // its items are removed with it
        db.SaveChanges();
    }
}
