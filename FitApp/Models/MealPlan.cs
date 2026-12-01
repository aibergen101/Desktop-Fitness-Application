namespace FitApp.Models;

/// <summary>A saved day of meals that can be reused as a template.</summary>
public class MealPlan
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public List<MealPlanItem> Items { get; set; } = new();
}

/// <summary>One food inside a meal plan.</summary>
public class MealPlanItem
{
    public int Id { get; set; }
    public int MealPlanId { get; set; }
    public MealPlan? MealPlan { get; set; }
    public MealType MealType { get; set; }
    public int FoodId { get; set; }
    public Food? Food { get; set; }
    public double Grams { get; set; }
}
