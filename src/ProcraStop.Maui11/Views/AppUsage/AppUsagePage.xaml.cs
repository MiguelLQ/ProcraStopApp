using ProcraStop.Maui11.Services;
using ProcraStop.Maui11.ViewModels.AppUsage;

namespace ProcraStop.Maui11.Views.AppUsage;

public partial class AppUsagePage : ContentPage
{
    private readonly AppUsagePageViewModel _viewModel;
    public AppUsagePage(AppUsagePageViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await SafeUi.RunAsync(_viewModel.LoadAsync, "AppUsagePage.OnAppearing");
    }
}
