
using Avalonia;
using Avalonia.LinuxFramebuffer;
using Avalonia.LinuxFramebuffer.Input.NullInput;
using GHIElectronics.Endpoint.Devices.Display;
using GHIElectronics.Endpoint.Pins;
using THERadioReceiver.Common;

namespace THERadioReceiver.Portal.Linux.Endpoint;

internal static class Program
{
	/// <summary>
	/// Initializes the display and network monitor, then starts the Avalonia Linux framebuffer application.
	/// </summary>
	/// <param name="args">Command-line arguments passed to the Avalonia application.</param>
	[STAThread]
	static void Main( string[] args )
	{
		var noInput = true;// args.Contains( "--no-input", StringComparer.Ordinal );
		var avaloniaArgs = args.Where( arg => !string.Equals( arg, "--no-input", StringComparison.Ordinal ) ).ToArray();

		if( noInput )
			Console.WriteLine( "Input disabled for display-only testing." );

		using var display = InitializeDisplay();
		var networkCancellation = new CancellationTokenSource();
		var networkToken = networkCancellation.Token;
		var networkTask = Task.Run( () => NetworkMonitor.RunAsync( networkToken ) );

		try
		{
			BuildAvaloniaApp().StartLinuxFbDev( avaloniaArgs, "/dev/fb0", inputBackend: noInput ? new NullInputBackend() : null );
		}
		finally
		{
			networkCancellation.Cancel();

			_ = networkTask.ContinueWith( _ => networkCancellation.Dispose(), TaskScheduler.Default );
		}
	}

	/// <summary>
	/// Configures and enables the parallel display.
	/// </summary>
	/// <returns>The enabled display controller.</returns>
	/// <exception cref="InvalidOperationException">The configured display is unavailable.</exception>
	static DisplayController InitializeDisplay()
	{
		Console.WriteLine( "Initializing display..." );

		var settings = new DisplaySettings
		{
			Type = DisplayType.Parallel,
			EnableAtBoot = false,
			Logo = null,
			Backlight = new BacklightSettings
			{
				Pin = EPDomino24.Backlight,
				ActivePolarity = SignalPolarity.ActiveHigh,
			},
			Parallel = new ParallelLcdSettings
			{
				PixelClockHz = 12_000_000,
				Width = 800,
				Height = 480,
				HFrontPorch = 2,
				HBackPorch = 2,
				HSync = 41,
				VFrontPorch = 2,
				VBackPorch = 2,
				VSync = 10,
				BitsPerPixel = 16,
			},
		};

		DisplayController.SetSettings( settings );

		var display = DisplayController.GetDefault()
			?? throw new InvalidOperationException( "The configured Endpoint display is unavailable." );

		try
		{
			display.Enable();
			return display;
		}
		catch
		{
			display.Dispose();
			throw;
		}
	}

	/// <summary>
	/// Configures and builds the Avalonia application.
	/// </summary>
	/// <returns>The configured application builder.</returns>
	static AppBuilder BuildAvaloniaApp()
		=> AppBuilder.Configure<Common.App>()
					.UseHarfBuzz()
					.LogToTrace();
}
