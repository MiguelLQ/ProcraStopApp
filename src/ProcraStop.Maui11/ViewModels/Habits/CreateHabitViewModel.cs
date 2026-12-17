using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ProcraStop.Application.Habits.Commands.CreateHabit;
using ProcraStop.Domain.Habits.Enums;
using ProcraStop.Maui11.Navigation;

namespace ProcraStop.Maui11.ViewModels.Habits;

public partial class CreateHabitViewModel : ObservableObject
{
    private readonly CreateHabitHandler _createHabit;
    private readonly SemaphoreSlim _saveGate = new(1, 1);

    public IReadOnlyList<HabitTrackingOption> TrackingOptions { get; } =
    [
        new(HabitTrackingType.Binary, "Sí o no", "Márcalo una vez al cumplirlo"),
        new(HabitTrackingType.Quantitative, "Con una meta", "Registra minutos, repeticiones o sesiones")
    ];

    public IReadOnlyList<HabitUnitOption> UnitOptions { get; } =
    [
        new(HabitUnit.Minutes, "Minutos"),
        new(HabitUnit.Repetitions, "Repeticiones"),
        new(HabitUnit.Sessions, "Sesiones")
    ];

    public ObservableCollection<HabitDayOption> Days { get; } =
    [
        new(1, "L"), new(2, "M"), new(3, "X"), new(4, "J"),
        new(5, "V"), new(6, "S"), new(0, "D")
    ];

    [ObservableProperty] private string name = string.Empty;
    [ObservableProperty] private HabitTrackingOption selectedTracking;
    [ObservableProperty] private HabitUnitOption selectedUnit;
    [ObservableProperty] private int targetValue = 1;
    [ObservableProperty] private int currentStep = 1;
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private string errorMessage = string.Empty;

    public CreateHabitViewModel(CreateHabitHandler createHabit)
    {
        _createHabit = createHabit;
        selectedTracking = TrackingOptions[0];
        selectedUnit = UnitOptions[2];
        foreach (var day in Days) day.IsSelected = true;
    }

    public bool IsFirstStep => CurrentStep == 1;
    public bool IsSecondStep => CurrentStep == 2;
    public double StepProgress => CurrentStep / 2d;
    public bool IsQuantitative => SelectedTracking.Value == HabitTrackingType.Quantitative;
    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);
    public bool CanContinue => !string.IsNullOrWhiteSpace(Name);
    public string PreviewName => string.IsNullOrWhiteSpace(Name) ? "Tu nuevo hábito" : Name.Trim();
    public string PreviewGoal => IsQuantitative
        ? $"Meta: {Math.Max(1, TargetValue)} {SelectedUnit.Label.ToLowerInvariant()}"
        : "Una vez al día";
    public string SelectedDaysText
    {
        get
        {
            var count = Days.Count(day => day.IsSelected);
            return count == 7 ? "Todos los días" : count == 0 ? "Elige al menos un día" : $"{count} días por semana";
        }
    }

    partial void OnNameChanged(string value)
    {
        OnPropertyChanged(nameof(CanContinue));
        OnPropertyChanged(nameof(PreviewName));
    }

    partial void OnSelectedTrackingChanged(HabitTrackingOption value)
    {
        if (value.Value == HabitTrackingType.Binary)
        {
            TargetValue = 1;
            SelectedUnit = UnitOptions[2];
        }
        else if (TargetValue <= 1)
        {
            TargetValue = 20;
            SelectedUnit = UnitOptions[0];
        }

        OnPropertyChanged(nameof(IsQuantitative));
        OnPropertyChanged(nameof(PreviewGoal));
    }

    partial void OnSelectedUnitChanged(HabitUnitOption value) => OnPropertyChanged(nameof(PreviewGoal));
    partial void OnTargetValueChanged(int value) => OnPropertyChanged(nameof(PreviewGoal));
    partial void OnErrorMessageChanged(string value) => OnPropertyChanged(nameof(HasError));
    partial void OnCurrentStepChanged(int value)
    {
        OnPropertyChanged(nameof(IsFirstStep));
        OnPropertyChanged(nameof(IsSecondStep));
        OnPropertyChanged(nameof(StepProgress));
    }

    [RelayCommand]
    private void Continue()
    {
        ErrorMessage = string.Empty;
        if (!CanContinue)
        {
            ErrorMessage = "Escribe un nombre para continuar.";
            return;
        }
        CurrentStep = 2;
    }

    [RelayCommand] private void Previous() => CurrentStep = 1;

    [RelayCommand]
    private void ToggleDay(HabitDayOption? day)
    {
        if (day is null) return;
        day.IsSelected = !day.IsSelected;
        ErrorMessage = string.Empty;
        OnPropertyChanged(nameof(SelectedDaysText));
    }

    [RelayCommand(AllowConcurrentExecutions = false)]
    private async Task SaveAsync()
    {
        if (!await _saveGate.WaitAsync(0)) return;
        try
        {
            ErrorMessage = string.Empty;
            var selectedDays = Days.Where(day => day.IsSelected).Select(day => day.Value).ToArray();
            if (selectedDays.Length == 0)
            {
                ErrorMessage = "Elige al menos un día de la semana.";
                return;
            }
            if (IsQuantitative && TargetValue <= 0)
            {
                ErrorMessage = "La meta debe ser mayor que cero.";
                return;
            }

            IsBusy = true;
            await _createHabit.Handle(new CreateHabitCommand
            {
                Name = Name.Trim(),
                TrackingType = SelectedTracking.Value,
                Unit = IsQuantitative ? SelectedUnit.Value : HabitUnit.Sessions,
                TargetValue = IsQuantitative ? TargetValue : 1,
                DaysOfWeek = selectedDays,
                RequiredPercentage = 1,
                Weight = 1
            });
            await ShellNavigation.GoBackAsync();
        }
        catch (ArgumentException exception)
        {
            ErrorMessage = exception.Message;
        }
        catch (Exception exception)
        {
            ErrorMessage = "No pudimos crear el hábito. Inténtalo nuevamente.";
            System.Diagnostics.Trace.WriteLine($"[PS-HABIT-CREATE] {exception}");
        }
        finally
        {
            IsBusy = false;
            _saveGate.Release();
        }
    }
}

public sealed record HabitTrackingOption(HabitTrackingType Value, string Label, string Description);
public sealed record HabitUnitOption(HabitUnit Value, string Label);

public partial class HabitDayOption(int value, string label) : ObservableObject
{
    public int Value { get; } = value;
    public string Label { get; } = label;
    [ObservableProperty] private bool isSelected;
}
