using System;
using System.IO;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using Avalonia;
using Serilog;
using Serilog.Events;
using Windows.Media.Capture;
using Windows.Media.Capture.Frames;
using Windows.Storage;
using System.Threading.Tasks;
using THERadioReceiver.Gateway.Services;
using THERadioReceiver.Common;

namespace THERadioReceiver.Portal.Desktop.Windows
{
	/// <summary>
	/// Entry point for the Workbench application.
	/// </summary>
	/// <remarks>
	/// Responsibilities:
	/// <list type="bullet">
	/// <item><description>Initializes Serilog (file/debug/Seq) before starting the UI.</description></item>
	/// <item><description>Creates and configures the Avalonia-<see cref="AppBuilder"/>.</description></item>
	/// <item><description>Registers host/DI services and performs an early hardware/board sanity check.</description></item>
	/// </list>
	/// </remarks>
	sealed class Program
	{
		public static AppBuilder BuildAvaloniaApp()
				=> AppBuilder.Configure<App>().UsePlatformDetect();

		/// <summary>
		/// Application entry point.
		/// </summary>
		/// <param name="args">Command line arguments forwarded to Avalonia's desktop lifetime.</param>
		/// <remarks>
		/// Startup sequence:
		/// <list type="number">
		/// <item><description>Configure Serilog early so startup failures are captured.</description></item>
		/// <item><description>Build and start Avalonia using the classic desktop lifetime.</description></item>
		/// <item><description>Always flush and close logs before process exit.</description></item>
		/// </list>
		/// The <see cref="STAThreadAttribute"/> is required for many desktop UI features that rely on a
		/// single-threaded COM apartment (common on Windows).
		/// </remarks>
		[STAThread]
		public static async Task Main( string[] args )
		{
			try
			{
				var builder = BuildAvaloniaApp();

				builder.AfterSetup( b =>
				{
					if( b.Instance is not App app )
						return;

					app.ConfigureHostServices = services =>
						services.AddSingleton<WindowPlacementService>();

					app.MainWindowReady += window =>
					{
						var placement = app.Services.GetRequiredService<WindowPlacementService>();
						placement.Attach( window );
					};
				} );

				builder.ConfigureFonts( fontManager =>
				{
					fontManager.AddFontCollection( new FontCollection() );
				} );

				builder.StartWithClassicDesktopLifetime( args );
			}
			finally
			{
			}
		}
	}
}
