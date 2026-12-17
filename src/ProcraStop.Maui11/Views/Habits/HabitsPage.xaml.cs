using ProcraStop.Maui11.ViewModels.Habits;
using ProcraStop.Maui11.Services;

namespace ProcraStop.Maui11.Views.Habits;

public partial class HabitsPage : ContentPage
{
    public HabitsPage(HabitsPageViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is HabitsPageViewModel viewModel)
            await SafeUi.RunAsync(viewModel.LoadAsync, "HabitsPage.OnAppearing");
    }
}
