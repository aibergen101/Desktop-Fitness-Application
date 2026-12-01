using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FitApp.Models;
using FitApp.Services;

namespace FitApp.ViewModels.Pages;

/// <summary>
/// Calendar page: a month grid with planned and completed workouts.
///
///  1. The month grid: 6 weeks × 7 days, Monday first. Each day shows its planned workout
///     (accent color), a ✓ when a workout was done, or "missed" when a plan was skipped.
///     The arrows move one month back or forward; "Today" jumps back to the current month.
///  2. The day panel: click a day to see it on the right.
///     - Today and later: plan a saved workout (one plan per day), or remove the plan.
///     - Today: start the planned workout straight away (the same as Home's "Start today's workout").
///     - Any day: the workouts that were done, with their notes.
///
/// The grid is built by hand (an ItemsControl with 42 squares) instead of the standard WPF Calendar,
/// because that control is hard to style and can't show text inside the days.
/// </summary>
public partial class CalendarViewModel : PageViewModel
{
    private readonly WorkoutService workouts = AppServices.Workouts;
    private readonly ShellViewModel shell;
    private readonly bool useLbs = AppServices.Settings.Load().WeightUnit == WeightUnit.Lbs;

    /// <param name="shell">The main layout. The Calendar asks it to open the workout session.</param>
    public CalendarViewModel(ShellViewModel shell) : base("Nav_Calendar")
    {
        this.shell = shell;

        // "Mon", "Tue", ... in the app language, starting on Monday.
        // .NET's list starts on Sunday, so Monday is index 1 and Sunday (index 0) comes last.
        var names = AppServices.Language.Culture.DateTimeFormat.AbbreviatedDayNames;
        WeekDayNames = Enumerable.Range(1, 7).Select(i => names[i % 7]).ToList();

        Templates = workouts.GetTemplates();
        SelectedTemplate = Templates.FirstOrDefault();

        ShowMonth(DateTime.Today, DateTime.Today);
    }

    // ==================== 1. Month grid ====================

    /// <summary>The first day of the month that is shown.</summary>
    private DateTime month;

    /// <summary>"December 2026"</summary>
    [ObservableProperty]
    private string monthTitle = "";

    public List<string> WeekDayNames { get; }

    /// <summary>The 42 squares of the grid (6 weeks), including grey days of the months around it.</summary>
    public ObservableCollection<CalendarDay> Days { get; } = new();

    /// <summary>
    /// Builds the grid for the month that contains <paramref name="anyDayInMonth"/>
    /// and selects <paramref name="dayToSelect"/> (or the 1st when that day is not in the grid).
    /// </summary>
    private void ShowMonth(DateTime anyDayInMonth, DateTime dayToSelect)
    {
        month = new DateTime(anyDayInMonth.Year, anyDayInMonth.Month, 1);
        MonthTitle = month.ToString("MMMM yyyy", AppServices.Language.Culture);

        // The grid starts on the Monday on or before the 1st.
        // DayOfWeek counts Sunday = 0 ... Saturday = 6; "+ 6) % 7" turns that into Monday = 0 ... Sunday = 6.
        int daysBefore = ((int)month.DayOfWeek + 6) % 7;
        DateTime gridStart = month.AddDays(-daysBefore);
        DateTime gridEnd = gridStart.AddDays(42);

        // Two database queries for the whole grid, then each day picks its own rows.
        var planned = workouts.GetPlannedWorkouts(gridStart, gridEnd);
        var sessions = workouts.GetSessions(gridStart, gridEnd);

        Days.Clear();
        for (int i = 0; i < 42; i++)
        {
            DateTime date = gridStart.AddDays(i);
            Days.Add(new CalendarDay(
                date,
                isCurrentMonth: date.Month == month.Month,
                planned: planned.FirstOrDefault(p => p.Date.Date == date),
                sessions: sessions.Where(s => s.StartedAt.Date == date).ToList(),
                useLbs));
        }

        SelectDay(Days.FirstOrDefault(d => d.Date == dayToSelect.Date) ?? Days.First(d => d.Date == month));
    }

    [RelayCommand]
    private void PreviousMonth() => ShowMonth(month.AddMonths(-1), month.AddMonths(-1));

    [RelayCommand]
    private void NextMonth() => ShowMonth(month.AddMonths(1), month.AddMonths(1));

    [RelayCommand]
    private void GoToToday() => ShowMonth(DateTime.Today, DateTime.Today);

    // ==================== 2. Day panel ====================

    /// <summary>The day shown in the panel on the right. Its properties drive the whole panel.</summary>
    [ObservableProperty]
    private CalendarDay? selectedDay;

    /// <summary>"Tuesday, 1 December 2026"</summary>
    public string SelectedDateText => SelectedDay?.Date.ToString("dddd, d MMMM yyyy", AppServices.Language.Culture) ?? "";

    /// <summary>Called when a square in the grid is clicked.</summary>
    [RelayCommand]
    private void SelectDay(CalendarDay day)
    {
        // Clicking a grey day of the previous or next month opens that month.
        if (!day.IsCurrentMonth)
        {
            ShowMonth(day.Date, day.Date);
            return;
        }

        if (SelectedDay != null) SelectedDay.IsSelected = false;
        day.IsSelected = true;
        SelectedDay = day;
        PlanError = "";
        OnPropertyChanged(nameof(SelectedDateText));
    }

    /// <summary>The saved workouts the user can plan.</summary>
    public List<WorkoutTemplate> Templates { get; }
    public bool HasTemplates => Templates.Count > 0;
    public bool HasNoTemplates => Templates.Count == 0;

    [ObservableProperty]
    private WorkoutTemplate? selectedTemplate;

    [ObservableProperty]
    private string planError = "";

    /// <summary>Plans the selected saved workout on the selected day (replacing a plan that isn't done yet).</summary>
    [RelayCommand]
    private void PlanWorkout()
    {
        if (SelectedDay == null) return;
        if (SelectedTemplate == null)
        {
            PlanError = LanguageService.Get("Error_PickWorkout");
            return;
        }

        if (!workouts.PlanWorkout(SelectedDay.Date, SelectedTemplate.Id))
        {
            PlanError = LanguageService.Get("Error_CannotPlan");
            return;
        }

        ShowMonth(month, SelectedDay.Date); // reload, so the grid shows the new plan
    }

    [RelayCommand]
    private void RemovePlan()
    {
        if (SelectedDay?.Planned == null) return;
        workouts.RemovePlannedWorkout(SelectedDay.Planned.Id);
        ShowMonth(month, SelectedDay.Date);
    }

    /// <summary>Starts today's planned workout, exactly like the button on the Home page.</summary>
    [RelayCommand]
    private void StartPlanned()
    {
        var day = SelectedDay;
        var template = day?.Planned?.WorkoutTemplate;
        if (day == null || template == null || !day.CanStart) return;

        // Only one workout can run at a time.
        if (shell.ActiveWorkout != null)
        {
            PlanError = LanguageService.Get("Error_WorkoutRunning");
            return;
        }

        shell.StartWorkout(new WorkoutSessionViewModel(
            template.Name, HomeViewModel.ExercisesOf(template), day.Planned!.Id, shell.EndWorkout));
    }
}
