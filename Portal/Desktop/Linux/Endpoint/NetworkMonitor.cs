using System.Net.NetworkInformation;
using System.Net.Sockets;
using GHIElectronics.Endpoint.Devices.Network;

namespace THERadioReceiver.Portal.Linux.Endpoint;

/// <summary>
/// Monitors network connectivity, preferring Ethernet and using Wi-Fi as a fallback.
/// </summary>
/// <remarks>Checks connection status periodically and retries enabling network interfaces when needed. Monitoring
/// continues until cancellation is requested; unexpected errors are logged.</remarks>
internal static class NetworkMonitor
{
	private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds( 5 );
	private static readonly TimeSpan RetryInterval = TimeSpan.FromSeconds( 30 );
	private static readonly TimeSpan EthernetStartupGrace = TimeSpan.FromSeconds( 15 );
	private static readonly TimeSpan TimeSyncInterval = TimeSpan.FromHours( 6 );

	/// <summary>
	/// Monitors Ethernet and Wi-Fi connections, enabling and retrying network interfaces as needed.
	/// </summary>
	/// <param name="cancellationToken">A token that requests cancellation of the network monitor.</param>
	/// <returns>A task that completes when monitoring is canceled or stops unexpectedly.</returns>
	public static async Task RunAsync( CancellationToken cancellationToken )
	{
		try
		{
			var ethernet = NetworkController.FromType( NetworkType.Ethernet );
			var wifi = NetworkController.FromType( NetworkType.Wifi );
			long? ethernetAttempt = null;
			long? wifiAttempt = null;
			long? timeAttempt = null;
			long ethernetStartedAt = 0;
			var ethernetStarted = false;
			var wifiStarted = false;
			var noConnectionReported = false;
			var timeSynchronized = false;
			NetworkType? active = null;

			while( !cancellationToken.IsCancellationRequested )
			{
				var now = Environment.TickCount64;
				if( !ethernetStarted && ( ethernetAttempt is null || now - ethernetAttempt >= RetryInterval.TotalMilliseconds ) )
				{
					ethernetStarted = TryEnable( ethernet );
					ethernetAttempt = ethernetStartedAt = Environment.TickCount64;
				}

				cancellationToken.ThrowIfCancellationRequested();
				now = Environment.TickCount64;
				var ethernetConnected = ethernetStarted && IsConnected( ethernet );
				if( ethernetConnected )
				{
					noConnectionReported = false;
					if( wifiStarted && TryDisable( wifi ) )
						wifiStarted = false;

					if( active != NetworkType.Ethernet )
					{
						LogConnection( ethernet );
						active = NetworkType.Ethernet;
					}
				}
				else
				{
					if( ethernetStarted && !IsEnabled( ethernet ) )
						ethernetStarted = false;

					var waitingForEthernet = ethernetStarted && active == null && now - ethernetStartedAt < EthernetStartupGrace.TotalMilliseconds;
					if( !waitingForEthernet && !wifiStarted && ( wifiAttempt is null || now - wifiAttempt >= RetryInterval.TotalMilliseconds ) )
					{
						wifiStarted = TryEnable( wifi );
						wifiAttempt = Environment.TickCount64;
					}

					if( wifiStarted && IsConnected( wifi ) )
					{
						noConnectionReported = false;
						if( active != NetworkType.Wifi )
						{
							LogConnection( wifi );
							active = NetworkType.Wifi;
						}
					}
					else
					{
						if( wifiStarted && !IsEnabled( wifi ) )
							wifiStarted = false;

						if( !noConnectionReported )
						{
							Console.Error.WriteLine( "Network: no active connection." );
							noConnectionReported = true;
						}
						active = null;
					}
				}

				now = Environment.TickCount64;
				var timeInterval = timeSynchronized ? TimeSyncInterval : RetryInterval;
				if( active is { } activeType && ( timeAttempt is null || now - timeAttempt >= timeInterval.TotalMilliseconds ) )
				{
					try
					{
						var controller = activeType == NetworkType.Ethernet ? ethernet : wifi;
						var networkInterface = controller.NetworkInterface
							?? throw new InvalidOperationException( $"{activeType} interface is unavailable." );
						await TimeSynchronization.SynchronizeAsync( networkInterface, cancellationToken );
						timeSynchronized = true;
					}
					catch( OperationCanceledException ) when( cancellationToken.IsCancellationRequested )
					{
						throw;
					}
					catch( Exception ex ) when( ex is IOException or SocketException or InvalidOperationException or OperationCanceledException or System.ComponentModel.Win32Exception or NetworkInformationException )
					{
						timeSynchronized = false;
						Console.Error.WriteLine( $"Time: synchronization failed: {ex.Message}" );
					}
					timeAttempt = Environment.TickCount64;
				}

				await Task.Delay( PollInterval, cancellationToken );
			}
		}
		catch( OperationCanceledException ) when( cancellationToken.IsCancellationRequested )
		{
		}
		catch( Exception ex )
		{
			Console.Error.WriteLine( $"Network monitor stopped unexpectedly: {ex}" );
		}
	}

