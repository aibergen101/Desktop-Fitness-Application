using System.ComponentModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FitApp.Models;
using FitApp.Services;
using Microsoft.Win32;

namespace FitApp.ViewModels.Pages;

/// <summary>
/// Profile page: everything the user told us during onboarding, all editable.
///
///  1. Photo and name.
///  2. Body parameters (sex, age, height, current and target weight) in the units chosen in Settings.
///  3. Goal, experience, activity level and workout preference.
///  4. A live preview of the BMI and the daily targets. It updates while the user types,
///     using the same NutritionCalculator as the Nutrition page, so the user sees the effect
///     of a change before saving it.
///  5. Change password.
///
/// Saving writes the profile to the database. The other pages calculate their targets from the
/// profile every time they open, so Nutrition, Home and Progress show the new targets straight away.
/// </summary>
public partial class ProfileViewModel : PageViewModel
{
    private readonly ShellViewModel shell;

    /// <summary>The profile as it was when the page opened (or last saved).</summary>
    private UserProfile original;

    private readonly bool useLbs;
    private readonly bool useInches;

    // The numbers exactly as they were first shown. If the user didn't touch a box, we keep the
    // stored value instead of converting the rounded text back (kg → lbs → kg would drift a little).
    private string shownHeight = "", shownWeight = "", shownTarget = "", shownAge = "";

    /// <param name="shell">The main layout. The sidebar shows the user's name, so it is refreshed after saving.</param>
    public ProfileViewModel(ShellViewModel shell) : base("Nav_Profile")
    {
        this.shell = shell;
        original = AppServices.Auth.CurrentUser ?? new UserProfile();

        var settings = AppServices.Settings.Load();
        useLbs = settings.WeightUnit == WeightUnit.Lbs;
        useInches = settings.HeightUnit == HeightUnit.In;

        LoadFromProfile();
    }

    // ==================== Choice lists (the same options as in onboarding) ====================

    public List<ChoiceOption> GoalOptions { get; } =
    [
        ChoiceOption.FromKey(Goal.BuildMuscle, "Goal_BuildMuscle"),
        ChoiceOption.FromKey(Goal.GetStronger, "Goal_GetStronger"),
        ChoiceOption.FromKey(Goal.LoseWeight, "Goal_LoseWeight"),
        ChoiceOption.FromKey(Goal.Recomposition, "Goal_Recomposition"),
        ChoiceOption.FromKey(Goal.MaintainWeight, "Goal_MaintainWeight"),
        ChoiceOption.FromKey(Goal.FixMyDiet, "Goal_FixMyDiet"),
        ChoiceOption.FromKey(Goal.PlanMyMeals, "Goal_PlanMyMeals"),
    ];

    public List<ChoiceOption> ExperienceOptions { get; } =
    [
        ChoiceOption.FromKey(ExperienceLevel.Beginner, "Experience_Beginner"),
        ChoiceOption.FromKey(ExperienceLevel.Intermediate, "Experience_Intermediate"),
        ChoiceOption.FromKey(ExperienceLevel.Advanced, "Experience_Advanced"),
    ];

    public List<ChoiceOption> ActivityOptions { get; } =
    [
        ChoiceOption.FromKey(ActivityLevel.Sedentary, "Activity_Sedentary"),
        ChoiceOption.FromKey(ActivityLevel.Light, "Activity_Light"),
        ChoiceOption.FromKey(ActivityLevel.Moderate, "Activity_Moderate"),
        ChoiceOption.FromKey(ActivityLevel.Active, "Activity_Active"),
        ChoiceOption.FromKey(ActivityLevel.VeryActive, "Activity_VeryActive"),
    ];

    public List<ChoiceOption> WorkoutPreferenceOptions { get; } =
    [
        ChoiceOption.FromKey(false, "Preference_OwnWorkouts"),
        ChoiceOption.FromKey(true, "Preference_GeneratedPlan"),
    ];

    // ==================== The form ====================

    [ObservableProperty] private string name = "";
    [ObservableProperty] private string? photoPath;

    [ObservableProperty] private bool isMale;
    [ObservableProperty] private string ageText = "";
    [ObservableProperty] private string heightText = "";
    [ObservableProperty] private string weightText = "";
    [ObservableProperty] private string targetWeightText = "";

    [ObservableProperty] private Goal selectedGoal;
    [ObservableProperty] private ExperienceLevel selectedExperience;
    [ObservableProperty] private ActivityLevel selectedActivity;
    [ObservableProperty] private bool wantsGeneratedPlan;

