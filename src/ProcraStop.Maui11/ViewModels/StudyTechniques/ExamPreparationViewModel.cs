using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ProcraStop.Application.StudyTechniques.Services;
using ProcraStop.Application.Tasks.Facade;
using ProcraStop.Domain.Tasks.Enums;
using ProcraStop.Maui11.Navigation;

namespace ProcraStop.Maui11.ViewModels.StudyTechniques;

public partial class ExamPreparationViewModel : ObservableObject
{
    private readonly ITasksFacade _tasks;
    private readonly ExamPreparationService _coverage;
    private readonly ExamSimulationService _simulations;
    private Guid? _requestedExamId;

    public ExamPreparationViewModel(ITasksFacade tasks, ExamPreparationService coverage, ExamSimulationService simulations)
        => (_tasks, _coverage, _simulations) = (tasks, coverage, simulations);

    public ObservableCollection<ExamOption> Exams { get; } = [];
    public ObservableCollection<string> PendingTopics { get; } = [];
    public ObservableCollection<string> FrequentErrors { get; } = [];
    public ObservableCollection<SimulationRow> History { get; } = [];
    [ObservableProperty] private ExamOption? selectedExam;
    [ObservableProperty] private bool isLoading;
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private string errorMessage = string.Empty;
    [ObservableProperty] private string coverageText = "0%";
    [ObservableProperty] private double coverageProgress;
    [ObservableProperty] private string examDateText = "Sin fecha";
    [ObservableProperty] private string sessionsText = "Sin sesiones vinculadas";
    [ObservableProperty] private string evolutionText = "Aún no hay simulacros";
    [ObservableProperty] private string scoreText = string.Empty;
    [ObservableProperty] private string errors = string.Empty;
    [ObservableProperty] private string feedback = string.Empty;
    public bool HasExam => SelectedExam is not null;
    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);
    public bool HasContent => !IsLoading && !HasError && HasExam;
    public bool IsEmpty => !IsLoading && !HasError && Exams.Count == 0;

    partial void OnIsLoadingChanged(bool value) => NotifyStates();
    partial void OnErrorMessageChanged(string value) => NotifyStates();

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("taskId", out var value) && Guid.TryParse(value?.ToString(), out var id)) _requestedExamId = id;
    }

    [RelayCommand]
    public async Task LoadAsync()
    {
        if (IsLoading) return;
        try
        {
            IsLoading = true; ErrorMessage = string.Empty;
            var exams = (await _tasks.GetTasksAsync()).Where(x => x.ActivityType == AcademicActivityType.Exam).ToArray();
            Exams.Clear();
            foreach (var x in exams) Exams.Add(new(x.Id, x.Title, x.DueDate));
            SelectedExam = Exams.FirstOrDefault(x => x.Id == _requestedExamId) ?? Exams.FirstOrDefault();
            await LoadExamAsync();
        }
        catch { ErrorMessage = "No pudimos cargar la preparación del examen."; }
        finally { IsLoading = false; }
    }

    partial void OnSelectedExamChanged(ExamOption? value)
    {
        NotifyStates();
        if (!IsLoading && value is not null) _ = LoadExamAsync();
    }

    private void NotifyStates()
    {
        OnPropertyChanged(nameof(HasExam));
        OnPropertyChanged(nameof(HasContent));
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(HasError));
    }

    private async Task LoadExamAsync()
    {
        if (SelectedExam is null) return;
        var coverageTask = _coverage.GetCoverageAsync(SelectedExam.Id);
        var summaryTask = _simulations.GetSummaryAsync(SelectedExam.Id);
        var historyTask = _simulations.GetHistoryAsync(SelectedExam.Id);
        await Task.WhenAll(coverageTask, summaryTask, historyTask);
        var c = coverageTask.Result;
        CoverageProgress = c?.CoverageRate ?? 0;
        CoverageText = $"{CoverageProgress:P0} · {c?.CoveredTopics ?? 0}/{c?.TotalTopics ?? 0} temas";
        ExamDateText = c?.DaysUntilExam switch { null => "Sin fecha", < 0 => "Examen vencido", 0 => "Hoy", 1 => "Mañana", var d => $"En {d} días" };
        SessionsText = c is null ? "Sin sesiones vinculadas" : $"{c.SessionsCount} sesiones · {c.TotalMinutes} min";
        PendingTopics.Clear(); foreach (var x in c?.PendingTopics ?? []) PendingTopics.Add(x);
        var s = summaryTask.Result;
        EvolutionText = s.HasData ? $"{s.Attempts} intentos · {s.LastScore}% actual · {s.Improvement:+#;-#;0} pts" : "Aún no hay simulacros";
        FrequentErrors.Clear(); foreach (var x in s.FrequentErrors) FrequentErrors.Add(x);
        History.Clear(); foreach (var x in historyTask.Result.OrderByDescending(x => x.TakenAtUtc))
            History.Add(new(x.Score, x.Errors ?? "Sin errores registrados", x.TakenAtUtc.ToLocalTime().ToString("dd MMM · HH:mm")));
    }

    [RelayCommand]
    private async Task RecordSimulationAsync()
    {
        if (SelectedExam is null || IsBusy) return;
        if (!int.TryParse(ScoreText, out var score)) { Feedback = "Ingresa un puntaje entre 0 y 100."; return; }
        try { IsBusy = true; await _simulations.RecordAsync(SelectedExam.Id, score, Errors); ScoreText = Errors = string.Empty; Feedback = "Simulacro registrado."; await LoadExamAsync(); }
        catch (Exception ex) { Feedback = ex.Message; }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private Task AskForHelpAsync() => SelectedExam is null ? Task.CompletedTask :
        ShellNavigation.GoToAsync(Routes.OpenAcademicHelp(taskId: SelectedExam.Id));
}

public sealed record ExamOption(Guid Id, string Title, DateTime? DueDate);
public sealed record SimulationRow(int Score, string Errors, string DateText);
