namespace FitApp.Models;

/// <summary>Water the user drank (for example one +250 ml click).</summary>
public class WaterEntry
{
    public int Id { get; set; }
    public DateTime Date { get; set; }
    public int AmountMl { get; set; }
}

/// <summary>A weigh-in, used for the weight progress chart.</summary>
public class WeightEntry
{
    public int Id { get; set; }
    public DateTime Date { get; set; }
    public double WeightKg { get; set; }
}
