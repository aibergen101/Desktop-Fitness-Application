using System.Globalization;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FitApp.Data;
using FitApp.Models;
using FitApp.Services;
using Microsoft.Win32;

namespace FitApp.ViewModels;

/// <summary>
/// Onboarding for a new user: one question per screen, then registration.
///
/// The steps are numbered 0 to 5. The view shows only the panel whose number equals CurrentStep.
/// "Next" checks the answer on the current step before moving on.
/// </summary>
public partial class OnboardingViewModel : ObservableObject
{
    // The step numbers, so the code reads "StepBody" instead of a magic number 3.
    public const int StepGoal = 0;
    public const int StepExperience = 1;
    public const int StepActivity = 2;
    public const int StepBody = 3;
    public const int StepWorkoutPreference = 4;
    public const int StepRegistration = 5;
    public const int StepCount = 6;

    // ===== Navigation between steps =====

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ProgressText), nameof(NextButtonText))]
    private int currentStep = StepGoal;

    [ObservableProperty]
    private string errorMessage = "";

    /// <summary>"Step 2 of 6"</summary>
    public string ProgressText => string.Format(LanguageService.Get("Onboarding_Progress"), CurrentStep + 1, StepCount);

    /// <summary>The last step says "Create account" instead of "Next".</summary>
    public string NextButtonText => LanguageService.Get(CurrentStep == StepRegistration ? "Onboarding_Finish" : "Common_Next");

    // ===== Step 0-2 and 4: choice questions =====
    // Each question has a list of options and a property that holds the selected value.

    public List<ChoiceOption> GoalOptions { get; } =
    [
        Option(Goal.BuildMuscle, "Goal_BuildMuscle"),
        Option(Goal.GetStronger, "Goal_GetStronger"),
        Option(Goal.LoseWeight, "Goal_LoseWeight"),
        Option(Goal.Recomposition, "Goal_Recomposition"),
        Option(Goal.MaintainWeight, "Goal_MaintainWeight"),
        Option(Goal.FixMyDiet, "Goal_FixMyDiet"),
        Option(Goal.PlanMyMeals, "Goal_PlanMyMeals"),
    ];

    public List<ChoiceOption> ExperienceOptions { get; } =
    [
        Option(ExperienceLevel.Beginner, "Experience_Beginner"),
        Option(ExperienceLevel.Intermediate, "Experience_Intermediate"),
        Option(ExperienceLevel.Advanced, "Experience_Advanced"),
    ];

    public List<ChoiceOption> ActivityOptions { get; } =
    [
        Option(ActivityLevel.Sedentary, "Activity_Sedentary"),
        Option(ActivityLevel.Light, "Activity_Light"),
        Option(ActivityLevel.Moderate, "Activity_Moderate"),
        Option(ActivityLevel.Active, "Activity_Active"),
        Option(ActivityLevel.VeryActive, "Activity_VeryActive"),
    ];

    public List<ChoiceOption> WorkoutPreferenceOptions { get; } =
    [
        Option(false, "Preference_OwnWorkouts"),
        Option(true, "Preference_GeneratedPlan"),
    ];

    // Nullable, so we can tell "not answered yet" apart from the first option.
    [ObservableProperty] private Goal? selectedGoal;
    [ObservableProperty] private ExperienceLevel? selectedExperience;
    [ObservableProperty] private ActivityLevel? selectedActivity;
    [ObservableProperty] private bool? wantsGeneratedPlan;

    // ===== Step 3: body parameters =====
    // Text boxes are bound to strings, then parsed when the user presses Next.

    [ObservableProperty] private bool isMale = true;
    [ObservableProperty] private string ageText = "";
    [ObservableProperty] private string heightText = "";
    [ObservableProperty] private string weightText = "";
    [ObservableProperty] private string targetWeightText = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(WeightUnitLabel))]
    private bool useLbs;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HeightUnitLabel))]
    private bool useInches;

    public string WeightUnitLabel => UseLbs ? "lbs" : "kg";
    public string HeightUnitLabel => UseInches ? "in" : "cm";

    // The parsed values, always in kg / cm (filled in by ValidateBody)
    private int age;
    private double heightCm, weightKg, targetWeightKg;

    // ===== Step 5: registration =====

    [ObservableProperty] private string name = "";
    [ObservableProperty] private string? photoPath;

    // PasswordBox can't be data-bound, so the view's code-behind sets these two.
    public string Password { get; set; } = "";
    public string ConfirmPassword { get; set; } = "";

    // ===== Commands =====

    [RelayCommand]
    private void Next()
    {
        // Check the current step. If something is wrong, the method sets ErrorMessage and we stay here.
        bool valid = CurrentStep switch
        {
            StepGoal => Require(SelectedGoal != null),
            StepExperience => Require(SelectedExperience != null),
            StepActivity => Require(SelectedActivity != null),
            StepBody => ValidateBody(),
            StepWorkoutPreference => Require(WantsGeneratedPlan != null),
            StepRegistration => ValidateRegistration(),
            _ => false
        };
        if (!valid) return;

        ErrorMessage = "";
        if (CurrentStep == StepRegistration)
            CreateAccount();
        else
            CurrentStep++;
    }

    [RelayCommand]
    private void Back()
    {
        ErrorMessage = "";
        if (CurrentStep == StepGoal)
            AppServices.Navigation.NavigateTo(new WelcomeViewModel());
        else
            CurrentStep--;
    }

    /// <summary>Opens a file picker for the optional profile photo.</summary>
    [RelayCommand]
    private void ChoosePhoto()
    {
        var dialog = new OpenFileDialog { Filter = "Images|*.jpg;*.jpeg;*.png;*.bmp" };
        if (dialog.ShowDialog() == true)
            PhotoPath = dialog.FileName;
    }

    // ===== Validation =====

    /// <summary>For the choice questions: an option must be selected.</summary>
    private bool Require(bool answered)
    {
        if (!answered) ErrorMessage = LanguageService.Get("Onboarding_PickOne");
        return answered;
    }

    private bool ValidateBody()
    {
        if (!int.TryParse(AgeText, out age) || age < 13 || age > 100)
            return Fail("Error_Age");

        if (!TryParseNumber(HeightText, out double height))
            return Fail("Error_Height");
        heightCm = UseInches ? UnitConverter.InchesToCm(height) : height;
        if (heightCm < 100 || heightCm > 250)
            return Fail("Error_Height");

        if (!TryParseNumber(WeightText, out double weight) || !TryParseNumber(TargetWeightText, out double target))
            return Fail("Error_Weight");
        weightKg = UseLbs ? UnitConverter.LbsToKg(weight) : weight;
        targetWeightKg = UseLbs ? UnitConverter.LbsToKg(target) : target;
        if (weightKg < 30 || weightKg > 300 || targetWeightKg < 30 || targetWeightKg > 300)
            return Fail("Error_Weight");

        return true;
    }

    private bool ValidateRegistration()
    {
        if (string.IsNullOrWhiteSpace(Name)) return Fail("Error_Name");
        if (Password.Length < 6) return Fail("Error_PasswordShort");
        if (Password != ConfirmPassword) return Fail("Error_PasswordMismatch");
        return true;
    }

    private bool Fail(string errorKey)
    {
        ErrorMessage = LanguageService.Get(errorKey);
        return false;
    }

    /// <summary>Accepts both "72.5" and "72,5", whatever the Windows number format is.</summary>
    private static bool TryParseNumber(string text, out double value) =>
        double.TryParse(text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out value);

    // ===== Finish =====

    private void CreateAccount()
    {
        var user = new UserProfile
        {
            Name = Name.Trim(),
            Sex = IsMale ? Sex.Male : Sex.Female,
            BirthDate = DateTime.Today.AddYears(-age), // we ask for the age; we store a birth date so it stays correct over time
            HeightCm = heightCm,
            CurrentWeightKg = weightKg,
            TargetWeightKg = targetWeightKg,
            Goal = SelectedGoal!.Value,
            Experience = SelectedExperience!.Value,
            ActivityLevel = SelectedActivity!.Value,
            WantsGeneratedPlan = WantsGeneratedPlan!.Value,
            PhotoPath = CopyPhotoToAppData(PhotoPath),
        };

        AppServices.Auth.Register(user, Password);

        // Remember the units the user typed their numbers in.
        var settings = AppServices.Settings.Load();
        settings.WeightUnit = UseLbs ? WeightUnit.Lbs : WeightUnit.Kg;
        settings.HeightUnit = UseInches ? HeightUnit.In : HeightUnit.Cm;
        AppServices.Settings.Save(settings);

        AppServices.Navigation.NavigateTo(new ShellViewModel());
    }

    /// <summary>Copies the chosen photo into %LocalAppData%\FitApp so it still works if the original is moved.</summary>
    private static string? CopyPhotoToAppData(string? sourcePath)
    {
        if (string.IsNullOrEmpty(sourcePath) || !File.Exists(sourcePath))
            return null;

        string destination = Path.Combine(AppDbContext.DataFolder, "profile" + Path.GetExtension(sourcePath));
        File.Copy(sourcePath, destination, overwrite: true);
        return destination;
    }

    /// <summary>Builds an option whose title and description come from the language file ("Key" and "Key_Desc").</summary>
    private static ChoiceOption Option(object value, string key) =>
        new(value, LanguageService.Get(key), LanguageService.Get(key + "_Desc"));
}
