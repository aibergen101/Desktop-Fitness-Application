using FitApp.Models;
using FitApp.Services;

namespace FitApp.ViewModels.Pages;

// Small display classes used by the Nutrition page.
// They only hold values that are ready to show, so the XAML stays simple.

/// <summary>One food the user ate, with the amounts already calculated for the grams eaten.</summary>
public class FoodEntryRow
{
    public FoodEntryRow(FoodEntry entry)
    {
        Id = entry.Id;
        MealType = entry.MealType;
        var food = entry.Food ?? new Food();
        FoodName = food.Name;
        Grams = entry.Grams;
        Kcal = NutritionCalculator.ForAmount(food.KcalPer100g, entry.Grams);
        Protein = NutritionCalculator.ForAmount(food.ProteinPer100g, entry.Grams);
        Fat = NutritionCalculator.ForAmount(food.FatPer100g, entry.Grams);
        Carbs = NutritionCalculator.ForAmount(food.CarbsPer100g, entry.Grams);
    }

    public int Id { get; }
    public MealType MealType { get; }
    public string FoodName { get; }
    public double Grams { get; }
    public double Kcal { get; }
    public double Protein { get; }
    public double Fat { get; }
    public double Carbs { get; }

    /// <summary>"150 g · P 46 g · F 5 g · C 0 g"</summary>
    public string Details => string.Format(LanguageService.Get("Nutrition_EntryDetails"), Grams, Protein, Fat, Carbs);

    /// <summary>"248 kcal"</summary>
    public string KcalText => string.Format(LanguageService.Get("Nutrition_Kcal"), Kcal);
}

/// <summary>One meal (breakfast, lunch, dinner or snacks) with the foods eaten in it.</summary>
public class MealGroup
{
    public MealGroup(MealType mealType, List<FoodEntryRow> items)
    {
        MealType = mealType;
        Items = items;
        Title = LanguageService.Get("Meal_" + mealType); // e.g. "Meal_Breakfast"
    }

    public MealType MealType { get; }
    public string Title { get; }
    public List<FoodEntryRow> Items { get; }

    public bool IsEmpty => Items.Count == 0;
    public string TotalText => string.Format(LanguageService.Get("Nutrition_Kcal"), Items.Sum(i => i.Kcal));
}

/// <summary>One progress bar: eaten so far against the daily target (calories, protein, fat or carbs).</summary>
public class MacroProgress
{
    public MacroProgress(string nameKey, double eaten, double target, string unit)
    {
        Name = LanguageService.Get(nameKey);
        Eaten = eaten;
        Target = target;
        Unit = unit;
    }

    public string Name { get; }
    public double Eaten { get; }
    public double Target { get; }
    public string Unit { get; }

    /// <summary>"1 250 / 2 600 kcal"</summary>
    public string Text => $"{Eaten:0} / {Target:0} {Unit}";

    /// <summary>True when the user went over the target. The bar then turns red.</summary>
    public bool IsOver => Eaten > Target;
}
