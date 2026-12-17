using ProcraStop.Maui11.Services;
using ProcraStop.Maui11.ViewModels.Motivation;

namespace ProcraStop.Maui11.Views.Motivation;

public partial class MotivationPage : ContentPage
{
    private readonly MotivationPageViewModel _viewModel;
    public MotivationPage(MotivationPageViewModel viewModel) { InitializeComponent(); BindingContext = _viewModel = viewModel; }
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await SafeUi.RunAsync(_viewModel.LoadAsync, "MotivationPage.OnAppearing");
    }
}
