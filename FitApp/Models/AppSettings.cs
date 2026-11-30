namespace FitApp.Models;

/// <summary>User preferences. The table always holds exactly one row.</summary>
public class AppSettings
{
    public int Id { get; set; }
    public AppTheme Theme { get; set; } = AppTheme.Dark;
    public WeightUnit WeightUnit { get; set; } = WeightUnit.Kg;
    public HeightUnit HeightUnit { get; set; } = HeightUnit.Cm;
    public AppLanguage Language { get; set; } = AppLanguage.English;
}