    [ObservableProperty] private string errorMessage = "";
    [ObservableProperty] private string successMessage = "";

    /// <summary>"kg" or "lbs" / "cm" or "in", as chosen in Settings.</summary>
    public string WeightUnitText => useLbs ? "lbs" : "kg";
    public string HeightUnitText => useInches ? "in" : "cm";

    /// <summary>Fills the form from the saved profile, converted to the user's units.</summary>
    private void LoadFromProfile()
    {
        Name = original.Name;
        PhotoPath = original.PhotoPath;
        IsMale = original.Sex == Sex.Male;
        SelectedGoal = original.Goal;
        SelectedExperience = original.Experience;
        SelectedActivity = original.ActivityLevel;
        WantsGeneratedPlan = original.WantsGeneratedPlan;

        shownAge = original.Age.ToString();
        shownHeight = FormatNumber(useInches ? UnitConverter.CmToInches(original.HeightCm) : original.HeightCm);
        shownWeight = FormatNumber(useLbs ? UnitConverter.KgToLbs(original.CurrentWeightKg) : original.CurrentWeightKg);
        shownTarget = FormatNumber(useLbs ? UnitConverter.KgToLbs(original.TargetWeightKg) : original.TargetWeightKg);

        AgeText = shownAge;
        HeightText = shownHeight;
        WeightText = shownWeight;
        TargetWeightText = shownTarget;

        UpdatePreview();
    }

    // ==================== Live preview: BMI and daily targets ====================

    [ObservableProperty] private bool hasPreview;
    [ObservableProperty] private string bmiText = "";
    [ObservableProperty] private string bmiCategory = "";
    [ObservableProperty] private string caloriesText = "";
    [ObservableProperty] private string proteinText = "";
    [ObservableProperty] private string fatText = "";
    [ObservableProperty] private string carbsText = "";
    [ObservableProperty] private string waterText = "";

