using FitApp.Models;

namespace FitApp.Services;

/// <summary>
/// The result of the nutrition calculation for one user.
/// Every step is kept (BMR, factor, TDEE, adjustment), so the page can show how the number was reached.
/// </summary>
public record DailyTargets(
    double Bmr,             // kcal the body burns at complete rest
    double ActivityFactor,  // 1.2 to 1.9
    double Tdee,            // BMR × activity factor = kcal burned on a normal day
    double GoalAdjustment,  // e.g. +0.10 for +10 %, -0.20 for -20 %
    double Calories,        // the daily calorie target
    double ProteinGrams,
    double FatGrams,
    double CarbsGrams,
    int WaterMl);

/// <summary>
/// All the nutrition formulas from the specification, in one place.
/// It only does maths: no database, no UI. That makes it easy to explain and to test.
///
///   BMR      = 10·weight + 6.25·height − 5·age + s   (s = +5 male, −161 female)   Mifflin-St Jeor
///   TDEE     = BMR × activity factor
///   Calories = TDEE adjusted for the goal (e.g. +10 % to build muscle)
///   Protein  = 1.8 g/kg (2.2 g/kg when in a calorie deficit)
///   Fat      = 0.9 g/kg
///   Carbs    = whatever calories are left
///   Water    = 35 ml per kg
/// </summary>
public static class NutritionCalculator
{
    // Energy in one gram of each macronutrient
    public const double KcalPerGramProtein = 4;
    public const double KcalPerGramCarbs = 4;
    public const double KcalPerGramFat = 9;

    /// <summary>Calculates every daily target for the user from their profile.</summary>
    public static DailyTargets Calculate(UserProfile user)
    {
        double weight = user.CurrentWeightKg;

        double bmr = CalculateBmr(user.Sex, weight, user.HeightCm, user.Age);
        double factor = GetActivityFactor(user.ActivityLevel);
        double tdee = bmr * factor;

        double adjustment = GetGoalAdjustment(user.Goal, weight, user.TargetWeightKg);
        double calories = tdee * (1 + adjustment);

        // Macros: protein and fat are set per kg of body weight, carbs fill the rest.
        double protein = weight * GetProteinPerKg(adjustment);
        double fat = weight * 0.9; // the middle of the 0.8–1 g/kg range
        double caloriesLeft = calories - protein * KcalPerGramProtein - fat * KcalPerGramFat;
        double carbs = Math.Max(0, caloriesLeft / KcalPerGramCarbs);

        return new DailyTargets(bmr, factor, tdee, adjustment,
            Math.Round(calories), Math.Round(protein), Math.Round(fat), Math.Round(carbs),
            CalculateWaterMl(weight));
    }

    /// <summary>Mifflin-St Jeor basal metabolic rate, in kcal per day.</summary>
    public static double CalculateBmr(Sex sex, double weightKg, double heightCm, int age)
    {
        double s = sex == Sex.Male ? 5 : -161;
        return 10 * weightKg + 6.25 * heightCm - 5 * age + s;
    }

    /// <summary>How much more than the BMR a person burns, based on how active they are.</summary>
    public static double GetActivityFactor(ActivityLevel level) => level switch
    {
        ActivityLevel.Sedentary => 1.2,
        ActivityLevel.Light => 1.375,
        ActivityLevel.Moderate => 1.55,
        ActivityLevel.Active => 1.725,
        ActivityLevel.VeryActive => 1.9,
        _ => 1.2
    };

    /// <summary>
    /// How much to add to or remove from TDEE for the goal, as a fraction (0.10 = +10 %).
    /// </summary>
    public static double GetGoalAdjustment(Goal goal, double currentWeightKg, double targetWeightKg) => goal switch
    {
        Goal.BuildMuscle => 0.10,
        Goal.GetStronger => 0.05,
        Goal.LoseWeight => -0.20,
        Goal.Recomposition => -0.10,
        Goal.MaintainWeight => 0.0,
        // "Fix my diet" and "Plan my meals" don't say which way to go, so we look at the target weight.
        _ => AdjustmentFromTargetWeight(currentWeightKg, targetWeightKg)
    };

    /// <summary>Target below current weight → −15 %, above → +10 %, the same → 0.</summary>
    private static double AdjustmentFromTargetWeight(double currentWeightKg, double targetWeightKg)
    {
        double difference = targetWeightKg - currentWeightKg;

        // Weights typed in lbs are converted to kg, which can leave tiny rounding differences.
        // So anything within half a kilo counts as "the same weight".
        if (Math.Abs(difference) < 0.5)
            return 0.0;

        return difference < 0 ? -0.15 : 0.10;
    }

    /// <summary>
    /// Grams of protein per kg of body weight. In a calorie deficit (fat loss, recomposition)
    /// we use the top of the 1.6–2.2 range to protect muscle; otherwise a value in the middle.
    /// </summary>
    public static double GetProteinPerKg(double goalAdjustment) => goalAdjustment < 0 ? 2.2 : 1.8;

    /// <summary>About 35 ml per kg, rounded to the nearest 50 ml.</summary>
    public static int CalculateWaterMl(double weightKg) => (int)(Math.Round(weightKg * 35 / 50) * 50);

    /// <summary>
    /// Food values are stored per 100 g. This turns a per-100 g value into the value for the amount eaten.
    /// Example: 165 kcal per 100 g, 150 g eaten → 165 × 150 / 100 = 247.5 kcal.
    /// </summary>
    public static double ForAmount(double valuePer100g, double grams) => valuePer100g * grams / 100;
}
