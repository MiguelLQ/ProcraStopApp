using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ProcraStop.Application.StudyTechniques.DTOs;
using ProcraStop.Application.StudyTechniques.Services;
using ProcraStop.Domain.StudyTechniques.Entities;
using ProcraStop.Domain.StudyTechniques.Enums;
using ProcraStop.Application.Academic.Facade;
using ProcraStop.Application.Tasks.Facade;
using ProcraStop.Maui11.Navigation;

namespace ProcraStop.Maui11.ViewModels.StudyTechniques;

public partial class AcademicHelpPageViewModel : ObservableObject
{
    private readonly AcademicHelpService _service;
    private readonly ICoursesFacade _courses;
    private readonly ITasksFacade _tasks;
    private readonly SemaphoreSlim _actionGate = new(1, 1);
    private IReadOnlyList<HelpRequestCard> _allRequests = [];
    private string _filter = "active";
    private Guid? _editingId;
    private Guid? _requestedCourseId;
    private Guid? _requestedTaskId;
    private bool _openRequestedContext;
    private bool _coursesLoaded;
    private bool _tasksLoaded;

    public AcademicHelpPageViewModel(AcademicHelpService service, ICoursesFacade courses, ITasksFacade tasks)
    {
        _service = service;
        _courses = courses;
        _tasks = tasks;
        SelectedChannel = Channels[0];
    }

    public ObservableCollection<HelpRequestCard> Requests { get; } = [];
    public ObservableCollection<HelpCourseOption> Courses { get; } = [];
    public ObservableCollection<HelpTaskOption> Tasks { get; } = [];
    public IReadOnlyList<HelpChannelOption> Channels { get; } =
    [
        new(HelpChannel.CourseMaterial, "Material del curso"),
        new(HelpChannel.Classmate, "Compañero"),
        new(HelpChannel.Teacher, "Docente"),
        new(HelpChannel.AcademicSupport, "Tutoría o apoyo")
    ];

