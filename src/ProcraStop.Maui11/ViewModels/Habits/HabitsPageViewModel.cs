using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ProcraStop.Application.Habits.Commands.TrackHabit;
using ProcraStop.Application.Habits.DTOs;
using ProcraStop.Application.Habits.Queries.GetTodayHabits;
using ProcraStop.Domain.Habits.Enums;
using ProcraStop.Maui11.Navigation;
using System.Collections.ObjectModel;
using System.Globalization;

namespace ProcraStop.Maui11.ViewModels.Habits;

public partial class HabitsPageViewModel : ObservableObject
{
    private static readonly CultureInfo SpanishCulture = CultureInfo.GetCultureInfo("es-ES");
    private readonly GetTodayHabitsHandler _getTodayHabits;
    private readonly TrackHabitHandler _trackHabit;
    private readonly Dictionary<DateTime, HabitDaySummary> _daySummaries = [];
    private readonly SemaphoreSlim _actionGate = new(1, 1);

    public ObservableCollection<HabitListItem> Items { get; } = [];
    public ObservableCollection<HabitCalendarDay> WeekDays { get; } = [];

    [ObservableProperty] public partial bool IsLoading { get; set; }
    [ObservableProperty] public partial bool IsRefreshing { get; set; }
    [ObservableProperty] public partial string? ErrorMessage { get; set; }
    [ObservableProperty] public partial string? ActionErrorMessage { get; set; }
    [ObservableProperty] public partial DateTime SelectedDate { get; set; } = DateTime.Today;
    [ObservableProperty] public partial DateTime VisibleWeekStart { get; set; } = StartOfWeek(DateTime.Today);
    [ObservableProperty] public partial int CompletedCount { get; set; }
    [ObservableProperty] public partial int TotalCount { get; set; }
    [ObservableProperty] public partial int BestStreak { get; set; }
    [ObservableProperty] public partial double CompletionProgress { get; set; }

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);
    public bool HasActionError => !string.IsNullOrWhiteSpace(ActionErrorMessage);
    public bool IsEmpty => !IsLoading && !HasError && Items.Count == 0;
    public bool HasItems => !IsLoading && !HasError && Items.Count > 0;
    public string SelectedDateTitle => SelectedDate.Date == DateTime.Today
        ? "Hábitos de hoy"
        : SelectedDate.ToString("dddd, dd 'de' MMMM", SpanishCulture);
    public string WeekTitle
    {
        get
        {
            var end = VisibleWeekStart.AddDays(6);
            return VisibleWeekStart.Month == end.Month
                ? $"{VisibleWeekStart:dd}–{end:dd} {end.ToString("MMMM", SpanishCulture)}"
                : $"{VisibleWeekStart:dd} {VisibleWeekStart.ToString("MMM", SpanishCulture)} – {end:dd} {end.ToString("MMM", SpanishCulture)}";
        }
    }
    public string ProgressLabel => TotalCount == 0
        ? "Sin hábitos programados"
        : $"{CompletedCount} de {TotalCount} completados";
    public string StreakLabel => BestStreak == 1 ? "1 día" : $"{BestStreak} días";
    public string EmptyTitle => SelectedDate.Date == DateTime.Today
        ? "Tu día está despejado"
        : "Sin hábitos este día";
    public string EmptyMessage => SelectedDate.Date == DateTime.Today
        ? "Crea un hábito pequeño y conviértelo en parte de tu rutina."
        : "No tienes hábitos programados para esta fecha.";

    public HabitsPageViewModel(
        GetTodayHabitsHandler getTodayHabits,
        TrackHabitHandler trackHabit)
    {
        _getTodayHabits = getTodayHabits;
        _trackHabit = trackHabit;
        RebuildWeek();
    }

    [RelayCommand]
    public Task LoadAsync() => LoadCoreAsync(showLoading: true);

    [RelayCommand]
    private Task RefreshAsync() => LoadCoreAsync(showLoading: false);

    [RelayCommand]
    private Task CreateHabitAsync() => ShellNavigation.GoToAsync(Routes.CreateHabit);

    [RelayCommand]
    private Task OpenHabitAsync(HabitListItem? habit) => habit is null
        ? Task.CompletedTask
        : ShellNavigation.GoToAsync(Routes.OpenHabitDetail(habit.Id));

    [RelayCommand]
    private async Task SelectDateAsync(HabitCalendarDay? day)
    {
        if (day is null || day.Date.Date == SelectedDate.Date)
            return;

        SelectedDate = day.Date.Date;
        await LoadCoreAsync(showLoading: true);
    }

    [RelayCommand]
    private async Task PreviousWeekAsync()
    {
        VisibleWeekStart = VisibleWeekStart.AddDays(-7);
        SelectedDate = VisibleWeekStart;
        await LoadCoreAsync(showLoading: true);
    }

    [RelayCommand]
    private async Task NextWeekAsync()
    {
        VisibleWeekStart = VisibleWeekStart.AddDays(7);
        SelectedDate = VisibleWeekStart > DateTime.Today ? DateTime.Today : VisibleWeekStart;
        if (SelectedDate < VisibleWeekStart)
            VisibleWeekStart = StartOfWeek(DateTime.Today);
        await LoadCoreAsync(showLoading: true);
    }

    [RelayCommand]
    private async Task GoTodayAsync()
    {
        SelectedDate = DateTime.Today;
        VisibleWeekStart = StartOfWeek(DateTime.Today);
        await LoadCoreAsync(showLoading: true);
    }

    [RelayCommand]
    private Task ToggleHabitAsync(HabitListItem? habit) => habit is null
        ? Task.CompletedTask
        : SaveValueAsync(habit, habit.IsCompleted ? 0 : habit.TargetValue);

    [RelayCommand]
    private Task IncrementHabitAsync(HabitListItem? habit) => habit is null
        ? Task.CompletedTask
        : SaveValueAsync(habit, habit.CurrentValue + habit.Step);

    [RelayCommand]
    private Task DecrementHabitAsync(HabitListItem? habit) => habit is null
        ? Task.CompletedTask
        : SaveValueAsync(habit, Math.Max(0, habit.CurrentValue - habit.Step));

    private async Task LoadCoreAsync(bool showLoading)
    {
        if (IsLoading || IsRefreshing)
            return;

        if (showLoading)
            IsLoading = true;
        else
            IsRefreshing = true;

        ErrorMessage = null;
        ActionErrorMessage = null;
        NotifyStateChanged();

        try
        {
            var habits = await _getTodayHabits.Handle(new GetTodayHabitsQuery { Date = SelectedDate });
            ReplaceItems(habits);
            CacheSelectedDay();
        }
        catch (Exception exception)
        {
            ErrorMessage = "No pudimos cargar tus hábitos.";
            System.Diagnostics.Trace.WriteLine($"[PS-HABITS] load: {exception}");
        }
        finally
        {
            IsLoading = false;
            IsRefreshing = false;
            NotifyStateChanged();
        }
    }

    private async Task SaveValueAsync(HabitListItem habit, int value)
    {
        if (SelectedDate.Date > DateTime.Today || !await _actionGate.WaitAsync(0))
            return;

        ActionErrorMessage = null;
        try
        {
            await _trackHabit.Handle(new TrackHabitCommand
            {
                HabitId = habit.Id,
                Date = SelectedDate,
                Value = value
            });

            var updated = await _getTodayHabits.HandleOne(habit.Id, SelectedDate);
            if (updated is not null)
            {
                var index = Items.IndexOf(habit);
                if (index >= 0)
                    Items[index] = HabitListItem.From(updated);
                RecalculateSummary();
                CacheSelectedDay();
            }
        }
        catch (Exception exception)
        {
            ActionErrorMessage = "No pudimos registrar el avance. Inténtalo nuevamente.";
            System.Diagnostics.Trace.WriteLine($"[PS-HABITS] track: {exception}");
        }
        finally
        {
            _actionGate.Release();
        }
    }

    private void ReplaceItems(IEnumerable<HabitTodayItemDto> habits)
    {
        Items.Clear();
        foreach (var habit in habits)
            Items.Add(HabitListItem.From(habit));
        RecalculateSummary();
    }

    private void RecalculateSummary()
    {
        TotalCount = Items.Count;
        CompletedCount = Items.Count(item => item.IsCompleted);
        BestStreak = Items.Count == 0 ? 0 : Items.Max(item => item.CurrentStreak);
        CompletionProgress = TotalCount == 0 ? 0 : (double)CompletedCount / TotalCount;
        OnPropertyChanged(nameof(ProgressLabel));
        OnPropertyChanged(nameof(StreakLabel));
    }

    private void CacheSelectedDay()
    {
        _daySummaries[SelectedDate.Date] = new(TotalCount, CompletedCount);
        RebuildWeek();
    }

    private void RebuildWeek()
    {
        WeekDays.Clear();
        for (var index = 0; index < 7; index++)
        {
            var date = VisibleWeekStart.AddDays(index).Date;
            _daySummaries.TryGetValue(date, out var summary);
            WeekDays.Add(new(
                date,
                date.ToString("ddd", SpanishCulture).TrimEnd('.'),
                date.Day.ToString(CultureInfo.InvariantCulture),
                date == SelectedDate.Date,
                date == DateTime.Today,
                date > DateTime.Today,
                summary?.Total ?? 0,
                summary?.Completed ?? 0));
        }
    }

    partial void OnSelectedDateChanged(DateTime value)
    {
        var weekStart = StartOfWeek(value);
        if (weekStart != VisibleWeekStart)
            VisibleWeekStart = weekStart;
        OnPropertyChanged(nameof(SelectedDateTitle));
        OnPropertyChanged(nameof(EmptyTitle));
        OnPropertyChanged(nameof(EmptyMessage));
        RebuildWeek();
    }

    partial void OnVisibleWeekStartChanged(DateTime value)
    {
        OnPropertyChanged(nameof(WeekTitle));
        RebuildWeek();
    }

    partial void OnErrorMessageChanged(string? value) => NotifyStateChanged();
    partial void OnActionErrorMessageChanged(string? value) => OnPropertyChanged(nameof(HasActionError));

    private void NotifyStateChanged()
    {
        OnPropertyChanged(nameof(HasError));
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(HasItems));
    }

    private static DateTime StartOfWeek(DateTime date)
    {
        var offset = ((int)date.DayOfWeek + 6) % 7;
        return date.Date.AddDays(-offset);
    }

    private sealed record HabitDaySummary(int Total, int Completed);
}

