using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FitApp.Models;
using FitApp.Services;
using LiveChartsCore;
using LiveChartsCore.Defaults;
using LiveChartsCore.Measure;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;

namespace FitApp.ViewModels.Pages;

/// <summary>The time range the lower part of the Progress page looks at.</summary>
public enum ProgressPeriod { Week, Month }

/// <summary>
/// Progress page: four views of the user's progress, drawn with LiveCharts2.
///
///  1. Weight chart: date against weight, with the target weight as a dashed line.
///     The user can log today's weight here (one weigh-in per day).
///  2. Muscle focus: a pie chart of which muscle groups got the most sets.
///  3. Workout history: number of workouts, total time, total volume, and the list of workouts.
///  4. Calorie history: calories eaten per day as bars, with the daily target as a dashed line.
///
/// Parts 2 to 4 follow the "Last 7 days / Last 30 days" switch at the top.
///
/// How the charts work: a chart in the View binds to a list of "series" (ISeries[]) here.
/// A series is one set of values plus how to draw them (a line, bars or a pie slice).
/// To update a chart we simply build a new series list and assign it; the chart redraws itself.
/// </summary>
public partial class ProgressViewModel : PageViewModel
{
    private readonly ProgressService service = AppServices.Progress;
    private readonly UserProfile user = AppServices.Auth.CurrentUser ?? new UserProfile();

    /// <summary>True when the user chose lbs in Settings. The database always stores kg.</summary>
    private readonly bool useLbs = AppServices.Settings.Load().WeightUnit == WeightUnit.Lbs;

    public ProgressViewModel() : base("Nav_Progress")
    {
        WeightUnitText = useLbs ? "lbs" : "kg";
        LoadWeight();
        LoadPeriod();
    }

    // Paints shared by all three charts: legend text, tooltip text and tooltip background in the theme colors.
    public SolidColorPaint LegendTextPaint { get; } = ChartStyle.Text();
    public SolidColorPaint TooltipTextPaint { get; } = new(ChartStyle.Theme("TextBrush"));
    public SolidColorPaint TooltipBackgroundPaint { get; } = new(ChartStyle.Theme("SurfaceAltBrush"));

    /// <summary>"kg" or "lbs", shown next to the weight box.</summary>
    public string WeightUnitText { get; }

    /// <summary>Converts kg from the database to the unit the user chose.</summary>
    private double ToDisplay(double kg) => useLbs ? UnitConverter.KgToLbs(kg) : kg;

    // ==================== 1. Weight ====================

    [ObservableProperty] private ISeries[] weightSeries = [];
    [ObservableProperty] private Axis[] weightXAxes = [];
    [ObservableProperty] private Axis[] weightYAxes = [];

    /// <summary>"Now 82.0 kg · target 75.0 kg · 7.0 kg to go"</summary>
    [ObservableProperty] private string weightSummary = "";

    /// <summary>The text box for today's weight.</summary>
    [ObservableProperty] private string newWeightText = "";
    [ObservableProperty] private string weightError = "";

    private void LoadWeight()
    {
        var entries = service.GetWeightEntries();

        // Each weigh-in becomes one point: (date, weight).
        var points = entries.Select(e => new DateTimePoint(e.Date, Math.Round(ToDisplay(e.WeightKg), 1))).ToList();

        // The target weight is a flat dashed line from the first weigh-in to at least a week later,
        // so it is visible even when there is only one point.
        var first = entries.FirstOrDefault()?.Date ?? DateTime.Today;
        var last = entries.LastOrDefault()?.Date ?? DateTime.Today;
        if (last < first.AddDays(7)) last = first.AddDays(7);
        double target = Math.Round(ToDisplay(user.TargetWeightKg), 1);

        WeightSeries =
        [
            new LineSeries<DateTimePoint>
            {
                Name = LanguageService.Get("Progress_Weight"),
                Values = points,
                Stroke = ChartStyle.Accent(),
                Fill = null,                         // just the line, no filled area under it
                GeometrySize = 8,                    // a dot on every weigh-in
                GeometryStroke = ChartStyle.Accent(),
                GeometryFill = new SolidColorPaint(ChartStyle.Theme("SurfaceBrush")),
                LineSmoothness = 0,                  // straight lines between the points
                YToolTipLabelFormatter = p => $"{p.Model?.DateTime.ToString("d MMM", AppServices.Language.Culture)}: {p.Coordinate.PrimaryValue:0.0} {WeightUnitText}"
            },
            new LineSeries<DateTimePoint>
            {
                Name = LanguageService.Get("Progress_TargetWeight"),
                Values = [new DateTimePoint(first, target), new DateTimePoint(last, target)],
                Stroke = ChartStyle.TargetLine(),
                Fill = null,
                GeometrySize = 0,
                YToolTipLabelFormatter = p => $"{p.Coordinate.PrimaryValue:0.0} {WeightUnitText}"
            }
        ];

        // X axis: dates. LiveCharts stores a date as a number (its Ticks), so the labeler turns it back into a date.
        var xAxis = ChartStyle.Axis(value => new DateTime((long)Math.Clamp(value, DateTime.MinValue.Ticks, DateTime.MaxValue.Ticks)).ToString("d MMM", AppServices.Language.Culture), showGrid: false);
        xAxis.UnitWidth = TimeSpan.FromDays(1).Ticks;
        xAxis.MinStep = TimeSpan.FromDays(1).Ticks;
        WeightXAxes = [xAxis];
        WeightYAxes = [ChartStyle.Axis(value => value.ToString("0.#"), showGrid: true)];

        double now = ToDisplay(user.CurrentWeightKg);
        double toGo = Math.Abs(now - target);
        WeightSummary = string.Format(LanguageService.Get("Progress_WeightSummary"), now, target, toGo, WeightUnitText);
    }