    [ObservableProperty] private bool isLoading;
    [ObservableProperty] private bool isRefreshing;
    [ObservableProperty] private bool isFormOpen;
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private string errorMessage = string.Empty;
    [ObservableProperty] private string feedback = string.Empty;
    [ObservableProperty] private string topic = string.Empty;
    [ObservableProperty] private string question = string.Empty;
    [ObservableProperty] private string contactName = string.Empty;
    [ObservableProperty] private HelpChannelOption selectedChannel = null!;
    [ObservableProperty] private int plannedCount;
    [ObservableProperty] private int requestedCount;
    [ObservableProperty] private int resolvedCount;
    [ObservableProperty] private string requestTimeText = "Sin datos aún";
    [ObservableProperty] private string resolveTimeText = "Sin datos aún";
    [ObservableProperty] private bool hasPendingFollowUp;
    [ObservableProperty] private string followUpText = string.Empty;
    [ObservableProperty] private bool isActiveFilter = true;
    [ObservableProperty] private bool isPlannedFilter;
    [ObservableProperty] private bool isRequestedFilter;
    [ObservableProperty] private bool isResolvedFilter;
    [ObservableProperty] private bool isClosedFilter;
    [ObservableProperty] private HelpCourseOption? selectedCourse;
    [ObservableProperty] private HelpTaskOption? selectedTask;
    [ObservableProperty] private string searchText = string.Empty;
    [ObservableProperty] private HelpCourseOption? filterCourse;
    [ObservableProperty] private bool useDateFilter;
    [ObservableProperty] private DateTime fromDate = DateTime.Today.AddMonths(-1);
    [ObservableProperty] private DateTime toDate = DateTime.Today;

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);
    public bool NeedsContactName => SelectedChannel?.Value != HelpChannel.CourseMaterial;
    public bool IsEditing => _editingId.HasValue;
    public string FormTitle => IsEditing ? "Editar consulta" : "Preparar consulta";
    public string SaveButtonText => IsEditing ? "Guardar cambios" : "Preparar consulta";

    partial void OnErrorMessageChanged(string value) => OnPropertyChanged(nameof(HasError));
    partial void OnSelectedChannelChanged(HelpChannelOption value) => OnPropertyChanged(nameof(NeedsContactName));
    partial void OnSearchTextChanged(string value) => ApplyFilter();
    partial void OnFilterCourseChanged(HelpCourseOption? value) => ApplyFilter();
    partial void OnUseDateFilterChanged(bool value) => ApplyFilter();
    partial void OnFromDateChanged(DateTime value) => ApplyFilter();
    partial void OnToDateChanged(DateTime value) => ApplyFilter();

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("courseId", out var course) && Guid.TryParse(course?.ToString(), out var courseId)) _requestedCourseId = courseId;
        if (query.TryGetValue("taskId", out var task) && Guid.TryParse(task?.ToString(), out var taskId)) _requestedTaskId = taskId;
        _openRequestedContext = _requestedCourseId.HasValue || _requestedTaskId.HasValue;
    }

    [RelayCommand]
    public async Task LoadAsync()
    {
        if (IsLoading) return;
        try
        {
            IsLoading = true;
            await LoadCoreAsync();
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        if (IsRefreshing) return;
        try
        {
            IsRefreshing = true;
            await LoadCoreAsync();
        }
        finally
        {
            IsRefreshing = false;
        }
    }

    private async Task LoadCoreAsync()
    {
        try
        {
            ErrorMessage = string.Empty;
            await EnsureCatalogsAsync();
            if (_openRequestedContext)
            {
                SelectedCourse = Courses.FirstOrDefault(x => x.Id == _requestedCourseId) ?? Courses.FirstOrDefault();
                SelectedTask = Tasks.FirstOrDefault(x => x.Id == _requestedTaskId) ?? Tasks.FirstOrDefault();
                SelectedChannel ??= Channels[0];
                IsFormOpen = true;
                _openRequestedContext = false;
            }
            var now = DateTime.UtcNow;
            var domainRequests = await _service.GetRecentAsync();
            _allRequests = domainRequests.Select(request => HelpRequestCard.FromDomain(
                request, now,
                Courses.FirstOrDefault(x => x.Id == request.CourseId)?.Name,
                Tasks.FirstOrDefault(x => x.Id == request.TaskId)?.Title)).ToArray();
            ApplyMetrics(AcademicHelpMetricsService.Build(domainRequests, now));
            ApplyFilter();
        }
        catch (Exception ex)
        {
            ErrorMessage = "No pudimos cargar tus consultas. Inténtalo nuevamente.";
            System.Diagnostics.Trace.WriteLine($"[PS-ACADEMIC-HELP] load: {ex}");
        }
    }

    [RelayCommand]
    private void OpenForm()
    {
        _editingId = null;
        Topic = Question = ContactName = string.Empty;
        SelectedCourse = Courses.FirstOrDefault();
        SelectedTask = Tasks.FirstOrDefault();
        Feedback = string.Empty;
        SelectedChannel ??= Channels[0];
        IsFormOpen = true;
        NotifyFormMode();
    }

    [RelayCommand]
    private void CloseForm() => IsFormOpen = false;

    [RelayCommand]
    private async Task PlanAsync()
    {
        if (!await _actionGate.WaitAsync(0)) return;
        try
        {
            IsBusy = true;
            Feedback = string.Empty;
            SelectedChannel ??= Channels[0];
            if (_editingId.HasValue)
                await _service.UpdateAsync(_editingId.Value, SelectedTask?.Id, SelectedCourse?.Id,
                    Topic, Question, SelectedChannel.Value, NeedsContactName ? ContactName : null);
            else
                await _service.PlanAsync(SelectedTask?.Id, SelectedCourse?.Id, Topic, Question,
                    SelectedChannel.Value, NeedsContactName ? ContactName : null);
            Topic = Question = ContactName = string.Empty;
            IsFormOpen = false;
            await LoadCoreAsync();
            Feedback = _editingId.HasValue ? "Consulta actualizada." : "Consulta preparada. Registra cuando la realices.";
            _editingId = null;
        }
        catch (ArgumentException ex) { Feedback = ex.Message; }
        catch (InvalidOperationException ex) { Feedback = ex.Message; }
        catch (Exception ex)
        {
            Feedback = "No pudimos guardar la consulta. Inténtalo nuevamente.";
            System.Diagnostics.Trace.WriteLine($"[PS-ACADEMIC-HELP] save: {ex}");
        }
        finally { IsBusy = false; _actionGate.Release(); }
    }

    [RelayCommand]
    private async Task MarkRequestedAsync(HelpRequestCard item)
        => await ChangeStatusAsync(item, _service.MarkRequestedAsync, "Consulta realizada registrada.");

    [RelayCommand]
    private async Task ResolveAsync(HelpRequestCard item)
        => await ChangeStatusAsync(item, _service.MarkResolvedAsync, "Duda marcada como resuelta.");

    [RelayCommand]
    private async Task EditAsync(HelpRequestCard item)
    {
        try
        {
            var request = await _service.GetByIdAsync(item.Id);
            if (request is null) return;
            _editingId = request.Id;
            Topic = request.Topic;
            Question = request.Question;
            ContactName = request.ContactName ?? string.Empty;
            SelectedChannel = Channels.First(x => x.Value == request.Channel);
            SelectedCourse = Courses.FirstOrDefault(x => x.Id == request.CourseId) ?? Courses.FirstOrDefault();
            SelectedTask = Tasks.FirstOrDefault(x => x.Id == request.TaskId) ?? Tasks.FirstOrDefault();
            IsFormOpen = true;
            NotifyFormMode();
        }
        catch (Exception ex)
        {
            Feedback = "No pudimos abrir la consulta para editarla.";
            System.Diagnostics.Trace.WriteLine($"[PS-ACADEMIC-HELP] edit: {ex}");
        }
    }

    [RelayCommand]
    private Task OpenDetailAsync(HelpRequestCard item) =>
        ShellNavigation.GoToAsync(Routes.OpenAcademicHelpDetail(item.Id));

    [RelayCommand]
    private Task CancelAsync(HelpRequestCard item) =>
        ChangeStatusAsync(item, _service.CancelAsync, "Consulta cancelada.");

    [RelayCommand]
    private Task ArchiveAsync(HelpRequestCard item) =>
        ChangeStatusAsync(item, _service.ArchiveAsync, "Consulta archivada.");

    [RelayCommand]
    private Task ReopenAsync(HelpRequestCard item) =>
        ChangeStatusAsync(item, _service.ReopenAsync, "Consulta reabierta.");

    private async Task ChangeStatusAsync(HelpRequestCard item, Func<Guid, CancellationToken, Task> action, string message)
    {
        if (!await _actionGate.WaitAsync(0)) return;
        try
        {
            IsBusy = true;
            await action(item.Id, default);
            await LoadCoreAsync();
            Feedback = message;
        }
        catch (InvalidOperationException ex) { Feedback = ex.Message; }
        catch (Exception ex)
        {
            Feedback = "No pudimos actualizar la consulta. Inténtalo nuevamente.";
            System.Diagnostics.Trace.WriteLine($"[PS-ACADEMIC-HELP] status: {ex}");
        }
        finally { IsBusy = false; _actionGate.Release(); }
    }

    [RelayCommand]
    private void SelectFilter(string filter)
    {
        _filter = filter;
        IsActiveFilter = filter == "active";
        IsPlannedFilter = filter == "planned";
        IsRequestedFilter = filter == "requested";
        IsResolvedFilter = filter == "resolved";
        IsClosedFilter = filter == "closed";
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        var filtered = _allRequests.Where(item => _filter switch
        {
            "planned" => item.IsPlanned,
            "requested" => item.IsRequested,
            "resolved" => item.IsResolved,
            "closed" => item.IsClosed,
            _ => !item.IsResolved
                && !item.IsCancelled && !item.IsArchived
        }).Where(item => FilterCourse?.Id is null || item.CourseId == FilterCourse.Id)
          .Where(item => !UseDateFilter || (item.CreatedAtLocal.Date >= FromDate.Date && item.CreatedAtLocal.Date <= ToDate.Date))
          .Where(item => string.IsNullOrWhiteSpace(SearchText) || item.SearchableText.Contains(SearchText.Trim(), StringComparison.OrdinalIgnoreCase));
        Requests.Clear();
        foreach (var item in filtered) Requests.Add(item);
    }

    private async Task EnsureCatalogsAsync()
    {
        if (_coursesLoaded && _tasksLoaded) return;
        if (Courses.Count == 0)
            Courses.Add(new HelpCourseOption(null, "Sin curso"));
        if (Tasks.Count == 0)
            Tasks.Add(new HelpTaskOption(null, "Sin actividad", null));

        var coursesTask = _coursesLoaded ? Task.CompletedTask : LoadCoursesAsync();
        var tasksTask = _tasksLoaded ? Task.CompletedTask : LoadTasksAsync();
        await Task.WhenAll(coursesTask, tasksTask);
    }

    private async Task LoadCoursesAsync()
    {
        try
        {
            var courses = await _courses.GetCoursesAsync();
            Courses.Clear();
            Courses.Add(new HelpCourseOption(null, "Sin curso"));
            foreach (var course in courses)
                Courses.Add(new HelpCourseOption(course.Id, course.Name));
            _coursesLoaded = true;
        }
        catch (Exception ex)
        {
            // La consulta puede existir sin curso: el catálogo no bloquea el módulo.
            System.Diagnostics.Trace.WriteLine($"[PS-ACADEMIC-HELP] course catalog: {ex}");
        }
    }

    private async Task LoadTasksAsync()
    {
        try
        {
            var tasks = await _tasks.GetTasksAsync();
            Tasks.Clear();
            Tasks.Add(new HelpTaskOption(null, "Sin actividad", null));
            foreach (var task in tasks)
                Tasks.Add(new HelpTaskOption(task.Id, task.Title, task.CourseId));
            _tasksLoaded = true;
        }
        catch (Exception ex)
        {
            // La consulta puede existir sin actividad: el catálogo no bloquea el módulo.
            System.Diagnostics.Trace.WriteLine($"[PS-ACADEMIC-HELP] task catalog: {ex}");
        }
    }

    partial void OnSelectedTaskChanged(HelpTaskOption? value)
    {
        if (value?.CourseId is { } courseId)
            SelectedCourse = Courses.FirstOrDefault(x => x.Id == courseId) ?? SelectedCourse;
    }

    private void NotifyFormMode()
    {
        OnPropertyChanged(nameof(IsEditing));
        OnPropertyChanged(nameof(FormTitle));
        OnPropertyChanged(nameof(SaveButtonText));
    }

    private void ApplyMetrics(AcademicHelpMetricsDto metrics)
    {
        PlannedCount = metrics.Planned;
        RequestedCount = metrics.Requested;
        ResolvedCount = metrics.Resolved;
        RequestTimeText = FormatHours(metrics.AverageHoursToRequest);
        ResolveTimeText = FormatHours(metrics.AverageHoursToResolve);
        HasPendingFollowUp = metrics.HasPendingFollowUp;
        FollowUpText = metrics.HasPendingFollowUp
            ? $"{metrics.PendingFollowUp} consulta(s) llevan más de {AcademicHelpMetricsDto.FollowUpThresholdDays} días pendientes."
            : string.Empty;
    }

    private static string FormatHours(double? hours) => hours switch
    {
        null => "Sin datos aún",
        < 1 => "Menos de 1 h",
        < 48 => $"{hours:0.#} h",
        _ => $"{hours / 24:0.#} días"
    };
}

