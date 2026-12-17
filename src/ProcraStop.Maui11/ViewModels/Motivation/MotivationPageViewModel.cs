using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ProcraStop.Application.Motivation.Services;
using ProcraStop.Domain.Motivation.Entities;

namespace ProcraStop.Maui11.ViewModels.Motivation;

public partial class MotivationPageViewModel : ObservableObject
{
    private readonly MotivationService _service;
    private readonly SemaphoreSlim _gate = new(1, 1);
    public MotivationPageViewModel(MotivationService service) => _service = service;

    public ObservableCollection<RewardCard> Rewards { get; } = [];
    public ObservableCollection<ProgressRow> History { get; } = [];
    [ObservableProperty] private bool isLoading;
    [ObservableProperty] private bool isRefreshing;
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private bool isFormOpen;
    [ObservableProperty] private string errorMessage = string.Empty;
    [ObservableProperty] private string feedback = string.Empty;
    [ObservableProperty] private int balance;
    [ObservableProperty] private string balanceText = "0 puntos";
    [ObservableProperty] private string todayText = "Hoy aún no sumaste puntos";
    [ObservableProperty] private string nextRewardText = "Crea una recompensa para empezar";
    [ObservableProperty] private string nextRewardDetail = string.Empty;
    [ObservableProperty] private double nextProgress;
    [ObservableProperty] private string rewardName = string.Empty;
    [ObservableProperty] private string rewardCostText = string.Empty;

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);
    public bool IsEmpty => !IsLoading && !HasError && Rewards.Count == 0 && History.Count == 0;
    public bool HasContent => !IsLoading && !HasError && !IsEmpty;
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
            var summary = await _service.GetSummaryAsync();
            Balance = summary.Balance; BalanceText = $"{summary.Balance} puntos";
            TodayText = summary.EarnedToday == 0 ? "Hoy aún no sumaste puntos" : $"Hoy sumaste +{summary.EarnedToday} puntos";
            NextProgress = summary.NextProgress;
            NextRewardText = summary.NextReward?.Name ?? "Crea una recompensa para empezar";
            NextRewardDetail = summary.NextReward is null ? "Elige algo que realmente te motive." :
                summary.PointsToNext == 0 ? "Ya puedes canjearla" : $"Te faltan {summary.PointsToNext} puntos";
            Rewards.Clear(); foreach (var x in summary.Rewards) Rewards.Add(RewardCard.From(x, summary.Balance));
            History.Clear(); foreach (var x in summary.RecentProgress) History.Add(ProgressRow.From(x));
        }
        catch (Exception ex) { ErrorMessage = "No pudimos cargar tu progreso motivacional."; System.Diagnostics.Trace.WriteLine($"[PS-MOTIVATION] load: {ex}"); }
        finally { IsLoading = false; IsRefreshing = false; NotifyStates(); }
    }

    [RelayCommand] private void OpenForm() { Feedback = string.Empty; IsFormOpen = true; }
    [RelayCommand] private void CloseForm() => IsFormOpen = false;

    [RelayCommand]
    private Task CreateRewardAsync() => ExecuteAsync(async () =>
    {
        if (!int.TryParse(RewardCostText, out var cost)) throw new ArgumentException("Ingresa un costo válido.");
        await _service.CreateRewardAsync(RewardName, cost);
        RewardName = RewardCostText = string.Empty; IsFormOpen = false;
        await LoadCoreAsync(false); Feedback = "Recompensa creada.";
    });

    [RelayCommand]
    private Task RedeemAsync(RewardCard? item) => item is null ? Task.CompletedTask : ExecuteAsync(async () =>
    {
        await _service.RedeemAsync(item.Id); await LoadCoreAsync(false); Feedback = $"Disfruta tu recompensa: {item.Name}.";
    });

    [RelayCommand]
    private Task ArchiveAsync(RewardCard? item) => item is null ? Task.CompletedTask : ExecuteAsync(async () =>
    {
        await _service.ArchiveRewardAsync(item.Id); await LoadCoreAsync(false); Feedback = "Recompensa archivada.";
    });

    private async Task ExecuteAsync(Func<Task> action)
    {
        if (!await _gate.WaitAsync(0)) return;
        try { IsBusy = true; Feedback = string.Empty; await action(); }
        catch (Exception ex) { Feedback = ex.Message; }
        finally { IsBusy = false; _gate.Release(); }
    }
    private void NotifyStates() { OnPropertyChanged(nameof(HasError)); OnPropertyChanged(nameof(IsEmpty)); OnPropertyChanged(nameof(HasContent)); }
}

public sealed record RewardCard(Guid Id, string Name, int Cost, string CostText, bool CanRedeem)
{
    public static RewardCard From(Reward x, int balance) => new(x.Id, x.Name, x.Cost, $"{x.Cost} puntos", balance >= x.Cost);
}
public sealed record ProgressRow(string Description, string PointsText, string DateText)
{
    public static ProgressRow From(ProgressEvent x) => new(x.Description, $"+{x.Points}", x.OccurredAtUtc.ToLocalTime().ToString("dd MMM · HH:mm"));
}