    [RelayCommand]
    private void LogWeight()
    {
        WeightError = "";
        if (!double.TryParse(NewWeightText.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double value))
        {
            WeightError = LanguageService.Get("Error_LogWeight");
            return;
        }

        // Always check and save in kg.
        double kg = useLbs ? UnitConverter.LbsToKg(value) : value;
        if (kg < 20 || kg > 400)
        {
            WeightError = LanguageService.Get("Error_LogWeight");
            return;
        }

        service.LogWeight(kg);
        NewWeightText = "";
        LoadWeight();
        LoadPeriod(); // the calorie target depends on the weight, so redraw that chart too
    }

    // ==================== The period switch ====================

    /// <summary>Bound to the "Last 7 days / Last 30 days" toggle. Changing it reloads parts 2 to 4.</summary>
    [ObservableProperty] private ProgressPeriod selectedPeriod = ProgressPeriod.Week;

    partial void OnSelectedPeriodChanged(ProgressPeriod value) => LoadPeriod();

    private int PeriodDays => SelectedPeriod == ProgressPeriod.Week ? 7 : 30;

    /// <summary>Reloads the muscle focus, workout history and calorie history for the chosen period.</summary>
    private void LoadPeriod()
    {
        // "Last 7 days" = today and the 6 days before it.
        var fromDay = DateTime.Today.AddDays(-(PeriodDays - 1));
        var sessions = service.GetSessionsSince(fromDay);

        LoadMuscleFocus(sessions);
        LoadWorkoutHistory(sessions);
        LoadCalories(fromDay);
    }

    // ==================== 2. Muscle focus ====================

    [ObservableProperty] private ISeries[] muscleSeries = [];

