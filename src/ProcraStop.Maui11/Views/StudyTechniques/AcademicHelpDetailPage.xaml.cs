using ProcraStop.Maui11.Services;
using ProcraStop.Maui11.ViewModels.StudyTechniques;

namespace ProcraStop.Maui11.Views.StudyTechniques;

public partial class AcademicHelpDetailPage : ContentPage, IQueryAttributable
{
    private readonly AcademicHelpDetailViewModel _viewModel;

    public AcademicHelpDetailPage(AcademicHelpDetailViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query) =>
        _viewModel.ApplyQueryAttributes(query);

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await SafeUi.RunAsync(_viewModel.LoadAsync, "AcademicHelpDetailPage.OnAppearing");
    }
}
