namespace FitApp.Models;

/// <summary>One food the user ate on a given day, in a given meal.</summary>
public class FoodEntry
{
    public int Id { get; set; }
    public DateTime Date { get; set; }
    public MealType MealType { get; set; }
    public int FoodId { get; set; }
    public Food? Food { get; set; }
    public double Grams { get; set; }
}