    /// <summary>The same numbers as the pie, as a small table: "Chest · 12 sets · 40 %".</summary>
    [ObservableProperty] private List<MuscleShare> muscleShares = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNoMuscleData))]
    private bool hasMuscleData;

    public bool HasNoMuscleData => !HasMuscleData;

    private void LoadMuscleFocus(List<WorkoutSession> sessions)
    {
        // Count the sets per muscle group. Sets of a deleted exercise (Exercise == null) are skipped.
        var setsPerGroup = sessions
            .SelectMany(s => s.Sets)
            .Where(set => set.Exercise != null)
            .GroupBy(set => set.Exercise!.MuscleGroup)
            .ToDictionary(g => g.Key, g => g.Count());

        int total = setsPerGroup.Values.Sum();
        HasMuscleData = total > 0;

        // One pie slice per muscle group that was trained, in the fixed order Chest, Back, Legs, ...
        var trained = Enum.GetValues<MuscleGroup>().Where(setsPerGroup.ContainsKey).ToList();

        MuscleSeries = trained.Select(group => (ISeries)new PieSeries<int>
        {
            Name = ExerciseDetails.GroupName(group),
            Values = [setsPerGroup[group]],
            Fill = new SolidColorPaint(ChartStyle.MuscleColor(group)),
            Stroke = new SolidColorPaint(ChartStyle.Theme("SurfaceBrush")) { StrokeThickness = 2 }, // a thin gap between slices
            InnerRadius = 60,                         // a ring ("donut") is easier to read than a full pie
            ToolTipLabelFormatter = p => $"{p.Coordinate.PrimaryValue} {LanguageService.Get("Progress_Sets")}"
        }).ToArray();

        MuscleShares = trained
            .OrderByDescending(group => setsPerGroup[group])
            .Select(group => new MuscleShare(group, setsPerGroup[group], total))
            .ToList();
    }

    // ==================== 3. Workout history ====================

    [ObservableProperty] private int workoutCount;
    [ObservableProperty] private string totalTimeText = "";
    [ObservableProperty] private string totalVolumeText = "";
    [ObservableProperty] private string averageTimeText = "";
    [ObservableProperty] private List<WorkoutSummaryRow> workouts = new();
    [ObservableProperty] private bool hasNoWorkouts;

    private void LoadWorkoutHistory(List<WorkoutSession> sessions)
    {
        WorkoutCount = sessions.Count;
        HasNoWorkouts = sessions.Count == 0;

        int minutes = sessions.Sum(s => s.DurationMinutes);
        TotalTimeText = FormatMinutes(minutes);
        AverageTimeText = sessions.Count > 0 ? FormatMinutes(minutes / sessions.Count) : "–";

        // Volume = reps × weight, added up over every set (the same measure the Home page uses).
        double volumeKg = sessions.SelectMany(s => s.Sets).Sum(set => set.Reps * set.WeightKg);
        TotalVolumeText = $"{ToDisplay(volumeKg):N0} {WeightUnitText}";

        Workouts = sessions.Select(s => new WorkoutSummaryRow(s, useLbs)).ToList();
    }

    /// <summary>95 → "1 h 35 min", 40 → "40 min".</summary>
    private static string FormatMinutes(int minutes) =>
        minutes >= 60 ? $"{minutes / 60} h {minutes % 60} min" : $"{minutes} min";

    // ==================== 4. Calorie history ====================

    [ObservableProperty] private ISeries[] calorieSeries = [];
    [ObservableProperty] private Axis[] calorieXAxes = [];
    [ObservableProperty] private Axis[] calorieYAxes = [];

    /// <summary>"Average 2 150 kcal per day (days with food logged) · target 2 400 kcal"</summary>
    [ObservableProperty] private string calorieSummary = "";

    private void LoadCalories(DateTime fromDay)
    {
        var days = service.GetDailyCalories(fromDay, DateTime.Today);
        double target = Math.Round(NutritionCalculator.Calculate(user).Calories);

        CalorieSeries =
        [
            // One bar per day. The X value of a bar is its position in the list: 0, 1, 2, ...
            new ColumnSeries<double>
            {
                Name = LanguageService.Get("Progress_Eaten"),
                Values = days.Select(d => Math.Round(d.Kcal)).ToList(),
                Fill = ChartStyle.Accent(),
                Stroke = null,
                MaxBarWidth = 28,
                Padding = 2,
                Rx = 4,                               // rounded bar tops
                Ry = 4,
                YToolTipLabelFormatter = p => $"{p.Coordinate.PrimaryValue:N0} kcal"
            },
            // The daily target: the same value on every day, drawn as a dashed line over the bars.
            new LineSeries<double>
            {
                Name = LanguageService.Get("Progress_CalorieTarget"),
                Values = days.Select(_ => target).ToList(),
                Stroke = ChartStyle.TargetLine(),
                Fill = null,
                GeometrySize = 0,
                LineSmoothness = 0,
                YToolTipLabelFormatter = p => $"{p.Coordinate.PrimaryValue:N0} kcal"
            }
        ];

        // X axis labels: the date under each bar. For 30 days we label every 5th bar so the dates don't overlap.
        int every = days.Count > 7 ? 5 : 1;
        var xAxis = ChartStyle.Axis(value =>
        {
            int i = (int)Math.Round(value);
            if (i < 0 || i >= days.Count) return "";
            // Count from the last bar (today), so today always gets a label.
            return (days.Count - 1 - i) % every == 0 ? days[i].Day.ToString(every == 1 ? "ddd d" : "d MMM", AppServices.Language.Culture) : "";
        }, showGrid: false);
        xAxis.MinStep = 1;
        CalorieXAxes = [xAxis];

        var yAxis = ChartStyle.Axis(value => value.ToString("N0"), showGrid: true);
        yAxis.MinLimit = 0; // bars always start at zero
        CalorieYAxes = [yAxis];

        // The average only counts days where something was logged, so a forgotten day doesn't pull it down.
        var loggedDays = days.Where(d => d.Kcal > 0).ToList();
        CalorieSummary = loggedDays.Count > 0
            ? string.Format(LanguageService.Get("Progress_CalorieSummary"), loggedDays.Average(d => d.Kcal), loggedDays.Count, days.Count, target)
            : string.Format(LanguageService.Get("Progress_NoCalories"), target);
    }
}

/// <summary>One row of the muscle focus table, e.g. "Chest · 12 sets · 40 %".</summary>
public class MuscleShare(MuscleGroup group, int sets, int totalSets)
{
    public string Name { get; } = ExerciseDetails.GroupName(group);
    public string Details { get; } = string.Format(LanguageService.Get("Progress_MuscleDetails"), sets, 100.0 * sets / totalSets);

    /// <summary>The same color as the group's slice in the pie, so the table works as the legend.</summary>
    public System.Windows.Media.Brush Color { get; } = ToBrush(ChartStyle.MuscleColor(group));

    private static System.Windows.Media.Brush ToBrush(SkiaSharp.SKColor c) =>
        new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(c.Alpha, c.Red, c.Green, c.Blue));
}
