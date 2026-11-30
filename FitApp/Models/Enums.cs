namespace FitApp.Models;

// All the fixed choices used in the app.
// EF Core stores enums in the database as whole numbers.

public enum Sex { Male, Female }

public enum Goal
{
    BuildMuscle,
    GetStronger,
    LoseWeight,
    Recomposition,   // lose fat and gain muscle at the same time
    MaintainWeight,
    FixMyDiet,
    PlanMyMeals
}

public enum ExperienceLevel
{
    Beginner,        // under 6 months
    Intermediate,    // 6 months to 2 years
    Advanced         // 2+ years
}

public enum ActivityLevel { Sedentary, Light, Moderate, Active, VeryActive }

public enum MealType { Breakfast, Lunch, Dinner, Snack }

public enum MuscleGroup { Chest, Back, Legs, Shoulders, Arms, Core }

public enum AppTheme { Dark, Light, Performance }

public enum WeightUnit { Kg, Lbs }

public enum HeightUnit { Cm, In }

public enum AppLanguage { English, Arabic, Turkish, French }
