using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ProcraStop.Application.Academic.Facade;
using ProcraStop.Application.StudyTechniques.Services;
using ProcraStop.Application.Tasks.Facade;
using ProcraStop.Domain.StudyTechniques.Entities;
using ProcraStop.Domain.StudyTechniques.Enums;

namespace ProcraStop.Maui11.ViewModels.StudyTechniques;

public partial class AcademicHelpDetailViewModel : ObservableObject
{
    private readonly AcademicHelpService _service;
    private readonly ICoursesFacade _courses;
    private readonly ITasksFacade _tasks;
    private Guid _id;

    public ObservableCollection<AcademicHelpTimelineItem> Timeline { get; } = [];

    [ObservableProperty] private bool isLoading;
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private string errorMessage = string.Empty;
    [ObservableProperty] private string topic = string.Empty;
    [ObservableProperty] private string question = string.Empty;
    [ObservableProperty] private string statusText = string.Empty;
    [ObservableProperty] private string channelText = string.Empty;
    [ObservableProperty] private string courseText = "Sin curso";
    [ObservableProperty] private string taskText = "Sin actividad vinculada";
    [ObservableProperty] private string contactText = "Sin contacto específico";
    [ObservableProperty] private bool canCancel;
    [ObservableProperty] private bool canArchive;
    [ObservableProperty] private bool canReopen;
    [ObservableProperty] private string response = string.Empty;
    [ObservableProperty] private string solution = string.Empty;
    [ObservableProperty] private string notes = string.Empty;
    [ObservableProperty] private string resourceUsed = string.Empty;
    [ObservableProperty] private DateTime reminderDate = DateTime.Today.AddDays(1);
    [ObservableProperty] private TimeSpan reminderTime = new(18, 0, 0);
    [ObservableProperty] private string reminderText = "Sin recordatorio";
    [ObservableProperty] private bool canScheduleReminder;
    [ObservableProperty] private string feedback = string.Empty;

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);
    public bool HasContent => !IsLoading && !HasError;

    public AcademicHelpDetailViewModel(AcademicHelpService service, ICoursesFacade courses, ITasksFacade tasks)
    {
        _service = service;
        _courses = courses;
        _tasks = tasks;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("id", out var value))
            Guid.TryParse(value?.ToString(), out _id);
    }

    [RelayCommand]
    public async Task LoadAsync()
    {
        if (IsLoading || _id == Guid.Empty) return;
        IsLoading = true;
        ErrorMessage = string.Empty;
        try
        {
            var request = await _service.GetByIdAsync(_id)
                ?? throw new InvalidOperationException("Consulta no encontrada.");

            Topic = request.Topic;
            Question = request.Question;
            StatusText = StatusName(request.Status);
            ChannelText = ChannelName(request.Channel);
            ContactText = string.IsNullOrWhiteSpace(request.ContactName) ? "Sin contacto específico" : request.ContactName;
            var courseNameTask = ResolveCourseNameAsync(request.CourseId);
            var taskTitleTask = ResolveTaskTitleAsync(request.TaskId);
            await Task.WhenAll(courseNameTask, taskTitleTask);
            CourseText = courseNameTask.Result;
            TaskText = taskTitleTask.Result;
            CanCancel = request.Status is HelpRequestStatus.Planned or HelpRequestStatus.Requested;
            CanArchive = request.Status != HelpRequestStatus.Archived;
            CanReopen = request.Status is HelpRequestStatus.Cancelled or HelpRequestStatus.Archived or HelpRequestStatus.Resolved;
            CanScheduleReminder = request.Status is HelpRequestStatus.Planned or HelpRequestStatus.Requested;
            Response = request.Response ?? string.Empty;
            Solution = request.Solution ?? string.Empty;
            Notes = request.Notes ?? string.Empty;
            ResourceUsed = request.ResourceUsed ?? string.Empty;
            ReminderText = request.ReminderAtUtc.HasValue
                ? $"Programado · {request.ReminderAtUtc.Value.ToLocalTime():dd MMM, HH:mm}"
                : "Sin recordatorio";
            Timeline.Clear();
            foreach (var item in request.History.OrderByDescending(x => x.OccurredAtUtc))
                Timeline.Add(AcademicHelpTimelineItem.From(item));
        }
        catch (Exception ex)
        {
            ErrorMessage = "No pudimos cargar el detalle de la consulta.";
            System.Diagnostics.Trace.WriteLine($"[PS-ACADEMIC-HELP] detail load: {ex}");
        }
        finally { IsLoading = false; }
    }

    private async Task<string> ResolveCourseNameAsync(Guid? courseId)
    {
        if (!courseId.HasValue) return "Sin curso";
        try
        {
            return (await _courses.GetCoursesAsync()).FirstOrDefault(x => x.Id == courseId)?.Name
                ?? "Curso no disponible";
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.WriteLine($"[PS-ACADEMIC-HELP] detail course: {ex}");
            return "Curso no disponible";
        }
    }

    private async Task<string> ResolveTaskTitleAsync(Guid? taskId)
    {
        if (!taskId.HasValue) return "Sin actividad vinculada";
        try
        {
            return (await _tasks.GetTasksAsync(includeArchived: true)).FirstOrDefault(x => x.Id == taskId)?.Title
                ?? "Actividad no disponible";
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.WriteLine($"[PS-ACADEMIC-HELP] detail task: {ex}");
            return "Actividad no disponible";
        }
    }

    [RelayCommand]
    private Task CancelAsync() => ChangeAsync(_service.CancelAsync);

    [RelayCommand]
    private Task ArchiveAsync() => ChangeAsync(_service.ArchiveAsync);

    [RelayCommand]
    private Task ReopenAsync() => ChangeAsync(_service.ReopenAsync);

    [RelayCommand]
    private async Task SaveOutcomeAsync()
    {
        try
        {
            await _service.RecordOutcomeAsync(_id, Response, Solution, Notes, ResourceUsed);
            Feedback = "Resultado guardado.";
            await LoadAsync();
        }
        catch (Exception ex) { Feedback = ex.Message; }
    }

    [RelayCommand]
    private async Task ScheduleReminderAsync()
    {
        try
        {
            await _service.ScheduleReminderAsync(_id, ReminderDate.Date + ReminderTime);
            Feedback = "Recordatorio programado.";
            await LoadAsync();
        }
        catch (Exception ex) { Feedback = ex.Message; }
    }

    [RelayCommand]
    private Task OpenNotificationSettingsAsync() =>
        ProcraStop.Maui11.Navigation.ShellNavigation.GoToAsync(ProcraStop.Maui11.Navigation.Routes.NotificationCenter);

    private async Task ChangeAsync(Func<Guid, CancellationToken, Task> action)
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            await action(_id, default);
            await LoadAsync();
        }
        catch (Exception ex) { ErrorMessage = ex.Message; }
        finally { IsBusy = false; }
    }

    partial void OnErrorMessageChanged(string value)
    {
        OnPropertyChanged(nameof(HasError));
        OnPropertyChanged(nameof(HasContent));
    }

    partial void OnIsLoadingChanged(bool value) => OnPropertyChanged(nameof(HasContent));

    private static string StatusName(HelpRequestStatus status) => status switch
    {
        HelpRequestStatus.Planned => "Por consultar",
        HelpRequestStatus.Requested => "En curso",
        HelpRequestStatus.Resolved => "Resuelta",
        HelpRequestStatus.Cancelled => "Cancelada",
        _ => "Archivada"
    };

    private static string ChannelName(HelpChannel channel) => channel switch
    {
        HelpChannel.CourseMaterial => "Material del curso",
        HelpChannel.Classmate => "Compañero",
        HelpChannel.Teacher => "Docente",
        _ => "Tutoría o apoyo"
    };
}

public sealed record AcademicHelpTimelineItem(string Title, string DateText)
{
    public static AcademicHelpTimelineItem From(AcademicHelpEvent item) => new(
        item.Kind switch
        {
            AcademicHelpEventKind.Created => "Consulta creada",
            AcademicHelpEventKind.Edited => "Datos actualizados",
            AcademicHelpEventKind.Requested => "Consulta realizada",
            AcademicHelpEventKind.Resolved => "Duda resuelta",
            AcademicHelpEventKind.Cancelled => "Consulta cancelada",
            AcademicHelpEventKind.Archived => "Consulta archivada",
            AcademicHelpEventKind.Reopened => "Consulta reabierta",
            AcademicHelpEventKind.ReminderScheduled => "Recordatorio programado",
            _ => "Resultado registrado"
        },
        item.OccurredAtUtc.ToLocalTime().ToString("dd MMM yyyy · HH:mm"));
}
