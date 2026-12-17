using ProcraStop.Maui11.ViewModels.Dashboard;
using ProcraStop.Maui11.Services;

namespace ProcraStop.Maui11.Views.Dashboard;

public partial class DashboardPage : ContentPage
{
    public DashboardPage(DashboardViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is DashboardViewModel viewModel)
            await SafeUi.RunAsync(viewModel.LoadAsync, "DashboardPage.OnAppearing");
    }

    protected override void OnDisappearing()
    {
        if (BindingContext is DashboardViewModel viewModel)
            viewModel.CancelPendingLoad();
        base.OnDisappearing();
    }
}
