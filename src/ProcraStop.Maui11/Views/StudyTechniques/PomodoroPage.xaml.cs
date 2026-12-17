using ProcraStop.Maui11.ViewModels.StudyTechniques;

namespace ProcraStop.Maui11.Views.StudyTechniques;

public partial class PomodoroPage : ContentPage
{
    public PomodoroPage(PomodoroPageViewModel viewModel) { InitializeComponent(); BindingContext = viewModel; }
    protected override void OnDisappearing() { if (BindingContext is PomodoroPageViewModel vm) vm.Pause(); base.OnDisappearing(); }
}
