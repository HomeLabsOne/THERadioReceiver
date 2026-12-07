using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;

namespace THERadioReceiver.Portal.Linux.Endpoint;

internal sealed class App : Application
{
	public override void OnFrameworkInitializationCompleted()
	{
		if( ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop )
		{
			desktop.MainWindow = new Window
			{
				Title = "THERadioReceiver",
				Content = new TextBlock
				{
					Text = "THERadioReceiver Endpoint",
					FontSize = 32,
					HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
					VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
				},
			};
		}

		base.OnFrameworkInitializationCompleted();
	}
}
