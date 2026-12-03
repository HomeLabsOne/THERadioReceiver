using System;
using HomeLabsOne.TinyCLR.Drivers.Display;

namespace THERadioReceiver
{
	/// <summary>
	/// Renders FM radio information on a 16-character, two-line VFD.
	/// </summary>
	/// <remarks>Alternates between frequency and signal information and station details when RDS information is
	/// available.</remarks>
	/// <param name="display">The VFD used to display FM radio information.</param>
	public sealed class VfdFmRadioDisplay( Generic16x2VFD display ) : IFmRadioDisplayRenderer
	{
		private const int ToggleIntervalMilliseconds = 3000;
		private DateTime nextToggleUtc = DateTime.UtcNow.AddMilliseconds( ToggleIntervalMilliseconds );
		private bool showFrequencyAndSignal = true;

		/// <summary>
		/// Updates the radio display with the current station information and signal state.
		/// </summary>
		/// <remarks>When RDS information is available, alternates between the frequency and signal line and the
		/// station name and program type. Otherwise, resets the alternating display state and shows the frequency and signal
		/// level.</remarks>
		/// <param name="state">The current FM radio display state.</param>
		public void Update( FmRadioDisplayState state )
		{
			if( state.HasRdsInfo )
			{
				if( DateTime.UtcNow >= nextToggleUtc )
				{
					showFrequencyAndSignal = !showFrequencyAndSignal;
					nextToggleUtc = DateTime.UtcNow.AddMilliseconds( ToggleIntervalMilliseconds );
				}

				string line1 = showFrequencyAndSignal
					? BuildFrequencyAndSignalLine( state.Frequency, state.SignalLevel )
					: $"{state.StationName} {state.ProgramType}".Trim();

				display.SetLines( line1, state.RadioText );
			}
			else
			{
				Reset();

				display.SetLines( BuildFrequencyAndSignalLine( state.Frequency, state.SignalLevel ), string.Empty );
			}
		}

		/// <summary>
		/// Displays the FM seek status and frequency.
		/// </summary>
		/// <param name="frequency">The frequency to display, in hundredths of a megahertz.</param>
		public void ShowSeek( ushort frequency )
		{
			display.SetLines( "Searching FM...", $"{frequency / 100}.{frequency % 100:D2} MHz" );
		}

		/// <summary>
		/// Displays a seek status with the specified result message.
		/// </summary>
		/// <param name="message">The message describing the seek result.</param>
		public void ShowSeekResult( string message )
		{
			display.SetLines( "Searching FM...", message );
		}

		/// <summary>
		/// Restores the frequency-and-signal display and schedules the next toggle.
		/// </summary>
		public void Reset()
		{
			showFrequencyAndSignal = true;
			nextToggleUtc = DateTime.UtcNow.AddMilliseconds( ToggleIntervalMilliseconds );
		}

		/// <summary>
		/// Builds a frequency and signal-level line for a 16-character VFD display.
		/// </summary>
		/// <remarks>The frequency is formatted in megahertz with one decimal place.</remarks>
		/// <param name="frequency">The frequency in hundredths of megahertz.</param>
		/// <param name="signalLevel">The signal level represented by the meter.</param>
		/// <returns>A formatted, 16-character-wide frequency and signal line.</returns>
		private static string BuildFrequencyAndSignalLine( ushort frequency, int signalLevel )
		{
			string frequencyText = $"{frequency / 100.0:F1} MHz";
			string signalMeter = BuildSignalMeter( signalLevel );

			return FitToVfdWidth( $"{frequencyText} {signalMeter}", 16 );
		}

		/// <summary>
		/// Creates a six-character signal meter.
		/// </summary>
		/// <param name="level">The signal level; values below 0 are treated as 0, and values above 6 are treated as 6.</param>
		/// <returns>A six-character string with one signal character for each level and spaces for the remaining positions.</returns>
		private static string BuildSignalMeter( int level )
		{
			if( level < 0 )
			{
				level = 0;
			}
			else if( level > 6 )
			{
				level = 6;
			}

			char[] meter = new char[ 6 ];
			for( int i = 0; i < meter.Length; i++ )
			{
				meter[ i ] = i < level ? ( char )( 136 + i ) : ' ';
			}

			return new string( meter );
		}

		/// <summary>
		/// Fits text to the specified VFD display width.
		/// </summary>
		/// <param name="value">The text to fit.</param>
		/// <param name="width">The number of characters available.</param>
		/// <returns>The text truncated or padded with spaces to the specified width.</returns>
		private static string FitToVfdWidth( string value, int width )
		{
			if( value.Length >= width )
			{
				return value.Substring( 0, width );
			}

			char[] text = new char[ width ];
			for( int i = 0; i < width; i++ )
			{
				text[ i ] = i < value.Length ? value[ i ] : ' ';
			}

			return new string( text );
		}
	}
}
