using ProcraStop.Maui11.Services;
using ProcraStop.Maui11.ViewModels.Notifications;

namespace ProcraStop.Maui11.Views.Notifications;

public partial class NotificationCenterPage : ContentPage
{
    private readonly NotificationCenterViewModel _viewModel;

    public NotificationCenterPage(NotificationCenterViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        App.AppResumed -= OnAppResumed;
        App.AppResumed += OnAppResumed;
        await SafeUi.RunAsync(_viewModel.LoadAsync, "NotificationCenterPage.OnAppearing");
    }

    protected override void OnDisappearing()
    {
        App.AppResumed -= OnAppResumed;
        base.OnDisappearing();
    }

    private async void OnAppResumed(object? sender, EventArgs e) =>
        await SafeUi.RunAsync(_viewModel.LoadAsync, "NotificationCenterPage.AppResumed");
}
