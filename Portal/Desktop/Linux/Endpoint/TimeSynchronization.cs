using System.Buffers.Binary;
using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Security.Cryptography;

namespace THERadioReceiver.Portal.Linux.Endpoint;

/// <summary>
/// Synchronizes the system clock with time obtained from the network interface's IPv4 gateway.
/// </summary>
/// <remarks>Queries the gateway using NTP over UDP port 123 and sets the system time. Setting the time requires
/// appropriate permissions and the /bin/date utility.</remarks>
internal static class TimeSynchronization
{
	private const long NtpUnixOffset = 2_208_988_800;
	private const long NtpEraSeconds = 1L << 32;
	private static readonly TimeSpan Timeout = TimeSpan.FromSeconds( 5 );

	/// <summary>
	/// Synchronizes the system time from an IPv4 gateway associated with the specified network interface.
	/// </summary>
	/// <param name="networkInterface">The network interface whose configured IPv4 gateway is used for synchronization.</param>
	/// <param name="cancellationToken">A token that cancels the synchronization operation.</param>
	/// <returns>A task that represents the asynchronous synchronization operation.</returns>
	/// <exception cref="InvalidOperationException">The network interface has no configured IPv4 gateway.</exception>
	public static async Task SynchronizeAsync( NetworkInterface networkInterface, CancellationToken cancellationToken )
	{
		var gateway = networkInterface.GetIPProperties().GatewayAddresses
			.Select( entry => entry.Address )
			.FirstOrDefault( address => address.AddressFamily == AddressFamily.InterNetwork && !address.Equals( IPAddress.Any ) )
			?? throw new InvalidOperationException( $"No IPv4 gateway is configured for {networkInterface.Name}." );

		var time = await QueryAsync( gateway, cancellationToken );

		cancellationToken.ThrowIfCancellationRequested();
		
		SetSystemTime( time );
		
		Console.WriteLine( $"Time: synchronized from gateway {gateway}: {time:O}." );
	}

	/// <summary>
	/// Queries the specified NTP server for the current time.
	/// </summary>
	/// <param name="server">The IP address of the NTP server.</param>
	/// <param name="cancellationToken">A token that can cancel the query.</param>
	/// <returns>The time reported by the server, adjusted by half the measured round-trip time.</returns>
	private static async Task<DateTimeOffset> QueryAsync( IPAddress server, CancellationToken cancellationToken )
	{
		using var timeout = CancellationTokenSource.CreateLinkedTokenSource( cancellationToken );

		timeout.CancelAfter( Timeout );
		
		using var socket = new Socket( AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp );
		
		socket.Connect( new IPEndPoint( server, 123 ) );

		var request = new byte[ 48 ];
		request[ 0 ] = 0x23;
		
		RandomNumberGenerator.Fill( request.AsSpan( 40, 8 ) );
		
		var started = Stopwatch.GetTimestamp();
		
		await socket.SendAsync( request, SocketFlags.None, timeout.Token );
		
		var response = new byte[ 512 ];
		var length = await socket.ReceiveAsync( response, SocketFlags.None, timeout.Token );
		var elapsed = Stopwatch.GetElapsedTime( started );

		return ParseResponse( response.AsSpan( 0, length ), request.AsSpan( 40, 8 ) ) + elapsed / 2;
	}

	/// <summary>
	/// Parses a validated NTP response and returns its transmit timestamp.
	/// </summary>
	/// <param name="response">The NTP response packet.</param>
	/// <param name="requestTimestamp">The 8-byte timestamp from the request, used to verify that the response matches.</param>
	/// <returns>The server's transmit timestamp as a UTC date and time.</returns>
	/// <exception cref="InvalidDataException">The response is incomplete, invalid, unsynchronized, does not match the request, contains an empty timestamp, or
	/// specifies a time outside the supported range.</exception>
	internal static DateTimeOffset ParseResponse( ReadOnlySpan<byte> response, ReadOnlySpan<byte> requestTimestamp )
	{
		if( response.Length < 48 || requestTimestamp.Length != 8 )
			throw new InvalidDataException( "Incomplete NTP response." );

		var leap = response[ 0 ] >> 6;
		var version = ( response[ 0 ] >> 3 ) & 7;
		var mode = response[ 0 ] & 7;
		if( leap == 3 || version is < 3 or > 4 || mode != 4 || response[ 1 ] is 0 or > 15 )
			throw new InvalidDataException( "The NTP server is unsynchronized or returned an invalid response." );

		if( !response.Slice( 24, 8 ).SequenceEqual( requestTimestamp ) )
			throw new InvalidDataException( "The NTP response does not match the request." );

		var seconds = BinaryPrimitives.ReadUInt32BigEndian( response.Slice( 40, 4 ) );
		var fraction = BinaryPrimitives.ReadUInt32BigEndian( response.Slice( 44, 4 ) );

		if( seconds == 0 && fraction == 0 )
			throw new InvalidDataException( "The NTP server returned an empty timestamp." );

		var unixSeconds = (long)seconds - NtpUnixOffset;

		if( unixSeconds < DateTimeOffset.Parse( "2020-01-01T00:00:00Z", CultureInfo.InvariantCulture ).ToUnixTimeSeconds() )
			unixSeconds += NtpEraSeconds;

		var time = DateTimeOffset.FromUnixTimeSeconds( unixSeconds )
			.AddTicks( (long)( (ulong)fraction * TimeSpan.TicksPerSecond >> 32 ) );

		if( time.Year is < 2020 or > 2100 )
			throw new InvalidDataException( "The NTP server returned a time outside the supported range." );

		return time;
	}

	/// <summary>
	/// Sets the system time to the specified value.
	/// </summary>
	/// <remarks>Requires permission to change the system time.</remarks>
	/// <param name="time">The date and time to set.</param>
	/// <exception cref="InvalidOperationException">The system time could not be set.</exception>
	private static void SetSystemTime( DateTimeOffset time )
	{
		using var process = new Process();

		process.StartInfo = new ProcessStartInfo
		{
			FileName = "/bin/date",
			UseShellExecute = false,
			RedirectStandardError = true,
			RedirectStandardOutput = true,
		};

		process.StartInfo.ArgumentList.Add( "-u" );
		process.StartInfo.ArgumentList.Add( "-s" );
		process.StartInfo.ArgumentList.Add( "@" + time.ToUnixTimeSeconds().ToString( CultureInfo.InvariantCulture ) );
		
		process.Start();

		var output = process.StandardOutput.ReadToEnd();
		var error = process.StandardError.ReadToEnd();

		process.WaitForExit();

		if( process.ExitCode != 0 )
			throw new InvalidOperationException( $"Setting system time failed (exit {process.ExitCode}): {error} {output}" );
	}
}
