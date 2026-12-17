using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ProcraStop.Maui11.Navigation;

namespace ProcraStop.Maui11.ViewModels.StudyTechniques;

public partial class StudyToolsPageViewModel : ObservableObject
{
    [RelayCommand]
    private Task OpenAcademicHelpAsync() => ShellNavigation.GoToAsync(Routes.AcademicHelp);

    [RelayCommand]
    private Task OpenPomodoroAsync() => ShellNavigation.GoToAsync(Routes.Pomodoro);

    [RelayCommand]
    private Task OpenTechniquesAsync() => ShellNavigation.GoToAsync(Routes.TechniqueLibrary);

    [RelayCommand]
    private Task OpenHistoryAsync() => ShellNavigation.GoToAsync(Routes.StudyHistory);

    [RelayCommand]
    private Task OpenExamPreparationAsync() => ShellNavigation.GoToAsync(Routes.ExamPreparation);
}
