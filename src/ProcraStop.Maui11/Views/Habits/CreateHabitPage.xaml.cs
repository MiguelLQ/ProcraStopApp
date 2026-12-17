using ProcraStop.Maui11.ViewModels.Habits;

namespace ProcraStop.Maui11.Views.Habits;

public partial class CreateHabitPage : ContentPage
{
    public CreateHabitPage(CreateHabitViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
