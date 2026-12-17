

using ProcraStop.Application.Habits.Abstractions;
using ProcraStop.Domain.Habits.Entities;
using ProcraStop.Application.Motivation.Services;

namespace ProcraStop.Application.Habits.Commands.TrackHabit
{
    public class TrackHabitHandler
    {
        private readonly IHabitLogRepository _logRepository;
        private readonly MotivationService? _motivation;

        public TrackHabitHandler(IHabitLogRepository logRepository, MotivationService? motivation = null)
        {
            _logRepository = logRepository;
            _motivation = motivation;
        }

        public async Task Handle(TrackHabitCommand command)
        {
            var log = HabitLog.Create(
                command.HabitId,
                command.Date,
                command.Value,
                command.Notes);

            await _logRepository.UpsertAsync(log);
            if (_motivation is not null && command.Value > 0)
                await _motivation.RecordAsync("Habits", $"{command.HabitId:D}:{command.Date:yyyyMMdd}",
                    "DailyProgress", "Avanzaste en un hábito", 4);
        }
    }
}
