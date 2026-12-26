using ProcraStop.Maui11.ViewModels.Tasks;
using System.Windows.Input;

namespace ProcraStop.Maui11.Views.Tasks.Controls;

/// <summary>Celda ligera reutilizada por las vistas semanal y mensual.</summary>
public partial class TaskCalendarDayCell : ContentView
{
    public static readonly BindableProperty DayProperty = BindableProperty.Create(
        nameof(Day), typeof(TaskCalendarDay), typeof(TaskCalendarDayCell));

    public static readonly BindableProperty SelectCommandProperty = BindableProperty.Create(
        nameof(SelectCommand), typeof(ICommand), typeof(TaskCalendarDayCell));

    public static readonly BindableProperty ShowDayNameProperty = BindableProperty.Create(
        nameof(ShowDayName), typeof(bool), typeof(TaskCalendarDayCell), true);

    public TaskCalendarDay? Day
    {
        get => (TaskCalendarDay?)GetValue(DayProperty);
        set => SetValue(DayProperty, value);
    }

    public ICommand? SelectCommand
    {
        get => (ICommand?)GetValue(SelectCommandProperty);
        set => SetValue(SelectCommandProperty, value);
    }

    public bool ShowDayName
    {
        get => (bool)GetValue(ShowDayNameProperty);
        set => SetValue(ShowDayNameProperty, value);
    }

    public TaskCalendarDayCell() => InitializeComponent();
}
