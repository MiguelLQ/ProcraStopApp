using ProcraStop.Maui11.ViewModels.StudyTechniques;

namespace ProcraStop.Maui11.Views.StudyTechniques;

public partial class StudyToolsPage : ContentPage
{
    public StudyToolsPage(StudyToolsPageViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
