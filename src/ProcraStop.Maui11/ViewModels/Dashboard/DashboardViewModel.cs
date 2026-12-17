using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ProcraStop.Application.Dashboard.Interfaces;
using ProcraStop.Application.Dashboard.Queries;
using ProcraStop.Application.Habits.Commands.TrackHabit;
using ProcraStop.Application.Habits.DTOs;
using ProcraStop.Application.Habits.Queries.GetTodayHabits;
using ProcraStop.Application.Stress.Abstractions;
using ProcraStop.Application.Stress.Commands.RegisterStress;
using ProcraStop.Application.Tasks.DTOs;
using ProcraStop.Application.Tasks.Facade;
using ProcraStop.Core.Decisions.DTOs;
using ProcraStop.Domain.Stress.Enums;
using ProcraStop.Domain.Tasks.Enums;
using ProcraStop.Maui11.Navigation;
using ProcraStop.Application.Motivation.Services;
using ProcraStop.Application.Motivation.DTOs;

namespace ProcraStop.Maui11.ViewModels.Dashboard;

public partial class DashboardViewModel : ObservableObject
{
    private static readonly CultureInfo SpanishCulture = CultureInfo.GetCultureInfo("es-PE");
    private readonly GetDashboardDecisionHandler _dashboard;
    private readonly IDashboardMaintenanceService _maintenance;
    private readonly IDashboardCacheInvalidator _cache;
    private readonly ITasksFacade _tasks;
    private readonly GetTodayHabitsHandler _habits;
    private readonly TrackHabitHandler _trackHabit;
    private readonly RegisterStressHandler _registerStress;
    private readonly IStressRepository _stress;
    private readonly MotivationService? _motivation;
    private readonly SemaphoreSlim _actionGate = new(1, 1);
    private CancellationTokenSource? _loadCancellation;

    public DashboardViewModel(GetDashboardDecisionHandler dashboard, IDashboardMaintenanceService maintenance,
        IDashboardCacheInvalidator cache, ITasksFacade tasks, GetTodayHabitsHandler habits,
        TrackHabitHandler trackHabit, RegisterStressHandler registerStress, IStressRepository stress,
        MotivationService? motivation = null)
    {
        _dashboard = dashboard;
        _maintenance = maintenance;
        _cache = cache;
        _tasks = tasks;
        _habits = habits;
        _trackHabit = trackHabit;
        _registerStress = registerStress;
        _stress = stress;
        _motivation = motivation;
    }

    public ObservableCollection<DashboardHabitItem> PendingHabits { get; } = [];
    [ObservableProperty] private bool isLoading;
    [ObservableProperty] private bool isRefreshing;
    [ObservableProperty] private bool isActionBusy;
    [ObservableProperty] private bool hasContent;
    [ObservableProperty] private string? errorMessage;
    [ObservableProperty] private string actionMessage = string.Empty;
    [ObservableProperty] private string dailyProgressText = "0%";
    [ObservableProperty] private double dailyProgress;
    [ObservableProperty] private string todaySummary = "Preparando tu día…";
    [ObservableProperty] private string nextDueText = "Sin vencimientos cercanos";
    [ObservableProperty] private bool hasStressCheckIn;
    [ObservableProperty] private string stressSummary = "Aún no registras cómo te sientes hoy";
    [ObservableProperty] private DashboardTaskItem? nextTask;
    [ObservableProperty] private string coachMessage = "Mantén el enfoque en tus prioridades.";
    [ObservableProperty] private string coachReason = string.Empty;
    [ObservableProperty] private string coachAction = "Elige una acción pequeña y empieza.";
    [ObservableProperty] private string coachTone = "Lectura inteligente";
    [ObservableProperty] private string systemStateText = "Sin datos";
    [ObservableProperty] private string trendText = "Construyendo tendencia";
    [ObservableProperty] private bool isNewUser;
    [ObservableProperty] private string motivationBalanceText = "0 puntos";
    [ObservableProperty] private string motivationNextText = "Crea una recompensa para empezar";
    [ObservableProperty] private double motivationProgress;

