using ProcraStop.Maui11.ViewModels.StudyTechniques;
using ProcraStop.Maui11.Services;
namespace ProcraStop.Maui11.Views.StudyTechniques;
public partial class StudyHistoryPage : ContentPage
{
    public StudyHistoryPage(StudyHistoryPageViewModel viewModel) { InitializeComponent(); BindingContext = viewModel; }
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is StudyHistoryPageViewModel vm)
            await SafeUi.RunAsync(vm.LoadAsync, "StudyHistoryPage.OnAppearing");
    }
}
