using Microsoft.Extensions.DependencyInjection;

using ProcraStop.Maui11.Navigation;

namespace ProcraStop.Maui11;

public partial class App : Microsoft.Maui.Controls.Application
{
	public static event EventHandler? AppResumed;

	public App()
	{
		InitializeComponent();
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
		return new Window(new AppShell());
	}

	protected override void OnResume()
	{
		base.OnResume();
		ShellNavigation.RecoverAfterResume();
		AppResumed?.Invoke(this, EventArgs.Empty);
	}
}
