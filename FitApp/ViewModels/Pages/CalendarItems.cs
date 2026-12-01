using CommunityToolkit.Mvvm.ComponentModel;
using FitApp.Models;
using FitApp.Services;

namespace FitApp.ViewModels.Pages;

/// <summary>
/// One square in the Calendar's month grid, and everything the page shows about that day
/// when it is selected: the planned workout (if any) and the workouts that were done.
///
/// A day can be in one of these states:
///  - planned:  a saved workout is planned and not done yet (today or later)
///  - done:     at least one workout was finished on this day
///  - missed:   a workout was planned for a past day but never done
///  - empty:    nothing planned and nothing done
/// </summary>
public partial class CalendarDay : ObservableObject
{
    public CalendarDay(DateTime date, bool isCurrentMonth, PlannedWorkout? planned, List<WorkoutSession> sessions, bool useLbs)
    {
        Date = date;
        IsCurrentMonth = isCurrentMonth;
        Planned = planned;
        Sessions = sessions;
        Workouts = sessions.Select(s => new WorkoutSummaryRow(s, useLbs)).ToList();

        // The plan is done when one of the finished sessions was started from it.
        IsPlanDone = planned != null && sessions.Any(s => s.PlannedWorkoutId == planned.Id);
    }

    public DateTime Date { get; }
    public int DayNumber => Date.Day;

    /// <summary>False for the grey days of the previous and next month that fill the first and last week.</summary>
    public bool IsCurrentMonth { get; }
    public bool IsToday => Date == DateTime.Today;
    public bool IsPast => Date < DateTime.Today;
    public bool IsTodayOrPast => Date <= DateTime.Today;

    /// <summary>The selected day gets an accent border. Set by CalendarViewModel.</summary>
    [ObservableProperty]
    private bool isSelected;

    // ==================== Planned workout ====================

    /// <summary>The workout planned for this day, or null.</summary>
    public PlannedWorkout? Planned { get; }
    public bool HasPlan => Planned != null;
    public bool HasNoPlan => Planned == null;
    public bool IsPlanDone { get; }

    /// <summary>The name of the planned workout, e.g. "Push day".</summary>
    public string PlanName => Planned?.WorkoutTemplate?.Name ?? "";

    /// <summary>"Squat, Bench press, Barbell row"</summary>
    public string PlanExercises => Planned?.WorkoutTemplate == null
        ? ""
        : string.Join(", ", HomeViewModel.ExercisesOf(Planned.WorkoutTemplate).Select(e => e.Name));

    /// <summary>Planned, not done yet, and the day hasn't passed: shown with the accent color.</summary>
    public bool IsUpcoming => HasPlan && !IsPlanDone && !IsPast;

    /// <summary>Planned for a past day but never done.</summary>
    public bool IsMissed => HasPlan && !IsPlanDone && IsPast;

    /// <summary>"Done", "Not done yet" or "Missed", shown under the plan in the day panel.</summary>
    public string PlanStatus => IsPlanDone ? LanguageService.Get("Calendar_StatusDone")
        : IsMissed ? LanguageService.Get("Calendar_StatusMissed")
        : LanguageService.Get("Calendar_StatusUpcoming");

    /// <summary>Only today's plan can be started (like on the Home page).</summary>
    public bool CanStart => IsToday && HasPlan && !IsPlanDone;

    /// <summary>A plan can be removed while it is not done. A done plan stays, because its session points to it.</summary>
    public bool CanRemovePlan => HasPlan && !IsPlanDone;

    /// <summary>Workouts can be planned for today and later days, unless the day's plan is already done.</summary>
    public bool CanPlan => !IsPast && !IsPlanDone;

    // ==================== Completed workouts ====================

    public List<WorkoutSession> Sessions { get; }

    /// <summary>The finished workouts of this day as display rows (time, duration, sets, volume, notes).</summary>
    public List<WorkoutSummaryRow> Workouts { get; }
    public bool HasWorkouts => Sessions.Count > 0;

    /// <summary>The text in the small mark of the grid square: "✓ 1 workout", "✓ 2 workouts".</summary>
    public string DoneText => Sessions.Count == 1
        ? LanguageService.Get("Calendar_OneWorkout")
        : string.Format(LanguageService.Get("Calendar_ManyWorkouts"), Sessions.Count);

    /// <summary>Shown in the day panel when nothing was done on this day.</summary>
    public bool ShowNothingDone => !HasWorkouts;
}