public sealed record HabitCalendarDay(
    DateTime Date,
    string DayName,
    string DayNumber,
    bool IsSelected,
    bool IsToday,
    bool IsFuture,
    int Total,
    int Completed)
{
    public bool HasProgress => Completed > 0 && Completed < Total;
    public bool IsComplete => Total > 0 && Completed == Total;
    public string AccessibilityLabel => Total == 0
        ? $"{Date:dd/MM}, sin hábitos registrados"
        : $"{Date:dd/MM}, {Completed} de {Total} hábitos completados";
}

public sealed record HabitListItem(
    Guid Id,
    string Name,
    HabitUnit Unit,
    HabitTrackingType TrackingType,
    int TargetValue,
    int CurrentValue,
    double Progress,
    bool IsCompleted,
    int CurrentStreak,
    string ScheduleText)
{
    public bool IsBinary => TrackingType == HabitTrackingType.Binary;
    public bool IsQuantitative => TrackingType == HabitTrackingType.Quantitative;
    public bool CanDecrease => IsQuantitative && CurrentValue > 0;
    public int Step => Unit == HabitUnit.Minutes ? 5 : 1;
    public string UnitLabel => Unit switch
    {
        HabitUnit.Minutes => "min",
        HabitUnit.Repetitions => "repeticiones",
        HabitUnit.Sessions => "sesiones",
        _ => string.Empty
    };
    public string ProgressLabel => IsBinary
        ? IsCompleted ? "Completado hoy" : "Pendiente"
        : $"{CurrentValue} de {TargetValue} {UnitLabel}";
    public string StreakLabel => CurrentStreak == 1 ? "1 día de racha" : $"{CurrentStreak} días de racha";
    public string AccessibilityLabel => $"{Name}, {ProgressLabel}, {StreakLabel}";

    public static HabitListItem From(HabitTodayItemDto habit) => new(
        habit.Id,
        habit.Name,
        habit.Unit,
        habit.TrackingType,
        habit.TargetValue,
        habit.CurrentValue,
        habit.Progress,
        habit.IsCompleted,
        habit.CurrentStreak,
        habit.ScheduleText);
}
