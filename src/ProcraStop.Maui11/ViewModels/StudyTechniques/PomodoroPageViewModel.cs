using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ProcraStop.Application.StudyTechniques.Commands.RegisterStudySession;
using ProcraStop.Domain.StudyTechniques.Enums;

namespace ProcraStop.Maui11.ViewModels.StudyTechniques;

public partial class PomodoroPageViewModel : ObservableObject
{
    private readonly RegisterStudySessionHandler _handler;
    private readonly IDispatcherTimer? _timer;
    private readonly SemaphoreSlim _saveGate = new(1, 1);
    private int _remainingSeconds;
    private int _elapsedSeconds;

    public PomodoroPageViewModel(RegisterStudySessionHandler handler)
    {
        _handler = handler;
        Modes = [new("Rescate", 10, 2, "Para vencer el arranque."), new("Clásico", 25, 5, "Ritmo equilibrado."), new("Profundo", 50, 10, "Para trabajo sin interrupciones.")];
        SelectedMode = Modes[1];
        ResetClock();
        _timer = Microsoft.Maui.Controls.Application.Current?.Dispatcher.CreateTimer();
        if (_timer is not null) { _timer.Interval = TimeSpan.FromSeconds(1); _timer.Tick += OnTick; }
    }

    public IReadOnlyList<PomodoroModeOption> Modes { get; }
    [ObservableProperty] private PomodoroModeOption selectedMode = null!;
    [ObservableProperty] private string courseName = string.Empty;
    [ObservableProperty] private string topic = string.Empty;
    [ObservableProperty] private string timerText = "25:00";
    [ObservableProperty] private string stateText = "Listo para empezar";
    [ObservableProperty] private double progress = 1;
    [ObservableProperty] private bool isRunning;
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private int completedCycles;
    [ObservableProperty] private string feedback = string.Empty;
    public string ToggleText => IsRunning ? "Pausar" : _elapsedSeconds > 0 ? "Continuar" : "Empezar";
    public bool CanFinish => _elapsedSeconds > 0 && !IsBusy;

    partial void OnSelectedModeChanged(PomodoroModeOption value) { if (!IsRunning && value is not null) ResetClock(); }
    partial void OnIsRunningChanged(bool value) => OnPropertyChanged(nameof(ToggleText));
    partial void OnIsBusyChanged(bool value) => OnPropertyChanged(nameof(CanFinish));

    [RelayCommand]
    private void Toggle()
    {
        if (_timer is null || IsBusy) return;
        if (IsRunning) { _timer.Stop(); IsRunning = false; StateText = "Pausado"; }
        else { _timer.Start(); IsRunning = true; StateText = "En foco"; }
    }

    [RelayCommand]
    private void Reset()
    {
        _timer?.Stop();
        IsRunning = false;
        ResetClock();
        Feedback = string.Empty;
    }

    [RelayCommand]
    private async Task FinishAsync()
    {
        if (!CanFinish || !await _saveGate.WaitAsync(0)) return;
        try { await SaveSessionAsync(); ResetClock(); }
        finally { _saveGate.Release(); }
    }

    public void Pause()
    {
        if (!IsRunning) return;
        _timer?.Stop(); IsRunning = false; StateText = "Pausado";
    }

    private async void OnTick(object? sender, EventArgs e)
    {
        if (_remainingSeconds > 0) { _remainingSeconds--; _elapsedSeconds++; UpdateClock(); }
        if (_remainingSeconds > 0) return;
        _timer?.Stop(); IsRunning = false; CompletedCycles++; StateText = $"Descansa {SelectedMode.BreakMinutes} min";
        if (await _saveGate.WaitAsync(0)) try { await SaveSessionAsync(); } finally { _saveGate.Release(); }
    }

    private async Task SaveSessionAsync()
    {
        IsBusy = true;
        try
        {
            var minutes = Math.Max(1, (int)Math.Ceiling(_elapsedSeconds / 60d));
            await _handler.Handle(new RegisterStudySessionCommand { CourseName = CourseName, Topic = Topic, Technique = StudyTechniqueType.Pomodoro, PlannedMinutes = SelectedMode.FocusMinutes, CompletedMinutes = minutes, FocusBefore = 3, EnergyBefore = 3, ConfidenceBefore = 3, ConfusionAfter = 3, ProgressPercent = Math.Clamp(minutes * 100 / SelectedMode.FocusMinutes, 1, 100), PomodoroCycles = _remainingSeconds == 0 ? 1 : 0, HelpStatus = AcademicHelpStatus.NotNeeded }, default);
            Feedback = $"Bloque de {minutes} min guardado en tu historial.";
        }
        catch (Exception) { Feedback = "No se pudo guardar el bloque. Inténtalo otra vez."; }
        finally { IsBusy = false; }
    }

    private void ResetClock() { _remainingSeconds = SelectedMode?.FocusMinutes * 60 ?? 1500; _elapsedSeconds = 0; StateText = "Listo para empezar"; UpdateClock(); }
    private void UpdateClock() { var time = TimeSpan.FromSeconds(Math.Max(0, _remainingSeconds)); TimerText = $"{(int)time.TotalMinutes:00}:{time.Seconds:00}"; Progress = (double)_remainingSeconds / Math.Max(1, SelectedMode.FocusMinutes * 60); OnPropertyChanged(nameof(CanFinish)); OnPropertyChanged(nameof(ToggleText)); }
}

public sealed record PomodoroModeOption(string Name, int FocusMinutes, int BreakMinutes, string Detail);
