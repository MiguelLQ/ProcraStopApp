using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ProcraStop.Application.Notifications;

namespace ProcraStop.Maui11.ViewModels.Notifications;

public partial class NotificationCenterViewModel : ObservableObject
{
    private readonly IReminderDiagnosticsService _diagnostics;
    private readonly SemaphoreSlim _actionGate = new(1, 1);

    public ObservableCollection<NotificationCapabilityRow> Capabilities { get; } = [];
    public ObservableCollection<NotificationHistoryRow> History { get; } = [];

    [ObservableProperty] private bool isLoading;
    [ObservableProperty] private bool isRefreshing;
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private bool isReady;
    [ObservableProperty] private string statusMessage = "Comprobando configuración…";
    [ObservableProperty] private string lastCheckedText = string.Empty;
    [ObservableProperty] private string errorMessage = string.Empty;

    public NotificationCenterViewModel(IReminderDiagnosticsService diagnostics) => _diagnostics = diagnostics;

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);
    public bool HasContent => !IsLoading && !HasError;
    public bool NeedsAccess => !IsReady;
    public bool HasHistory => History.Count > 0;
    public bool IsHistoryEmpty => !IsLoading && History.Count == 0;
    public string StatusTitle => IsReady ? "Recordatorios listos" : "Configuración incompleta";
    public string AccessButtonText => IsBusy ? "Abriendo configuración…" : "Completar configuración";

    [RelayCommand]
    public Task LoadAsync() => LoadCoreAsync(showLoading: true);

    [RelayCommand]
    private Task RefreshAsync() => LoadCoreAsync(showLoading: false);

    [RelayCommand(AllowConcurrentExecutions = false)]
    private async Task RequestAccessAsync()
    {
        if (!await _actionGate.WaitAsync(0)) return;
        try
        {
            IsBusy = true;
            ErrorMessage = string.Empty;
            ApplyStatus(await _diagnostics.RequestRequiredAccessAsync());
        }
        catch (Exception exception)
        {
            ErrorMessage = "No pudimos abrir la configuración de Android.";
            System.Diagnostics.Trace.WriteLine($"[PS-NOTIFICATIONS] access: {exception}");
        }
        finally
        {
            IsBusy = false;
            _actionGate.Release();
            NotifyStateChanged();
        }
    }

    [RelayCommand(AllowConcurrentExecutions = false)]
    private async Task ReconcileAsync()
    {
        if (!await _actionGate.WaitAsync(0)) return;
        try
        {
            IsBusy = true;
            ErrorMessage = string.Empty;
            await _diagnostics.ReconcileAsync();
            await LoadDataAsync();
        }
        catch (Exception exception)
        {
            ErrorMessage = "No pudimos revisar los recordatorios pendientes.";
            System.Diagnostics.Trace.WriteLine($"[PS-NOTIFICATIONS] reconcile: {exception}");
        }
        finally
        {
            IsBusy = false;
            _actionGate.Release();
            NotifyStateChanged();
        }
    }

    private async Task LoadCoreAsync(bool showLoading)
    {
        if (IsLoading || IsRefreshing || IsBusy) return;
        if (showLoading) IsLoading = true; else IsRefreshing = true;
        ErrorMessage = string.Empty;
        NotifyStateChanged();
        try
        {
            await LoadDataAsync();
        }
        catch (Exception exception)
        {
            ErrorMessage = "No pudimos comprobar tus notificaciones.";
            System.Diagnostics.Trace.WriteLine($"[PS-NOTIFICATIONS] load: {exception}");
        }
        finally
        {
            IsLoading = false;
            IsRefreshing = false;
            NotifyStateChanged();
        }
    }

    private async Task LoadDataAsync()
    {
        var statusTask = _diagnostics.GetStatusAsync();
        var historyTask = _diagnostics.GetHistoryAsync(100);
        await Task.WhenAll(statusTask, historyTask);
        ApplyStatus(await statusTask);
        ReplaceHistory(await historyTask);
        LastCheckedText = $"Revisado {DateTime.Now:HH:mm}";
    }

    private void ApplyStatus(ReminderCapabilityStatus status)
    {
        IsReady = status.CanDeliverPrecisely;
        StatusMessage = status.Message;
        Capabilities.Clear();
        Capabilities.Add(new("Notificaciones", "Permite mostrar avisos y alertas.", status.NotificationsGranted));
        Capabilities.Add(new("Alarmas exactas", "Activa recordatorios puntuales aunque la app esté cerrada.", status.ExactAlarmsGranted));
        Capabilities.Add(new("Vencimientos", "Canal de prioridad alta para fechas límite.", status.DueChannelEnabled));
        Capabilities.Add(new("Inicio de tareas", "Canal de prioridad alta para comenzar a tiempo.", status.StartChannelEnabled));
        Capabilities.Add(new("Pantalla de bloqueo", "Muestra el contenido cuando el teléfono está bloqueado.", status.LockScreenContentEnabled));
        OnPropertyChanged(nameof(StatusTitle));
        OnPropertyChanged(nameof(NeedsAccess));
    }

    private void ReplaceHistory(IEnumerable<ReminderHistoryItem> items)
    {
        History.Clear();
        foreach (var item in items)
            History.Add(NotificationHistoryRow.From(item));
        OnPropertyChanged(nameof(HasHistory));
        OnPropertyChanged(nameof(IsHistoryEmpty));
    }

    partial void OnErrorMessageChanged(string value) => NotifyStateChanged();
    partial void OnIsLoadingChanged(bool value)
    {
        NotifyStateChanged();
        OnPropertyChanged(nameof(IsHistoryEmpty));
    }
    partial void OnIsBusyChanged(bool value) => OnPropertyChanged(nameof(AccessButtonText));

    private void NotifyStateChanged()
    {
        OnPropertyChanged(nameof(HasError));
        OnPropertyChanged(nameof(HasContent));
    }
}

