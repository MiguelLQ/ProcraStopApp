using ProcraStop.Maui11.Services;
using ProcraStop.Maui11.ViewModels.Collaboration;

namespace ProcraStop.Maui11.Views.Collaboration;

public partial class CollaborativeProjectsPage : ContentPage
{
    private readonly CollaborativeProjectsViewModel _viewModel;
    public CollaborativeProjectsPage(CollaborativeProjectsViewModel viewModel)
    {
        InitializeComponent(); BindingContext = _viewModel = viewModel;
    }
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await SafeUi.RunAsync(_viewModel.LoadAsync, "CollaborativeProjectsPage.OnAppearing");
    }
}
