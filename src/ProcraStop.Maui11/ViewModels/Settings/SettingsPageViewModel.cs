using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ProcraStop.Maui11.Navigation;

namespace ProcraStop.Maui11.ViewModels.Settings;

public partial class SettingsPageViewModel : ObservableObject
{
    [RelayCommand]
    private Task OpenNotificationsAsync() => ShellNavigation.GoToAsync(Routes.NotificationCenter);
}
