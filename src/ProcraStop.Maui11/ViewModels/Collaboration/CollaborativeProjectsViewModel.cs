using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ProcraStop.Application.Collaboration.Services;
using ProcraStop.Application.Tasks.Facade;
using ProcraStop.Domain.Collaboration.Entities;

namespace ProcraStop.Maui11.ViewModels.Collaboration;

public partial class CollaborativeProjectsViewModel : ObservableObject
{
    private readonly CollaborativeProjectService _service;
    private readonly ITasksFacade _tasks;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private Guid? _selectedId;

    public CollaborativeProjectsViewModel(CollaborativeProjectService service, ITasksFacade tasks) => (_service, _tasks) = (service, tasks);
    public ObservableCollection<CollaborativeProjectCard> Projects { get; } = [];
    public ObservableCollection<ParticipantRow> Participants { get; } = [];
    public ObservableCollection<AssignmentRow> Assignments { get; } = [];
    public ObservableCollection<TaskOption> TaskOptions { get; } = [];
    public ObservableCollection<ParticipantOption> ParticipantOptions { get; } = [];
    public IReadOnlyList<string> Roles { get; } = ["Coordinador", "Investigación", "Redacción", "Presentación", "Integrante"];

    [ObservableProperty] private bool isLoading;
    [ObservableProperty] private bool isRefreshing;
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private bool isProjectFormOpen;
    [ObservableProperty] private string errorMessage = string.Empty;
    [ObservableProperty] private string feedback = string.Empty;
    [ObservableProperty] private string projectName = string.Empty;
    [ObservableProperty] private string projectObjective = string.Empty;
    [ObservableProperty] private bool hasProjectDueDate;
    [ObservableProperty] private DateTime projectDueDate = DateTime.Today.AddDays(7);
    [ObservableProperty] private string selectedProjectName = string.Empty;
    [ObservableProperty] private string selectedProjectObjective = string.Empty;
    [ObservableProperty] private string selectedProjectProgress = string.Empty;
    [ObservableProperty] private double selectedProgress;
    [ObservableProperty] private string participantName = string.Empty;
    [ObservableProperty] private string selectedRole = "Integrante";
    [ObservableProperty] private TaskOption? selectedTask;
    [ObservableProperty] private ParticipantOption? selectedParticipant;

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);
    public bool IsEmpty => !IsLoading && !HasError && Projects.Count == 0;
    public bool HasProjects => !IsLoading && !HasError && Projects.Count > 0;
    public bool HasSelectedProject => _selectedId.HasValue;

    partial void OnErrorMessageChanged(string value) => NotifyStates();
    partial void OnIsLoadingChanged(bool value) => NotifyStates();

    [RelayCommand] public Task LoadAsync() => LoadCoreAsync(true);
    [RelayCommand] private Task RefreshAsync() => LoadCoreAsync(false);

    private async Task LoadCoreAsync(bool loading)
    {
        if (IsLoading || IsRefreshing) return;
        if (loading) IsLoading = true; else IsRefreshing = true;
        ErrorMessage = string.Empty;
        try
        {
            var projects = await _service.GetAllAsync();
            Projects.Clear();
            foreach (var project in projects)
                Projects.Add(CollaborativeProjectCard.From(project));

            await LoadTaskOptionsAsync();
            _selectedId = Projects.Any(x => x.Id == _selectedId) ? _selectedId : Projects.FirstOrDefault()?.Id;
            await LoadSelectedAsync();
        }
        catch (Exception ex) { ErrorMessage = "No pudimos cargar tus proyectos colaborativos."; System.Diagnostics.Trace.WriteLine($"[PS-COLLAB] load: {ex}"); }
        finally { IsLoading = false; IsRefreshing = false; NotifyStates(); }
    }

    private async Task LoadTaskOptionsAsync()
    {
        try
        {
            var tasks = await _tasks.GetTasksAsync();
            TaskOptions.Clear();
            foreach (var task in tasks)
                TaskOptions.Add(new(task.Id, task.Title));
        }
        catch (Exception ex)
        {
            // El catálogo es auxiliar: un fallo aquí no debe ocultar los proyectos.
            TaskOptions.Clear();
            Feedback = "Los proyectos están disponibles, pero no pudimos cargar las actividades para asignar.";
            System.Diagnostics.Trace.WriteLine($"[PS-COLLAB] task catalog: {ex}");
        }
    }

    [RelayCommand] private void OpenProjectForm() { Feedback = string.Empty; IsProjectFormOpen = true; }
    [RelayCommand] private void CloseProjectForm() => IsProjectFormOpen = false;

    [RelayCommand]
    private async Task CreateProjectAsync()
    {
        await ExecuteAsync(async () =>
        {
            _selectedId = await _service.CreateAsync(ProjectName, ProjectObjective, HasProjectDueDate ? ProjectDueDate : null);
            ProjectName = ProjectObjective = string.Empty; HasProjectDueDate = false; IsProjectFormOpen = false;
            await LoadCoreAsync(false); Feedback = "Proyecto colaborativo creado.";
        });
    }

    [RelayCommand]
    private async Task SelectProjectAsync(CollaborativeProjectCard? item)
    {
        if (item is null) return;
        await ExecuteAsync(async () =>
        {
            _selectedId = item.Id;
            await LoadSelectedAsync();
        });
    }

    [RelayCommand]
    private Task AddParticipantAsync() => ExecuteAsync(async () =>
    {
        if (!_selectedId.HasValue) return;
        await _service.AddParticipantAsync(_selectedId.Value, ParticipantName, SelectedRole);
        ParticipantName = string.Empty; await LoadSelectedAsync(); Feedback = "Integrante agregado.";
    });

    [RelayCommand]
    private Task AssignTaskAsync() => ExecuteAsync(async () =>
    {
        if (!_selectedId.HasValue || SelectedTask is null) throw new InvalidOperationException("Selecciona una actividad.");
        await _service.AssignAsync(_selectedId.Value, SelectedTask.Id, SelectedParticipant?.Id);
        SelectedTask = null; SelectedParticipant = ParticipantOptions.FirstOrDefault();
        await LoadSelectedAsync(); Feedback = "Actividad asignada.";
    });

    [RelayCommand]
    private Task ToggleAssignmentAsync(AssignmentRow? item) => item is null ? Task.CompletedTask : ExecuteAsync(async () =>
    {
        if (!_selectedId.HasValue) return;
        await _service.ToggleAssignmentAsync(_selectedId.Value, item.Id);
        await LoadSelectedAsync();
    });

    [RelayCommand]
    private Task ArchiveProjectAsync() => ExecuteAsync(async () =>
    {
        if (!_selectedId.HasValue) return;
        await _service.ArchiveAsync(_selectedId.Value); _selectedId = null; await LoadCoreAsync(false);
    });

    private async Task LoadSelectedAsync()
    {
        Participants.Clear(); Assignments.Clear(); ParticipantOptions.Clear();
        ParticipantOptions.Add(new(null, "Sin responsable"));
        if (!_selectedId.HasValue) { NotifyStates(); return; }
        var project = await _service.GetByIdAsync(_selectedId.Value);
        if (project is null) { _selectedId = null; NotifyStates(); return; }
        SelectedProjectName = project.Name; SelectedProjectObjective = project.Objective ?? "Sin objetivo definido";
        foreach (var p in project.Participants) { Participants.Add(new(p.Id, p.Name, p.Role)); ParticipantOptions.Add(new(p.Id, $"{p.Name} · {p.Role}")); }
        var completed = project.Assignments.Count(x => x.CompletedAtUtc.HasValue);
        SelectedProgress = project.Assignments.Count == 0 ? 0 : (double)completed / project.Assignments.Count;
        SelectedProjectProgress = project.Assignments.Count == 0 ? "Aún no hay actividades asignadas" : $"{completed} de {project.Assignments.Count} actividades completadas";
        foreach (var a in project.Assignments)
        {
            var title = TaskOptions.FirstOrDefault(x => x.Id == a.TaskId)?.Title ?? "Actividad no disponible";
            var responsible = project.Participants.FirstOrDefault(x => x.Id == a.ParticipantId)?.Name ?? "Sin responsable";
            Assignments.Add(new(a.Id, title, responsible, a.CompletedAtUtc.HasValue));
        }
        SelectedParticipant = ParticipantOptions.FirstOrDefault(); NotifyStates();
    }

    private async Task ExecuteAsync(Func<Task> action)
    {
        if (!await _gate.WaitAsync(0)) return;
        try { IsBusy = true; Feedback = string.Empty; await action(); }
        catch (Exception ex) { Feedback = ex.Message; }
        finally { IsBusy = false; _gate.Release(); }
    }

    private void NotifyStates()
    {
        OnPropertyChanged(nameof(HasError)); OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(HasProjects)); OnPropertyChanged(nameof(HasSelectedProject));
    }
}

public sealed record CollaborativeProjectCard(Guid Id, string Name, string Meta, double Progress)
{
    public static CollaborativeProjectCard From(CollaborativeProject x)
    {
        var done = x.Assignments.Count(a => a.CompletedAtUtc.HasValue);
        var progress = x.Assignments.Count == 0 ? 0 : (double)done / x.Assignments.Count;
        var due = x.DueDate.HasValue ? $"Entrega {x.DueDate:dd MMM}" : "Sin fecha límite";
        return new(x.Id, x.Name, $"{x.Participants.Count} integrantes · {due}", progress);
    }
}
public sealed record ParticipantRow(Guid Id, string Name, string Role)
{
    public string Initial => string.IsNullOrWhiteSpace(Name) ? "?" : Name[..1].ToUpperInvariant();
}
public sealed record ParticipantOption(Guid? Id, string Name);
public sealed record TaskOption(Guid Id, string Title);
public sealed record AssignmentRow(Guid Id, string TaskTitle, string Responsible, bool IsCompleted)
{
    public string StatusText => IsCompleted ? "Completada" : "Pendiente";
}
