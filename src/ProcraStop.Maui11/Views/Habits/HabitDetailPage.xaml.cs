using ProcraStop.Maui11.Services;
using ProcraStop.Maui11.ViewModels.Habits;

namespace ProcraStop.Maui11.Views.Habits;

public partial class HabitDetailPage : ContentPage, IQueryAttributable
{
    private readonly HabitDetailViewModel _viewModel;

    public HabitDetailPage(HabitDetailViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
        => _viewModel.ApplyQueryAttributes(query);

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await SafeUi.RunAsync(_viewModel.LoadAsync, "HabitDetailPage.OnAppearing");
    }
}
