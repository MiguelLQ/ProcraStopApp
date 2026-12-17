using ProcraStop.Application.StudyTechniques.Abstractions;
using ProcraStop.Domain.StudyTechniques.Entities;
using ProcraStop.Application.Motivation.Services;

namespace ProcraStop.Application.StudyTechniques.Commands.RegisterStudySession;

public sealed class RegisterStudySessionHandler
{
    private readonly IStudyTechniqueSessionRepository _repository;
    private readonly MotivationService? _motivation;

    public RegisterStudySessionHandler(IStudyTechniqueSessionRepository repository, MotivationService? motivation = null)
    {
        _repository = repository;
        _motivation = motivation;
    }

    public async Task Handle(RegisterStudySessionCommand command, CancellationToken ct)
    {
        var session = StudyTechniqueSession.Create(
            command.CourseName,
            command.Topic,
            command.Technique,
            command.PlannedMinutes,
            command.CompletedMinutes,
            command.FocusBefore,
            command.EnergyBefore,
            command.ConfidenceBefore,
            command.ConfusionAfter,
            command.ProgressPercent,
            command.PomodoroCycles,
            command.HelpStatus,
            command.Notes,
            command.TaskId);

        await _repository.AddAsync(session, ct);
        if (_motivation is not null && session.CompletedMinutes > 0)
            await _motivation.RecordAsync("Study", session.Id.ToString("D"), "SessionCompleted",
                $"Sesión de {session.CompletedMinutes} min completada", Math.Clamp(session.CompletedMinutes / 10, 3, 20), ct);
    }
}
