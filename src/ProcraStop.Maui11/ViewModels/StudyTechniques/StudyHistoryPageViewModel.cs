using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ProcraStop.Application.StudyTechniques.Abstractions;
using ProcraStop.Application.StudyTechniques.Services;

namespace ProcraStop.Maui11.ViewModels.StudyTechniques;

public partial class StudyHistoryPageViewModel : ObservableObject
{
    private readonly IStudyTechniqueSessionRepository _repository;
    private readonly StudyDashboardService _dashboard;
    private readonly StudyTechniqueCatalogService _catalog;
    public StudyHistoryPageViewModel(IStudyTechniqueSessionRepository repository, StudyDashboardService dashboard, StudyTechniqueCatalogService catalog) { _repository = repository; _dashboard = dashboard; _catalog = catalog; }
    public ObservableCollection<StudySessionCard> Sessions { get; } = [];
    [ObservableProperty] private bool isLoading;
    [ObservableProperty] private bool isRefreshing;
    [ObservableProperty] private int sessionsThisWeek;
    [ObservableProperty] private int minutesThisWeek;
    [ObservableProperty] private int averageProgress;
    [ObservableProperty] private string mostUsedTechnique = "Sin datos";
    [ObservableProperty] private string errorMessage = string.Empty;
    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);
    partial void OnErrorMessageChanged(string value) => OnPropertyChanged(nameof(HasError));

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
    private async Task RefreshAsync() { IsRefreshing = true; await LoadCoreAsync(); IsRefreshing = false; }
    private async Task LoadCoreAsync()
    {
        try
        {
            ErrorMessage = string.Empty;
            var dashboard = await _dashboard.GetAsync(default);
            var sessions = await _repository.GetRecentAsync(30, default);
            SessionsThisWeek = dashboard.SessionsThisWeek; MinutesThisWeek = dashboard.MinutesThisWeek; AverageProgress = dashboard.AverageProgress; MostUsedTechnique = dashboard.MostUsedTechnique;
            Sessions.Clear();
            foreach (var session in sessions.OrderByDescending(x => x.StartedAtUtc))
                Sessions.Add(new StudySessionCard(_catalog.GetByType(session.Technique).Name, session.Topic, session.CourseName, session.StartedAtUtc.ToLocalTime().ToString("dd MMM · HH:mm"), $"{session.CompletedMinutes} min", $"{session.ProgressPercent}%"));
        }
        catch (Exception) { ErrorMessage = "No pudimos cargar tu historial de estudio."; }
    }
}
public sealed record StudySessionCard(string Technique, string Topic, string Course, string DateText, string Duration, string Progress);
