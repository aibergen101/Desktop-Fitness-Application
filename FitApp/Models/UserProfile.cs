namespace FitApp.Models;

/// <summary>
/// The single user account on this computer, plus their body parameters.
/// Weight is always stored in kg and height in cm.
/// </summary>
public class UserProfile
{
    public int Id { get; set; }
    public string Name { get; set; } = "";

    // The password is never stored. Only a salted PBKDF2 hash (see AuthService).
    public string PasswordHash { get; set; } = "";
    public string PasswordSalt { get; set; } = "";

    public string? PhotoPath { get; set; }
    public Sex Sex { get; set; }
    public DateTime BirthDate { get; set; }
    public double HeightCm { get; set; }
    public double CurrentWeightKg { get; set; }
    public double TargetWeightKg { get; set; }
    public Goal Goal { get; set; }
    public ExperienceLevel Experience { get; set; }
    public ActivityLevel ActivityLevel { get; set; }

    // "Make a plan for me". The plan generator itself is postponed.
    public bool WantsGeneratedPlan { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    /// <summary>Age in full years, calculated from the birth date.</summary>
    public int Age
    {
        get
        {
            var today = DateTime.Today;
            int age = today.Year - BirthDate.Year;
            if (BirthDate.Date > today.AddYears(-age)) age--; // birthday not reached yet this year
            return age;
        }
    }
}