public sealed record NotificationCapabilityRow(string Title, string Description, bool IsEnabled)
{
    public string StateText => IsEnabled ? "Activo" : "Requiere atención";
}

public sealed record NotificationHistoryRow(
    string Title,
    string KindText,
    string StatusText,
    string OccurredText,
    string ScheduledText,
    string Details,
    bool HasSchedule,
    bool HasDetails,
    bool IsSuccess,
    bool IsWarning,
    bool IsError)
{
    public static NotificationHistoryRow From(ReminderHistoryItem item)
    {
        var (statusText, success, warning, error) = item.Status switch
        {
            ReminderEventStatus.ScheduledExact => ("Programado exacto", true, false, false),
            ReminderEventStatus.ScheduledInexact => ("Programado aproximado", false, true, false),
            ReminderEventStatus.Delivered => ("Entregado", true, false, false),
            ReminderEventStatus.Cancelled => ("Cancelado", false, false, false),
            ReminderEventStatus.PermissionMissing => ("Falta permiso", false, true, false),
            ReminderEventStatus.Failed => ("Falló", false, false, true),
            _ => ("Reconciliado", true, false, false)
        };
        var kind = item.Kind switch
        {
            "DueReminder" => "Vencimiento",
            "StartReminder" => "Inicio de tarea",
            _ => "Recordatorio"
        };
        var occurred = AsLocal(item.OccurredAtUtc).ToString("dd MMM · HH:mm");
        var scheduled = item.ScheduledForUtc is { } date
            ? $"Programado para {AsLocal(date):dd MMM · HH:mm}"
            : string.Empty;
        var details = item.Details?.Trim() ?? string.Empty;
        return new(item.Title, kind, statusText, occurred, scheduled, details,
            scheduled.Length > 0, details.Length > 0, success, warning, error);
    }

    private static DateTime AsLocal(DateTime utc) =>
        DateTime.SpecifyKind(utc, DateTimeKind.Utc).ToLocalTime();
}
