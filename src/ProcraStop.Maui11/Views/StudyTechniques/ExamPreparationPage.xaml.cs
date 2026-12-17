using ProcraStop.Maui11.ViewModels.StudyTechniques;
using ProcraStop.Maui11.Services;

namespace ProcraStop.Maui11.Views.StudyTechniques;

public partial class ExamPreparationPage : ContentPage, IQueryAttributable
{
    private readonly ExamPreparationViewModel _viewModel;
    public ExamPreparationPage(ExamPreparationViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }
    public void ApplyQueryAttributes(IDictionary<string, object> query) => _viewModel.ApplyQueryAttributes(query);
    protected override async void OnAppearing() { base.OnAppearing(); await SafeUi.RunAsync(_viewModel.LoadAsync, "ExamPreparationPage.OnAppearing"); }
}
