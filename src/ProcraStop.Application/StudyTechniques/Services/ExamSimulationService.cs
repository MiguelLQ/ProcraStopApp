using ProcraStop.Application.StudyTechniques.Abstractions;
using ProcraStop.Application.StudyTechniques.DTOs;
using ProcraStop.Domain.StudyTechniques.Entities;
using ProcraStop.Domain.Tasks.Enums;
using ProcraStop.Application.Tasks.Abstractions;
using ProcraStop.Application.Motivation.Services;

namespace ProcraStop.Application.StudyTechniques.Services;

// D2 EPA: registra simulacros y resume su evolucion.
public sealed class ExamSimulationService
{
    private readonly IExamSimulationRepository _repository;
    private readonly ITaskReadService _taskReadService;
    private readonly MotivationService? _motivation;

    public ExamSimulationService(
        IExamSimulationRepository repository,
        ITaskReadService taskReadService, MotivationService? motivation = null)
    {
        _repository = repository;
        _taskReadService = taskReadService;
        _motivation = motivation;
    }

    public async Task RecordAsync(
        Guid examTaskId,
        int score,
        string? errors,
        CancellationToken ct = default)
    {
        var exam = await _taskReadService.GetByIdAsync(examTaskId, ct);
        if (exam is null || exam.ActivityType != AcademicActivityType.Exam)
            throw new InvalidOperationException("El examen indicado no existe o no es un examen.");

        var simulation = ExamSimulation.Create(examTaskId, score, errors);
        await _repository.AddAsync(simulation, ct);
        if (_motivation is not null)
            await _motivation.RecordAsync("Exams", simulation.Id.ToString("D"), "SimulationCompleted",
                "Completaste un simulacro", 6, ct);
    }

    public async Task<ExamSimulationSummaryDto> GetSummaryAsync(
        Guid examTaskId,
        CancellationToken ct = default)
    {
        var simulations = await _repository.GetByExamTaskIdAsync(examTaskId, ct);
        return BuildSummary(examTaskId, simulations);
    }

    public Task<IReadOnlyList<ExamSimulation>> GetHistoryAsync(Guid examTaskId, CancellationToken ct = default) =>
        _repository.GetByExamTaskIdAsync(examTaskId, ct);

    public static ExamSimulationSummaryDto BuildSummary(
        Guid examTaskId,
        IReadOnlyList<ExamSimulation> simulations)
    {
        if (simulations.Count == 0)
            return new ExamSimulationSummaryDto { ExamTaskId = examTaskId };

        var ordered = simulations.OrderBy(simulation => simulation.TakenAtUtc).ToArray();
        var last = ordered[^1];

        return new ExamSimulationSummaryDto
        {
            ExamTaskId = examTaskId,
            Attempts = ordered.Length,
            FirstScore = ordered[0].Score,
            LastScore = last.Score,
            BestScore = ordered.Max(simulation => simulation.Score),
            LastTakenAtUtc = last.TakenAtUtc,
            LastErrors = last.Errors,
            FrequentErrors = ordered.SelectMany(x => (x.Errors ?? string.Empty)
                    .Split([',', ';', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                .GroupBy(x => x, StringComparer.OrdinalIgnoreCase)
                .OrderByDescending(x => x.Count()).ThenBy(x => x.Key)
                .Take(5).Select(x => x.Count() > 1 ? $"{x.Key} · {x.Count()} veces" : x.Key).ToArray()
        };
    }
}
