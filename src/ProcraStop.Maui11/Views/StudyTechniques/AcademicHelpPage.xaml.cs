using ProcraStop.Maui11.ViewModels.StudyTechniques;
using ProcraStop.Maui11.Services;

namespace ProcraStop.Maui11.Views.StudyTechniques;

public partial class AcademicHelpPage : ContentPage, IQueryAttributable
{
    public AcademicHelpPage(AcademicHelpPageViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (BindingContext is AcademicHelpPageViewModel viewModel) viewModel.ApplyQueryAttributes(query);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is AcademicHelpPageViewModel viewModel)
            await SafeUi.RunAsync(viewModel.LoadAsync, "AcademicHelpPage.OnAppearing");
    }
}
