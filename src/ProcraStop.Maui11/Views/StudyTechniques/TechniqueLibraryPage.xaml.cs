using ProcraStop.Maui11.ViewModels.StudyTechniques;
namespace ProcraStop.Maui11.Views.StudyTechniques;
public partial class TechniqueLibraryPage : ContentPage
{
    public TechniqueLibraryPage(TechniqueLibraryPageViewModel viewModel) { InitializeComponent(); BindingContext = viewModel; }
}
