using ProcraStop.Maui11.ViewModels.Academic;

namespace ProcraStop.Maui11.Views.Academic;

public partial class AcademicPage : ContentPage
{
    public AcademicPage(AcademicPageViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is AcademicPageViewModel viewModel)
            await viewModel.LoadAsync();
    }
}
