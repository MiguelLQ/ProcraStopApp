using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ProcraStop.Application.Tasks.DTOs;
using ProcraStop.Application.Tasks.Facade;
using ProcraStop.Domain.Tasks.Enums;
using ProcraStop.Maui11.Navigation;
using ProcraStop.Maui11.ViewModels.Common;
using System.Globalization;

namespace ProcraStop.Maui11.ViewModels.Tasks;

public partial class TasksPageViewModel : ObservableObject
{
    private static readonly CultureInfo SpanishCulture = CultureInfo.GetCultureInfo("es-ES");
    private readonly ITasksFacade _tasks;
    private readonly List<TaskListCard> _allItems = [];
    private readonly Dictionary<DateTime, TaskDaySummary> _daySummaries = [];

    public AddSheetViewModel AddSheet { get; }

    [ObservableProperty] public partial IReadOnlyList<TaskListCard> Items { get; set; } = [];
    [ObservableProperty] public partial bool IsLoading { get; set; }
    [ObservableProperty] public partial bool IsRefreshing { get; set; }
    [ObservableProperty] public partial string? ErrorMessage { get; set; }
    [ObservableProperty] public partial string? ActionErrorMessage { get; set; }
    [ObservableProperty] public partial DateTime SelectedDate { get; set; } = DateTime.Today;
    [ObservableProperty] public partial DateTime VisibleMonth { get; set; } = FirstDayOfMonth(DateTime.Today);
    [ObservableProperty] public partial bool IsCalendarExpanded { get; set; }
    [ObservableProperty] public partial TaskFilterOption SelectedFilter { get; set; } = TaskFilterOption.All;
    [ObservableProperty] public partial IReadOnlyList<TaskCalendarDay> WeekDays { get; set; } = [];
    [ObservableProperty] public partial IReadOnlyList<TaskCalendarDay> MonthDays { get; set; } = [];
    [ObservableProperty] public partial IReadOnlyList<TaskFilterItem> Filters { get; set; } = [];

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);
    public bool HasActionError => !string.IsNullOrWhiteSpace(ActionErrorMessage);
    public bool IsCompactCalendarVisible => !IsCalendarExpanded;
    public bool IsEmpty => !IsLoading && !HasError && Items.Count == 0;
    public bool HasItems => !IsLoading && !HasError && Items.Count > 0;
    public string VisibleMonthTitle => VisibleMonth.ToString("MMMM yyyy", SpanishCulture);
    public string SelectedDateTitle => SelectedDate.Date == DateTime.Today
        ? $"Hoy, {SelectedDate:dd} de {SelectedDate.ToString("MMMM", SpanishCulture)}"
        : SelectedDate.ToString("dddd, dd 'de' MMMM", SpanishCulture);
    public string TaskCountLabel => Items.Count == 1 ? "1 actividad" : $"{Items.Count} actividades";
    public string EmptyTitle => SelectedFilter == TaskFilterOption.Undated
        ? "No hay actividades sin fecha"
        : _allItems.Count == 0 ? "Tu agenda está lista" : "Sin actividades en esta vista";
    public string EmptyMessage => SelectedFilter == TaskFilterOption.Undated
        ? "Las tareas rápidas que no programes aparecerán aquí."
        : _allItems.Count == 0
            ? "Crea una tarea, lectura, examen o entregable para empezar."
            : "Prueba otro día o cambia el filtro.";

    public TasksPageViewModel(AddSheetViewModel addSheet, ITasksFacade tasks)
    {
        AddSheet = addSheet;
        _tasks = tasks;
        RebuildFilters();
        RebuildCalendar();
    }

    [RelayCommand]
    private void OpenAddSheet() => AddSheet.IsOpen = true;

    [RelayCommand]
    public Task LoadAsync() => LoadCoreAsync(showLoading: true);

    [RelayCommand]
    private Task RefreshAsync() => LoadCoreAsync(showLoading: false);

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
        NotifyListStateChanged();

        try
        {
            var tasks = await _tasks.GetTasksAsync();
            _allItems.Clear();
            _allItems.AddRange(tasks.Select(TaskListCard.From));
            RebuildDaySummaries();
            RebuildCalendar();
            ApplyFilter();
        }
        catch (Exception exception)
        {
            ErrorMessage = "No pudimos cargar tus actividades.";
            System.Diagnostics.Trace.WriteLine($"[PS-TASKS] load: {exception}");
        }
        finally
        {
            IsLoading = false;
            IsRefreshing = false;
            NotifyListStateChanged();
        }
    }

    [RelayCommand]
    private Task EditTaskAsync(TaskListCard? task) => task is null
        ? Task.CompletedTask
        : ShellNavigation.GoToAsync(Routes.EditTaskEditor(task.Id));

    [RelayCommand(AllowConcurrentExecutions = false)]
    private async Task CompleteTaskAsync(TaskListCard? task)
    {
        if (task is null || !task.CanQuickComplete)
            return;

        ActionErrorMessage = null;
        try
        {
            await _tasks.CompleteTaskAsync(task.Id);
            var index = _allItems.FindIndex(item => item.Id == task.Id);
            if (index >= 0)
                _allItems[index] = task with { Status = TaskItemStatus.Completed, IsOverdue = false };

            RebuildDaySummaries();
            RebuildCalendar();
            ApplyFilter();
        }
        catch (Exception exception)
        {
            ActionErrorMessage = "No pudimos completar la actividad. Inténtalo nuevamente.";
            System.Diagnostics.Trace.WriteLine($"[PS-TASKS] complete: {exception}");
        }
    }

    [RelayCommand]
    private void SelectFilter(TaskFilterOption filter) => SelectedFilter = filter;

    [RelayCommand]
    private void SelectDate(TaskCalendarDay? day)
    {
        if (day is null)
            return;

        SelectedDate = day.Date.Date;
        var selectedMonth = FirstDayOfMonth(day.Date);
        if (selectedMonth != VisibleMonth)
            VisibleMonth = selectedMonth;
    }

    [RelayCommand]
    private void ToggleCalendar()
    {
        IsCalendarExpanded = !IsCalendarExpanded;
        if (IsCalendarExpanded)
            VisibleMonth = FirstDayOfMonth(SelectedDate);
    }

    [RelayCommand]
    private void PreviousPeriod()
    {
        if (IsCalendarExpanded)
            VisibleMonth = VisibleMonth.AddMonths(-1);
        else
            SelectedDate = SelectedDate.AddDays(-7);
    }

    [RelayCommand]
    private void NextPeriod()
    {
        if (IsCalendarExpanded)
            VisibleMonth = VisibleMonth.AddMonths(1);
        else
            SelectedDate = SelectedDate.AddDays(7);
    }

    [RelayCommand]
    private void GoToday()
    {
        SelectedDate = DateTime.Today;
        VisibleMonth = FirstDayOfMonth(DateTime.Today);
    }

    partial void OnSelectedDateChanged(DateTime value)
    {
        var selectedMonth = FirstDayOfMonth(value);
        if (selectedMonth != VisibleMonth)
            VisibleMonth = selectedMonth;

        OnPropertyChanged(nameof(SelectedDateTitle));
        RebuildCalendar();
        ApplyFilter();
    }

    partial void OnVisibleMonthChanged(DateTime value)
    {
        OnPropertyChanged(nameof(VisibleMonthTitle));
        RebuildCalendar();
    }

    partial void OnSelectedFilterChanged(TaskFilterOption value)
    {
        RebuildFilters();
        ApplyFilter();
    }

    partial void OnIsCalendarExpandedChanged(bool value) =>
        OnPropertyChanged(nameof(IsCompactCalendarVisible));

    partial void OnErrorMessageChanged(string? value) => NotifyListStateChanged();
    partial void OnActionErrorMessageChanged(string? value) => OnPropertyChanged(nameof(HasActionError));

    private void ApplyFilter()
    {
        // Las actividades sin fecha (tarea/lectura rápida) no pertenecen a
        // ningún día del calendario: se muestran siempre como backlog para
        // que lo recién creado nunca quede invisible.
        IEnumerable<TaskListCard> query = SelectedFilter switch
        {
            TaskFilterOption.Overdue => _allItems.Where(item => item.IsOverdue && !item.IsCompleted),
            // "Sin fecha" aísla las actividades rápidas que no están en la agenda.
            TaskFilterOption.Undated => _allItems.Where(item => !item.DueDate.HasValue),
            _ => _allItems.Where(item =>
                !item.DueDate.HasValue ||
                item.DueDate.Value.Date == SelectedDate.Date)
        };

        query = SelectedFilter switch
        {
            TaskFilterOption.Pending => query.Where(item => !item.IsCompleted),
            TaskFilterOption.HighPriority => query.Where(item => item.IsHighPriority && !item.IsCompleted),
            TaskFilterOption.Completed => query.Where(item => item.IsCompleted),
            _ => query
        };

        var ordered = query
            .OrderBy(item => item.IsCompleted)
            .ThenBy(item => item.IsOverdue ? 0 : 1)
            .ThenByDescending(item => item.Priority)
            .ThenBy(item => item.DueDate ?? DateTime.MaxValue)
            .ToArray();

        Items = ordered;
        NotifyListStateChanged();
    }

    private void RebuildFilters()
    {
        Filters =
        [
            new(TaskFilterOption.All, "Todas", SelectedFilter == TaskFilterOption.All),
            new(TaskFilterOption.Undated, "Sin fecha", SelectedFilter == TaskFilterOption.Undated),
            new(TaskFilterOption.Pending, "Pendientes", SelectedFilter == TaskFilterOption.Pending),
            new(TaskFilterOption.HighPriority, "Prioridad alta", SelectedFilter == TaskFilterOption.HighPriority),
            new(TaskFilterOption.Overdue, "Atrasadas", SelectedFilter == TaskFilterOption.Overdue),
            new(TaskFilterOption.Completed, "Completadas", SelectedFilter == TaskFilterOption.Completed)
        ];
    }

    private void RebuildCalendar()
    {
        var weekStart = StartOfWeek(SelectedDate);
        WeekDays = Enumerable.Range(0, 7)
            .Select(index => CreateCalendarDay(weekStart.AddDays(index), _daySummaries, true))
            .ToArray();

        var monthStart = FirstDayOfMonth(VisibleMonth);
        var gridStart = StartOfWeek(monthStart);
        MonthDays = Enumerable.Range(0, 42)
            .Select(index => CreateCalendarDay(gridStart.AddDays(index), _daySummaries, false))
            .ToArray();
    }

    private void RebuildDaySummaries()
    {
        _daySummaries.Clear();
        foreach (var group in _allItems.Where(item => item.DueDate.HasValue)
                     .GroupBy(item => item.DueDate!.Value.Date))
        {
            _daySummaries[group.Key] = new(
                group.Count(),
                group.Any(item => item.IsOverdue && !item.IsCompleted));
        }
    }

    private TaskCalendarDay CreateCalendarDay(
        DateTime date,
        IReadOnlyDictionary<DateTime, TaskDaySummary> summaries,
        bool weekView)
    {
        summaries.TryGetValue(date.Date, out var summary);
        var count = summary?.Count ?? 0;
        var dayName = date.ToString("ddd", SpanishCulture).TrimEnd('.');
        var accessibility = count == 0
            ? $"{date:dd/MM}, sin actividades"
            : $"{date:dd/MM}, {count} {(count == 1 ? "actividad" : "actividades")}";

        return new(
            date.Date,
            dayName,
            date.Day.ToString(CultureInfo.InvariantCulture),
            date.Date == SelectedDate.Date,
            date.Date == DateTime.Today,
            weekView || date.Month == VisibleMonth.Month,
            count,
            summary?.HasOverdue ?? false,
            accessibility);
    }

    private void NotifyListStateChanged()
    {
        OnPropertyChanged(nameof(HasError));
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(HasItems));
        OnPropertyChanged(nameof(TaskCountLabel));
        OnPropertyChanged(nameof(EmptyTitle));
        OnPropertyChanged(nameof(EmptyMessage));
    }

    private static DateTime FirstDayOfMonth(DateTime date) => new(date.Year, date.Month, 1);

    private static DateTime StartOfWeek(DateTime date)
    {
        var offset = ((int)date.DayOfWeek + 6) % 7;
        return date.Date.AddDays(-offset);
    }

    private sealed record TaskDaySummary(int Count, bool HasOverdue);
}