    /// <summary>
    /// Runs after every property change. When one of the inputs that affect the numbers changed,
    /// the preview is calculated again. This is what makes the BMI and targets "update automatically".
    /// </summary>
    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.PropertyName is nameof(IsMale) or nameof(AgeText) or nameof(HeightText) or nameof(WeightText)
            or nameof(TargetWeightText) or nameof(SelectedGoal) or nameof(SelectedActivity))
        {
            UpdatePreview();
        }
    }

    private void UpdatePreview()
    {
        // Half-typed numbers (e.g. an empty box) can't be calculated, so the preview just hides.
        var profile = TryBuildProfile(out _);
        HasPreview = profile != null;
        if (profile == null) return;

        // BMI = weight (kg) / height (m)²
        double heightM = profile.HeightCm / 100;
        double bmi = profile.CurrentWeightKg / (heightM * heightM);
        BmiText = bmi.ToString("0.0");
        BmiCategory = LanguageService.Get(bmi switch
        {
            < 18.5 => "Bmi_Underweight",
            < 25 => "Bmi_Normal",
            < 30 => "Bmi_Overweight",
            _ => "Bmi_Obese"
        });

        var targets = NutritionCalculator.Calculate(profile);
        CaloriesText = string.Format(LanguageService.Get("Nutrition_Kcal"), targets.Calories);
        ProteinText = $"{targets.ProteinGrams:0} g";
        FatText = $"{targets.FatGrams:0} g";
        CarbsText = $"{targets.CarbsGrams:0} g";
        WaterText = $"{targets.WaterMl} ml";
    }

    // ==================== Reading and checking the form ====================

    /// <summary>
    /// Turns the form into a UserProfile (always in kg and cm). Returns null and the language key
    /// of the problem when something is missing or out of range. Uses the same limits as onboarding.
    /// </summary>
    private UserProfile? TryBuildProfile(out string errorKey)
    {
        errorKey = "";

        if (!int.TryParse(AgeText.Trim(), out int age) || age < 13 || age > 100)
        {
            errorKey = "Error_Age";
            return null;
        }

        // Untouched boxes keep the exact stored value; changed ones are converted from the user's unit.
        double heightCm = HeightText.Trim() == shownHeight ? original.HeightCm
            : TryParseNumber(HeightText, out double h) ? (useInches ? UnitConverter.InchesToCm(h) : h) : 0;
        if (heightCm < 100 || heightCm > 250)
        {
            errorKey = "Error_Height";
            return null;
        }

        double weightKg = WeightText.Trim() == shownWeight ? original.CurrentWeightKg
            : TryParseNumber(WeightText, out double w) ? (useLbs ? UnitConverter.LbsToKg(w) : w) : 0;
        double targetKg = TargetWeightText.Trim() == shownTarget ? original.TargetWeightKg
            : TryParseNumber(TargetWeightText, out double t) ? (useLbs ? UnitConverter.LbsToKg(t) : t) : 0;
        if (weightKg < 30 || weightKg > 300 || targetKg < 30 || targetKg > 300)
        {
            errorKey = "Error_Weight";
            return null;
        }

        return new UserProfile
        {
            Name = Name.Trim(),
            PhotoPath = PhotoPath,
            Sex = IsMale ? Sex.Male : Sex.Female,
            // We ask for the age but store a birth date. If the age wasn't changed, keep the real birth date.
            BirthDate = AgeText.Trim() == shownAge ? original.BirthDate : DateTime.Today.AddYears(-age),
            HeightCm = heightCm,
            CurrentWeightKg = weightKg,
            TargetWeightKg = targetKg,
            Goal = SelectedGoal,
            Experience = SelectedExperience,
            ActivityLevel = SelectedActivity,
            WantsGeneratedPlan = WantsGeneratedPlan,
        };
    }

    /// <summary>Accepts both "72.5" and "72,5", whatever the Windows number format is.</summary>
    private static bool TryParseNumber(string text, out double value) =>
        double.TryParse(text.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out value);

    /// <summary>One decimal at most, always with a dot: 72.5, 180, 70.3</summary>
    private static string FormatNumber(double value) => Math.Round(value, 1).ToString("0.#", CultureInfo.InvariantCulture);

    // ==================== Commands ====================

    [RelayCommand]
    private void ChoosePhoto()
    {
        var dialog = new OpenFileDialog { Filter = "Images|*.jpg;*.jpeg;*.png;*.bmp" };
        if (dialog.ShowDialog() == true)
            PhotoPath = dialog.FileName;
    }

    [RelayCommand]
    private void RemovePhoto() => PhotoPath = null;

    [RelayCommand]
    private void Save()
    {
        ErrorMessage = "";
        SuccessMessage = "";

        if (string.IsNullOrWhiteSpace(Name))
        {
            ErrorMessage = LanguageService.Get("Error_Name");
            return;
        }

        var edited = TryBuildProfile(out string errorKey);
        if (edited == null)
        {
            ErrorMessage = LanguageService.Get(errorKey);
            return;
        }

        // Photo: copy a newly chosen file into the app folder, and clean up the old copy.
        string? oldPhoto = original.PhotoPath;
        edited.PhotoPath = ProfileService.CopyPhotoToAppData(PhotoPath);
        if (oldPhoto != edited.PhotoPath)
            ProfileService.DeleteOldPhoto(oldPhoto);

        AppServices.Profile.Save(edited);

        // A changed weight is saved as today's weigh-in, so it also shows on the Progress chart.
        if (WeightText.Trim() != shownWeight)
            AppServices.Progress.LogWeight(edited.CurrentWeightKg);

        // Start again from what is saved now (this also resets the "untouched box" checks).
        original = AppServices.Auth.CurrentUser ?? edited;
        LoadFromProfile();
        shell.RefreshUserName();

        SuccessMessage = LanguageService.Get("Profile_Saved");
    }

    // ==================== Change password ====================

    // PasswordBox can't be data-bound, so the view's code-behind sets these three.
    public string CurrentPassword { get; set; } = "";
    public string NewPassword { get; set; } = "";
    public string ConfirmNewPassword { get; set; } = "";

    [ObservableProperty] private string passwordError = "";
    [ObservableProperty] private string passwordSuccess = "";

    /// <summary>Raised after the password was changed, so the view can empty the three password boxes.</summary>
    public event Action? PasswordChanged;

    [RelayCommand]
    private void ChangePassword()
    {
        PasswordError = "";
        PasswordSuccess = "";

        if (NewPassword.Length < 6)
            PasswordError = LanguageService.Get("Error_PasswordShort");
        else if (NewPassword != ConfirmNewPassword)
            PasswordError = LanguageService.Get("Error_PasswordMismatch");
        else if (!AppServices.Auth.ChangePassword(CurrentPassword, NewPassword))
            PasswordError = LanguageService.Get("Error_CurrentPassword");
        else
        {
            PasswordSuccess = LanguageService.Get("Profile_PasswordChanged");
            PasswordChanged?.Invoke();
        }
    }
}
