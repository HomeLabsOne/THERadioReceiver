using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;
using THERadioReceiver.Common.Services;

namespace THERadioReceiver.Common.ViewModels;

public sealed class FrontPanelViewModel : ViewModelBase
{
	private const int DisplayWidth = 16;
	private const string Endpoint = "https://radiorelay.homelabs.one/api/fm/state";
	private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds( 5 );
	private static readonly TimeSpan StaleAfter = TimeSpan.FromSeconds( 30 );
	private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromSeconds( 10 ) };
	private readonly DispatcherTimer displayTimer = new() { Interval = TimeSpan.FromMilliseconds( 200 ) };
	private CancellationTokenSource? polling;
	private FmRelayState? state;
	private DateTimeOffset? receivedAt;
	private int ticks;
	private string line1 = "CONNECTING...";
	private string line2 = string.Empty;
	private string relayStatus = "CONNECTING TO RELAY";
	private bool stereo;
	private bool tuned;
	private bool rds;

	public string Line1 { get => line1; private set => SetProperty( ref line1, value ); }
	public string Line2 { get => line2; private set => SetProperty( ref line2, value ); }
	public string RelayStatus { get => relayStatus; private set => SetProperty( ref relayStatus, value ); }
	public bool Stereo { get => stereo; private set => SetProperty( ref stereo, value ); }
	public bool Tuned { get => tuned; private set => SetProperty( ref tuned, value ); }
	public bool Rds { get => rds; private set => SetProperty( ref rds, value ); }

	public FrontPanelViewModel()
	{
		displayTimer.Tick += ( _, _ ) => { ticks++; RefreshDisplay(); };
	}

	public void Start()
	{
		if( polling is not null ) return;
		SetUnavailable( "CONNECTING...", "CONNECTING TO RELAY" );
		polling = new CancellationTokenSource();
		displayTimer.Start();
		_ = PollAsync( polling );
	}

	public void Stop()
	{
		displayTimer.Stop();
		polling?.Cancel();
		polling = null;
	}

	private async Task PollAsync( CancellationTokenSource source )
	{
		try
		{
			while( !source.IsCancellationRequested )
			{
				try
				{
					using var request = 
						new HttpRequestMessage( HttpMethod.Get, 
							$"{Endpoint}?t={DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}" );

					using var response = await Client.SendAsync( request, source.Token );

					source.Token.ThrowIfCancellationRequested();
					
					if( response.StatusCode == HttpStatusCode.NoContent )
					{
						SetUnavailable( "NO FM DATA", "RELAY: NO FM DATA" );
					}
					else
					{
						response.EnsureSuccessStatusCode();

						await using var stream = await response.Content.ReadAsStreamAsync( source.Token );
						
						var snapshot = await JsonSerializer.DeserializeAsync( stream, FmRelayJsonContext.Default.FmRelayState, source.Token );
						
						source.Token.ThrowIfCancellationRequested();
						
						if( snapshot is null || !snapshot.IsValid() ) 
							throw new InvalidDataException( "Invalid FM state received from relay." );

						DateTimeOffset? timestamp = null;

						if( response.Headers.TryGetValues( "X-Fm-State-Received-At", out var values ) )
						{
							var timestamps = values.Take( 2 ).ToArray();
						
							if( timestamps.Length != 1 || !DateTimeOffset.TryParse( timestamps[ 0 ], CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var parsed ) )
								throw new InvalidDataException( "Invalid FM state timestamp received from relay." );
							
								timestamp = parsed;
						}

						if( state?.Frequency != snapshot.Frequency || state?.RadioText != snapshot.RadioText ) 
							ticks = 0;

						state = snapshot;
						receivedAt = timestamp;

						RefreshDisplay();
					}
				}
				catch( OperationCanceledException ) when( source.IsCancellationRequested )
				{
					break;
				}
				catch( Exception ex ) when( ex is HttpRequestException or JsonException or IOException or OperationCanceledException )
				{
					Trace.TraceError( "FM relay request failed: {0}", ex );
					SetUnavailable( "RELAY ERROR", "RELAY: CONNECTION ERROR" );
				}

				await Task.Delay( PollInterval, source.Token );
			}
		}
		catch( OperationCanceledException ) when( source.IsCancellationRequested ) { }
		finally { source.Dispose(); }
	}

	private void SetUnavailable( string message, string status )
	{
		state = null;
		receivedAt = null;
		Stereo = Tuned = Rds = false;

		Line1 = Fit( message );
		Line2 = Fit( string.Empty );

		RelayStatus = status;
	}

	private void RefreshDisplay()
	{
		if( state is null )
			return;

		if( receivedAt is { } time && DateTimeOffset.UtcNow - time > StaleAfter )
		{
			Stereo = Tuned = Rds = false;
			Line1 = Fit( "FM DATA STALE" );
			Line2 = Fit( string.Empty );
			RelayStatus = "RELAY: FM DATA STALE";
			return;
		}

		RelayStatus = receivedAt is null ? "RELAY: AGE UNKNOWN" : "RELAY: LIVE FM";
		Stereo = state.IsTuned && state.IsStereo;
		Tuned = state.IsTuned;
		Rds = state.HasRdsInfo;

		var frequency = $"{state.Frequency / 100}.{state.Frequency % 100:D2} MHz";
		var meter = new string( Enumerable.Range( 0, state.SignalLevel ).Select( i => (char)( 0x88 + i ) ).ToArray() );
		var frequencyLine = frequency.PadRight( 10 ) + meter;
		var stationLine = CleanText( $"{state.StationName} {state.ProgramType}" ).Trim();

		Line1 = state.HasRdsInfo && ticks / 15 % 2 == 1 ? Window( stationLine, ticks ) : Fit( frequencyLine );
		Line2 = state.HasRdsInfo ? Window( CleanText( state.RadioText ), ticks ) : Fit( string.Empty );
	}

	private static string CleanText( string text ) => new( text.Select( c => char.IsControl( c ) ? ' ' : c ).ToArray() );

	private static string Fit( string text ) => 
		text.Length > DisplayWidth ? text[..DisplayWidth] : text.PadRight( DisplayWidth );

	private static string Window( string text, int offset )
	{
		if( text.Length <= DisplayWidth )
			return Fit( text );

		var source = text + new string( ' ', DisplayWidth );
		var index = offset % source.Length;

		return ( source + source ).Substring( index, DisplayWidth );
	}
}