public enum TaskFilterOption
{
    All,
    Undated,
    Pending,
    HighPriority,
    Overdue,
    Completed
}

public sealed record TaskFilterItem(TaskFilterOption Filter, string Title, bool IsSelected);

public sealed record TaskCalendarDay(
    DateTime Date,
    string DayName,
    string DayNumber,
    bool IsSelected,
    bool IsToday,
    bool IsCurrentMonth,
    int TaskCount,
    bool HasOverdue,
    string AccessibilityLabel)
{
    public bool HasTasks => TaskCount > 0;
    public bool HasNormalTasks => HasTasks && !HasOverdue;
    public string CountLabel => TaskCount > 0 ? TaskCount.ToString(CultureInfo.InvariantCulture) : string.Empty;
}

public sealed record TaskListCard(
    Guid Id,
    string Title,
    string TypeLabel,
    string Meta,
    DateTime? DueDate,
    TaskPriority Priority,
    TaskItemStatus Status,
    bool IsOverdue,
    bool HasSubtasks,
    int? EstimatedMinutes,
    IReadOnlyList<TaskTagChip> Tags)
{
    public bool IsCompleted => Status == TaskItemStatus.Completed;
    public bool IsHighPriority => Priority == TaskPriority.High;
    public bool IsMediumPriority => Priority == TaskPriority.Medium;
    public bool CanQuickComplete => !IsCompleted && !HasSubtasks;
    public bool HasTags => Tags.Count > 0;
    public IReadOnlyList<TaskTagChip> TagPreview => Tags.Take(3).ToArray();
    public string TimelineTimeText => DueDate?.ToString("HH:mm") ?? "S/F";
    public string TimelinePeriodText => DueDate.HasValue ? DueDate.Value.ToString("dd MMM") : "sin fecha";
    public string EstimateLabel => EstimatedMinutes.HasValue ? $"{EstimatedMinutes} min" : TypeLabel;
    public string StatusLabel => Status switch
    {
        TaskItemStatus.Completed => "Completada",
        TaskItemStatus.InProgress => "En progreso",
        _ => "Pendiente"
    };
    public string PriorityLabel => Priority switch
    {
        TaskPriority.High => "Alta",
        TaskPriority.Medium => "Media",
        _ => "Baja"
    };
    public string DueLabel => DueDate switch
    {
        null => "Sin fecha",
        _ when IsOverdue && !IsCompleted => $"Atrasada · {DueDate:dd MMM}",
        _ => DueDate.Value.ToString("HH:mm")
    };
    public string AccessibilityLabel => $"{Title}, {Meta}, {DueLabel}, prioridad {PriorityLabel}";

    public static TaskListCard From(TaskListItemDto task)
    {
        var type = task.ActivityType switch
        {
            AcademicActivityType.Reading => "Lectura",
            AcademicActivityType.Exam => "Examen",
            AcademicActivityType.Deliverable => "Entregable",
            _ => "Tarea"
        };
        var meta = string.IsNullOrWhiteSpace(task.CourseName) ? type : $"{type} · {task.CourseName}";
        return new(
            task.Id,
            task.Title,
            type,
            meta,
            task.DueDate,
            task.Priority,
            task.Status,
            task.IsOverdue,
            task.HasSubtasks,
            task.EstimatedMinutes,
            task.Tags.Select(x => new TaskTagChip(x)).ToArray());
    }
}

public sealed record TaskTagChip(string Name);