    public string Greeting => DateTime.Now.Hour switch { < 12 => "Buenos días", < 19 => "Buenas tardes", _ => "Buenas noches" };
    public string TodayText => DateTime.Today.ToString("dddd, d 'de' MMMM", SpanishCulture);
    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);
    public bool IsStressCheckInVisible => !HasStressCheckIn;
    public bool HasNextTask => NextTask is not null;
    public bool HasPendingHabits => PendingHabits.Count > 0;

    partial void OnErrorMessageChanged(string? value) => OnPropertyChanged(nameof(HasError));
    partial void OnHasStressCheckInChanged(bool value) => OnPropertyChanged(nameof(IsStressCheckInVisible));
    partial void OnNextTaskChanged(DashboardTaskItem? value) => OnPropertyChanged(nameof(HasNextTask));

    [RelayCommand]
    public Task LoadAsync() => LoadCoreAsync(showLoading: true, invalidate: false);

    [RelayCommand]
    private Task RefreshAsync() => LoadCoreAsync(showLoading: false, invalidate: true);

    public void CancelPendingLoad() => _loadCancellation?.Cancel();

    private async Task LoadCoreAsync(bool showLoading, bool invalidate)
    {
        if (IsLoading || IsRefreshing) return;
        _loadCancellation?.Cancel();
        _loadCancellation?.Dispose();
        _loadCancellation = new CancellationTokenSource();
        var cancellationToken = _loadCancellation.Token;
        if (showLoading) IsLoading = true; else IsRefreshing = true;
        ErrorMessage = null;
        if (invalidate) _cache.Invalidate();

        try
        {
            var decisionTask = _dashboard.Handle(new GetDashboardDecisionQuery(), cancellationToken);
            var tasksTask = _tasks.GetTasksAsync(false, cancellationToken);
            var habitsTask = _habits.Handle(new GetTodayHabitsQuery { Date = DateTime.Today }, cancellationToken);
            var stressTask = _stress.GetRecentAsync(2, cancellationToken);
            Task<MotivationSummaryDto?> motivationTask = _motivation is null
                ? Task.FromResult<MotivationSummaryDto?>(null)
                : GetMotivationAsync(_motivation, cancellationToken);
            await Task.WhenAll(decisionTask, tasksTask, habitsTask, stressTask, motivationTask);

            var decision = await decisionTask;
            var tasks = await tasksTask;
            var habits = await habitsTask;
            ApplyHabits(habits);
            ApplyTasks(tasks, habits);
            ApplyStress(await stressTask);
            ApplyDecision(decision);
            ApplyMotivation(await motivationTask);
            HasContent = true;
            IsNewUser = tasks.Count == 0 && habits.Count == 0;
            _ = RecordStateSafelyAsync(decision, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { }
        catch (Exception exception)
        {
            ErrorMessage = "No pudimos preparar tu resumen inteligente. Inténtalo nuevamente.";
            System.Diagnostics.Trace.WriteLine($"[PS-DASHBOARD] load: {exception}");
        }
        finally { IsLoading = false; IsRefreshing = false; }
    }

    private void ApplyTasks(IReadOnlyList<TaskListItemDto> tasks, IReadOnlyList<HabitTodayItemDto> habits)
    {
        var today = DateTime.Today;
        var scheduledToday = tasks.Where(task => task.DueDate?.ToLocalTime().Date == today || task.PlannedStartDate?.ToLocalTime().Date == today).ToArray();
        var completedTasks = scheduledToday.Count(task => task.Status == TaskItemStatus.Completed);
        var active = tasks.Where(task => task.Status != TaskItemStatus.Completed).ToArray();
        var overdue = active.Count(task => task.IsOverdue);
        NextTask = active.OrderByDescending(task => task.IsOverdue).ThenBy(task => task.DueDate ?? DateTime.MaxValue)
            .ThenByDescending(task => task.Priority).Select(DashboardTaskItem.From).FirstOrDefault();

        TodaySummary = scheduledToday.Length == 0 ? "No tienes actividades programadas para hoy" : $"{completedTasks} de {scheduledToday.Length} actividades completadas";
        NextDueText = overdue > 0 ? overdue == 1 ? "1 actividad necesita atención" : $"{overdue} actividades necesitan atención" : NextTask?.DueText ?? "Sin vencimientos cercanos";
        var completedHabits = habits.Count(habit => habit.IsCompleted);
        var total = scheduledToday.Length + habits.Count;
        DailyProgress = total == 0 ? 0 : (double)(completedTasks + completedHabits) / total;
        DailyProgressText = $"{DailyProgress:P0}";
    }

    private void ApplyHabits(IReadOnlyList<HabitTodayItemDto> habits)
    {
        PendingHabits.Clear();
        foreach (var habit in habits.Where(item => !item.IsCompleted).Take(3)) PendingHabits.Add(DashboardHabitItem.From(habit));
        OnPropertyChanged(nameof(HasPendingHabits));
    }

    private void ApplyStress(IReadOnlyList<ProcraStop.Domain.Stress.Entities.StressRecord> records)
    {
        var manual = records.Where(record => record.Source == StressSource.Manual && record.Timestamp.ToLocalTime().Date == DateTime.Today)
            .OrderByDescending(record => record.Timestamp).FirstOrDefault();
        HasStressCheckIn = manual is not null;
        StressSummary = manual is null ? "Aún no registras cómo te sientes hoy" : $"Hoy te sientes {DescribeStress(manual.Level)}";
    }

    private void ApplyDecision(ProcraStop.Application.Dashboard.Models.DashboardReadModel decision)
    {
        CoachMessage = decision.CoreState?.Message ?? "Mantén el enfoque en tus prioridades.";
        CoachReason = decision.CoreState?.Reason ?? string.Empty;
        CoachAction = decision.CoreState?.SuggestedAction ?? "Elige una acción pequeña y empieza.";
        CoachTone = decision.CoreState?.Type switch { DecisionType.Critical => "Baja el ritmo", DecisionType.Warning => "Atención recomendada", DecisionType.Success => "Ritmo saludable", _ => "Lectura inteligente" };
        SystemStateText = decision.SystemState?.Label switch { "Overloaded" => "Sobrecarga", "Optimal" => "Óptimo", "Stable" => "Estable", "At Risk" => "En observación", _ => "Sin datos" };
        TrendText = decision.Trend?.GlobalTrend switch { "Improving" => "Tu tendencia está mejorando", "Degrading" => "Conviene reducir la carga", "Stable" => "Tu ritmo se mantiene estable", _ => "Construyendo tu tendencia" };
    }

    [RelayCommand(AllowConcurrentExecutions = false)]
    private async Task RegisterStressAsync(StressLevelInput option)
    {
        if (!await _actionGate.WaitAsync(0)) return;
        try
        {
            IsActionBusy = true;
            await _registerStress.Handle(new RegisterStressCommand(option));
            ActionMessage = "Gracias. Registrado.";
            _cache.Invalidate();
            await LoadCoreAsync(showLoading: false, invalidate: false);
        }
        catch (Exception exception) { ActionMessage = "No pudimos registrar tu estado."; System.Diagnostics.Trace.WriteLine($"[PS-DASHBOARD] stress: {exception}"); }
        finally { IsActionBusy = false; _actionGate.Release(); }
    }

    [RelayCommand(AllowConcurrentExecutions = false)]
    private async Task CompleteHabitAsync(DashboardHabitItem? habit)
    {
        if (habit is null || !await _actionGate.WaitAsync(0)) return;
        try
        {
            IsActionBusy = true;
            await _trackHabit.Handle(new TrackHabitCommand { HabitId = habit.Id, Date = DateTime.Today, Value = habit.TargetValue });
            ActionMessage = $"{habit.Name} completado.";
            _cache.Invalidate();
            await LoadCoreAsync(showLoading: false, invalidate: false);
        }
        catch (Exception exception) { ActionMessage = "No pudimos actualizar el hábito."; System.Diagnostics.Trace.WriteLine($"[PS-DASHBOARD] habit: {exception}"); }
        finally { IsActionBusy = false; _actionGate.Release(); }
    }

    [RelayCommand] private Task OpenNextTaskAsync() => NextTask is null ? Task.CompletedTask : ShellNavigation.GoToAsync(Routes.EditTaskEditor(NextTask.Id));
    [RelayCommand] private Task StartFocusAsync() => ShellNavigation.GoToAsync(Routes.Pomodoro);
    [RelayCommand] private Task OpenTasksAsync() => ShellNavigation.GoToAsync($"//{Routes.Tasks}");
    [RelayCommand] private Task OpenHabitsAsync() => ShellNavigation.GoToAsync($"//{Routes.Habits}");
    [RelayCommand] private Task CreateTaskAsync() => ShellNavigation.GoToAsync(Routes.CreateTaskEditor(AcademicActivityType.Task.ToString()));
    [RelayCommand] private Task OpenStudyToolsAsync() => ShellNavigation.GoToAsync(Routes.StudyTools);
    [RelayCommand] private Task OpenAcademicHelpAsync() => ShellNavigation.GoToAsync(Routes.AcademicHelp);
    [RelayCommand] private Task OpenMotivationAsync() => ShellNavigation.GoToAsync(Routes.Motivation);

    private void ApplyMotivation(MotivationSummaryDto? summary)
    {
        if (summary is null) return;
        MotivationBalanceText = $"{summary.Balance} puntos";
        MotivationProgress = summary.NextProgress;
        MotivationNextText = summary.NextReward is null ? "Crea una recompensa para empezar" :
            summary.PointsToNext == 0 ? $"Ya puedes canjear: {summary.NextReward.Name}" :
            $"{summary.PointsToNext} para {summary.NextReward.Name}";
    }

    private static async Task<MotivationSummaryDto?> GetMotivationAsync(MotivationService service, CancellationToken ct) =>
        await service.GetSummaryAsync(ct);

    private async Task RecordStateSafelyAsync(ProcraStop.Application.Dashboard.Models.DashboardReadModel data, CancellationToken ct)
    {
        try { await _maintenance.RecordLatestStateAsync(data, ct); }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { }
        catch (Exception exception) { System.Diagnostics.Trace.WriteLine($"[PS-DASHBOARD] snapshot: {exception}"); }
    }

    private static string DescribeStress(double level) => level switch { < 0.2 => "muy tranquilo", < 0.4 => "tranquilo", < 0.6 => "neutral", < 0.8 => "algo tenso", _ => "saturado" };
}

public sealed record DashboardTaskItem(Guid Id, string Title, string Meta, string DueText, bool IsOverdue)
{
    public static DashboardTaskItem From(TaskListItemDto task)
    {
        var due = task.DueDate?.ToLocalTime();
        var dueText = task.IsOverdue ? "Necesita atención" : due is null ? "Sin fecha" : due.Value.Date == DateTime.Today ? $"Hoy · {due:HH:mm}" : due.Value.ToString("dd MMM · HH:mm", CultureInfo.GetCultureInfo("es-PE"));
        var meta = string.IsNullOrWhiteSpace(task.CourseName) ? task.ActivityType.ToString() : task.CourseName;
        return new(task.Id, task.Title, meta, dueText, task.IsOverdue);
    }
}

public sealed record DashboardHabitItem(Guid Id, string Name, string ProgressText, int TargetValue)
{
    public static DashboardHabitItem From(HabitTodayItemDto habit) => new(habit.Id, habit.Name, $"{habit.CurrentValue} de {habit.TargetValue}", habit.TargetValue);
}
