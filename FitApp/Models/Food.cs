namespace FitApp.Models;

/// <summary>A food from the built-in list or added by the user. All values are per 100 g.</summary>
public class Food
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public double KcalPer100g { get; set; }
    public double ProteinPer100g { get; set; }
    public double FatPer100g { get; set; }
    public double CarbsPer100g { get; set; }

    // Optional vitamins and minerals per 100 g
    public double VitaminC { get; set; }   // mg
    public double Iron { get; set; }       // mg
    public double Calcium { get; set; }    // mg
    public double VitaminD { get; set; }   // µg

    /// <summary>True when the user created this food themselves.</summary>
    public bool IsCustom { get; set; }
}
