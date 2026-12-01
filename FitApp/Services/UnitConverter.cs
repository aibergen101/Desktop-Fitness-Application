namespace FitApp.Services;

/// <summary>
/// Converts between metric and imperial units.
/// The database always stores kg and cm; we only convert when showing or reading values on screen.
/// </summary>
public static class UnitConverter
{
    private const double LbsPerKg = 2.20462262;
    private const double CmPerInch = 2.54;

    public static double KgToLbs(double kg) => kg * LbsPerKg;
    public static double LbsToKg(double lbs) => lbs / LbsPerKg;
    public static double CmToInches(double cm) => cm / CmPerInch;
    public static double InchesToCm(double inches) => inches * CmPerInch;
}