	/// <summary>
	/// Enables the configured network interface.
	/// </summary>
	/// <remarks>DHCP must be enabled. Wi-Fi interfaces must have a configured SSID.</remarks>
	/// <param name="controller">The network controller to enable.</param>
	/// <returns>true if the interface is enabled; otherwise, false.</returns>
	/// <exception cref="InvalidOperationException"></exception>
	private static bool TryEnable( NetworkController controller )
	{
		try
		{
			var settings = controller.GetInterfaceSettings();
			if( !settings.IsDhcpEnabled )
				throw new InvalidOperationException( "DHCP is disabled in /config/network.json." );
			if( controller.Type == NetworkType.Wifi &&
				( settings is not WiFiNetworkInterfaceSettings wifi || string.IsNullOrWhiteSpace( wifi.Ssid ) ) )
				throw new InvalidOperationException( "No WiFi SSID is configured in /config/network.json." );

			Console.WriteLine( $"Network: enabling {controller.Type}." );
			controller.Enable();
			return true;
		}
		catch( Exception ex )
		{
			Console.Error.WriteLine( $"Network: {controller.Type} could not be enabled: {ex.Message}" );
			return false;
		}
	}

	/// <summary>
	/// Attempts to disable the network controller.
	/// </summary>
	/// <param name="controller">The network controller to disable.</param>
	/// <returns>true if the controller was disabled; otherwise, false.</returns>
	private static bool TryDisable( NetworkController controller )
	{
		try
		{
			controller.Disable();
			Console.WriteLine( $"Network: {controller.Type} disabled; Ethernet is available." );
			return true;
		}
		catch( Exception ex )
		{
			Console.Error.WriteLine( $"Network: {controller.Type} could not be disabled: {ex.Message}" );
			return false;
		}
	}

	/// <summary>
	/// Reports whether the controller and its network interface are connected and operational.
	/// </summary>
	/// <param name="controller">The network controller to check.</param>
	/// <returns>true if the controller is connected and its network interface is operational; otherwise, false.</returns>
	private static bool IsConnected( NetworkController controller )
	{
		try
		{
			return controller.IsConnected && controller.NetworkInterface?.OperationalStatus == OperationalStatus.Up;
		}
		catch( Exception ex )
		{
			Console.Error.WriteLine( $"Network: {controller.Type} connection status failed: {ex.Message}" );
			return false;
		}
	}

	/// <summary>
	/// Gets whether the specified network controller is enabled.
	/// </summary>
	/// <param name="controller">The network controller to query.</param>
	/// <returns>true if the controller is enabled; otherwise, false. If retrieving the status fails, false is returned and the
	/// error is written to standard error.</returns>
	private static bool IsEnabled( NetworkController controller )
	{
		try
		{
			return controller.IsEnabled;
		}
		catch( Exception ex )
		{
			Console.Error.WriteLine( $"Network: {controller.Type} enabled status failed: {ex.Message}" );
			return false;
		}
	}

	/// <summary>
	/// Logs the connection status and available IPv4 addresses.
	/// </summary>
	/// <param name="controller">The network controller whose connection status and addresses are logged.</param>
	private static void LogConnection( NetworkController controller )
	{
		try
		{
			var addresses = controller.NetworkInterface?.GetIPProperties().UnicastAddresses
				.Where( address => address.Address.AddressFamily == AddressFamily.InterNetwork )
				.Select( address => address.Address.ToString() );
			Console.WriteLine( $"Network: {controller.Type} connected ({controller.Name}), IPv4: {string.Join( ", ", addresses ?? [] )}." );
		}
		catch( Exception ex )
		{
			Console.Error.WriteLine( $"Network: {controller.Type} connected, but address lookup failed: {ex.Message}" );
		}
	}
}
