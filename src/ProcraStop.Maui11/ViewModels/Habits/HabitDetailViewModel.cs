using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ProcraStop.Application.Habits.Commands.DeactivateHabit;
using ProcraStop.Application.Habits.Queries.GetHabitById;
using ProcraStop.Domain.Habits.Enums;
using ProcraStop.Maui11.Navigation;

namespace ProcraStop.Maui11.ViewModels.Habits;

public partial class HabitDetailViewModel : ObservableObject
{
    private readonly GetHabitByIdHandler _getHabit;
    private readonly DeactivateHabitHandler _deactivateHabit;
    private readonly SemaphoreSlim _actionGate = new(1, 1);
    private Guid _habitId;

    [ObservableProperty] private bool isLoading;
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private bool isLoaded;
    [ObservableProperty] private bool isConfirmingPause;
    [ObservableProperty] private string errorMessage = string.Empty;
    [ObservableProperty] private string name = string.Empty;
    [ObservableProperty] private string goalText = string.Empty;
    [ObservableProperty] private string scheduleText = string.Empty;
    [ObservableProperty] private string trackingText = string.Empty;

    public HabitDetailViewModel(GetHabitByIdHandler getHabit, DeactivateHabitHandler deactivateHabit)
    {
        _getHabit = getHabit;
        _deactivateHabit = deactivateHabit;
    }

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("habitId", out var value) && Guid.TryParse(value?.ToString(), out var id))
            _habitId = id;
    }

    [RelayCommand]
    public async Task LoadAsync()
    {
        if (IsLoading || _habitId == Guid.Empty) return;
        try
        {
            IsLoading = true;
            IsLoaded = false;
            ErrorMessage = string.Empty;
            var habit = await _getHabit.Handle(new GetHabitByIdQuery { HabitId = _habitId });
            if (habit is null)
            {
                ErrorMessage = "No encontramos este hábito.";
                return;
            }

            Name = habit.Name;
            TrackingText = habit.TrackingType == HabitTrackingType.Binary ? "Registro simple" : "Registro por cantidad";
            GoalText = habit.TrackingType == HabitTrackingType.Binary
                ? "Una vez al día"
                : $"{habit.Target.Value} {UnitLabel(habit.Unit)}";
            ScheduleText = FormatSchedule(habit.Schedule.Days);
            IsLoaded = true;
        }
        catch (Exception exception)
        {
            ErrorMessage = "No pudimos cargar el hábito.";
            System.Diagnostics.Trace.WriteLine($"[PS-HABIT-DETAIL] load: {exception}");
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand] private void AskToPause() => IsConfirmingPause = true;
    [RelayCommand] private void CancelPause() => IsConfirmingPause = false;

    [RelayCommand(AllowConcurrentExecutions = false)]
    private async Task PauseAsync()
    {
        if (_habitId == Guid.Empty || !await _actionGate.WaitAsync(0)) return;
        try
        {
            IsBusy = true;
            ErrorMessage = string.Empty;
            await _deactivateHabit.Handle(new DeactivateHabitCommand { HabitId = _habitId });
            await ShellNavigation.GoBackAsync();
        }
        catch (Exception exception)
        {
            ErrorMessage = "No pudimos pausar el hábito.";
            System.Diagnostics.Trace.WriteLine($"[PS-HABIT-DETAIL] pause: {exception}");
        }
        finally
        {
            IsBusy = false;
            _actionGate.Release();
        }
    }

    partial void OnErrorMessageChanged(string value) => OnPropertyChanged(nameof(HasError));

    private static string UnitLabel(HabitUnit unit) => unit switch
    {
        HabitUnit.Minutes => "minutos",
        HabitUnit.Repetitions => "repeticiones",
        _ => "sesiones"
    };

    private static string FormatSchedule(IEnumerable<DayOfWeek> days)
    {
        var selected = days.ToHashSet();
        if (selected.Count == 7) return "Todos los días";
        string[] labels = ["Dom", "Lun", "Mar", "Mié", "Jue", "Vie", "Sáb"];
        return string.Join(" · ", selected.OrderBy(day => ((int)day + 6) % 7).Select(day => labels[(int)day]));
    }
}