public sealed record HelpChannelOption(HelpChannel Value, string Name);

public sealed record HelpRequestCard(
    Guid Id, string Topic, string Question, string ChannelText, string CreatedText,
    string ContextText, string StaleText, bool IsPlanned, bool IsRequested, bool IsResolved,
    bool IsCancelled, bool IsArchived, bool IsStale, Guid? CourseId, DateTime CreatedAtLocal,
    string SearchableText)
{
    public bool CanMarkRequested => IsPlanned;
    public bool CanResolve => IsRequested;
    public bool IsClosed => IsCancelled || IsArchived;
    public bool CanCancel => IsPlanned || IsRequested;
    public bool CanArchive => !IsArchived;
    public bool CanReopen => IsCancelled || IsArchived || IsResolved;

    public static HelpRequestCard FromDomain(AcademicHelpRequest request, DateTime nowUtc,
        string? courseName, string? taskTitle)
    {
        var ageDays = Math.Max(0, (nowUtc - request.CreatedAtUtc).TotalDays);
        var channel = request.Channel switch
        {
            HelpChannel.CourseMaterial => "Material del curso",
            HelpChannel.Classmate => "Compañero",
            HelpChannel.Teacher => "Docente",
            _ => "Tutoría o apoyo"
        };
        if (!string.IsNullOrWhiteSpace(request.ContactName)) channel += $" · {request.ContactName}";
        var planned = request.Status == HelpRequestStatus.Planned;
        var stale = planned && ageDays >= AcademicHelpMetricsDto.FollowUpThresholdDays;
        var context = string.Join(" · ", new[] { courseName, taskTitle }.Where(x => !string.IsNullOrWhiteSpace(x)));
        return new(request.Id, request.Topic, request.Question, channel,
            request.CreatedAtUtc.ToLocalTime().ToString("dd MMM · HH:mm"),
            string.IsNullOrWhiteSpace(context) ? "Sin vínculo académico" : context,
            stale ? $"Pendiente hace {(int)Math.Floor(ageDays)} días" : string.Empty,
            planned, request.Status == HelpRequestStatus.Requested,
            request.Status == HelpRequestStatus.Resolved,
            request.Status == HelpRequestStatus.Cancelled,
            request.Status == HelpRequestStatus.Archived, stale, request.CourseId,
            request.CreatedAtUtc.ToLocalTime(),
            string.Join(' ', request.Topic, request.Question, request.ContactName, courseName, taskTitle, channel));
    }
}

public sealed record HelpCourseOption(Guid? Id, string Name);
public sealed record HelpTaskOption(Guid? Id, string Title, Guid? CourseId);
