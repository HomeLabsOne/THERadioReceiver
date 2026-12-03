using System;
using System.Diagnostics;
using System.Drawing;
using System.Threading;
using HomeLabsOne.TinyCLR.Drivers.Display;
using HomeLabsOne.TinyCLR.Drivers.Tuner;

namespace THERadioReceiver
{
	/// <summary>Collects FM and RDS information for an independent display renderer.</summary>
	/// <param name="renderer">The display-specific renderer.</param>
	/// <param name="rdsSubSystem">The tuner subsystem that supplies RDS frames and display data.</param>
	public sealed class FmRadioDisplay( IFmRadioDisplayRenderer renderer, Tef668x.RdsSubSystem rdsSubSystem )
	{
		private string stationName = string.Empty;
		private string programType = string.Empty;
		private string radioText = string.Empty;
		private string region = string.Empty;
		private bool trafficProgram;
		private bool trafficAnnouncement;
		private DateTime lastRdsUpdateUtc = DateTime.MinValue;
		private ushort lastShownFrequency;

		/// <summary>
		/// Processes queued RDS frames and refreshes the display.
		/// </summary>
		/// <param name="frequency">The tuned frequency in 10 kHz units.</param>
		/// <param name="signalLevel">The signal strength, clamped to the meter's 0–6 range.</param>
		/// <returns><see langword="true"/> if non-empty RDS information was updated within the last 12 seconds; otherwise, <see langword="false"/>.</returns>
		/// <param name="isTuned">Whether the signal is usable.</param>
		/// <param name="isStereo">Whether the usable signal is stereo.</param>
		public bool Update( ushort frequency, int signalLevel, int signalPercent, bool isTuned, bool isStereo )
		{
			if( frequency != lastShownFrequency )
			{
				lastShownFrequency = frequency;

				ClearRdsInformation();
			}

			bool hasNewFrames = false;

			while( rdsSubSystem.TryDequeueRdsFrame( out Tef668x.RdsFrame _ ) )
			{
				hasNewFrames = true;
			}

			if( hasNewFrames )
			{
				Tef668x.RdsDisplayModel model = rdsSubSystem.GetDisplayModel();

				stationName = model.PsName ?? string.Empty;
				programType = model.PtyText ?? string.Empty;
				radioText = model.RadioText ?? string.Empty;
				region = model.PiRegion ?? string.Empty;
				trafficProgram = model.Tp;
				trafficAnnouncement = model.Ta;
				lastRdsUpdateUtc = DateTime.UtcNow;
			}

			bool hasRdsInfo =
				( !IsNullOrWhiteSpace( 
					$"{stationName} {programType}".Trim() ) || 
						!IsNullOrWhiteSpace( radioText ) )	&& 
						( DateTime.UtcNow - lastRdsUpdateUtc ).TotalSeconds <= 12;

			if( !hasRdsInfo )
			{
				ClearRdsInformation();
			}

			renderer.Update( new FmRadioDisplayState( frequency, signalLevel, signalPercent, isTuned, isStereo,
				hasRdsInfo, stationName, programType, radioText, region, trafficProgram, trafficAnnouncement ) );

			return hasRdsInfo;
		}

		/// <summary>
		/// Displays the current frequency while seeking.
		/// </summary>
		/// <param name="frequency">The frequency to display.</param>
		public void ShowSeek( ushort frequency )
		{
			renderer.ShowSeek( frequency );
		}

		/// <summary>
		/// Displays the result of an unsuccessful seek operation.
		/// </summary>
		/// <param name="message">The message to display with the search status.</param>
		public void ShowSeekResult( string message )
		{
			renderer.ShowSeekResult( message );
		}

		/// <summary>
		/// Discards queued RDS frames and clears the cached RDS information.
		/// </summary>
		/// <remarks>The display is refreshed on the next call to <see cref="Update"/>.</remarks>
		public void Clear()
		{
			while( rdsSubSystem.TryDequeueRdsFrame( out Tef668x.RdsFrame _ ) )
			{
			}

			ClearRdsInformation();
		}

		/// <summary>
		/// Clears the RDS information and resets the display state.
		/// </summary>
		private void ClearRdsInformation()
		{
			stationName = string.Empty;
			programType = string.Empty;
			radioText = string.Empty;
			region = string.Empty;
			trafficProgram = false;
			trafficAnnouncement = false;
			lastRdsUpdateUtc = DateTime.MinValue;

			renderer.Reset();
		}

		/// <summary>
		/// Determines whether a string is null, empty, or contains only characters at or below the space character.
		/// </summary>
		/// <remarks>Characters above the space character, including some Unicode whitespace characters, are not
		/// treated as whitespace.</remarks>
		/// <param name="value">The string to test.</param>
		/// <returns>true if value is null, empty, or contains only characters at or below the space character; otherwise, false.</returns>
		private static bool IsNullOrWhiteSpace( string value )
		{
			if( value == null || value.Length == 0 )
			{
				return true;
			}

			for( int i = 0; i < value.Length; i++ )
			{
				if( value[ i ] > ' ' )
				{
					return false;
				}
			}

			return true;
		}
	}

	/// <summary>FM information passed to a display without imposing a particular layout.</summary>
	/// <param name="frequency">Tuned frequency in units of 10 kHz.</param>
	/// <param name="signalLevel">Signal level from 0 to 6.</param>
	/// <param name="isTuned">Whether the signal is usable.</param>
	/// <param name="isStereo">Whether the usable signal is stereo.</param>
	/// <param name="hasRdsInfo">Whether recent, non-empty RDS information is available.</param>
	/// <param name="stationName">RDS program service name.</param>
	/// <param name="programType">RDS program type text.</param>
	/// <param name="radioText">RDS radio text.</param>
	/// <param name="region">RDS PI region.</param>
	/// <param name="trafficProgram">Whether the station is a traffic program.</param>
	/// <param name="trafficAnnouncement">Whether a traffic announcement is active.</param>
	public sealed class FmRadioDisplayState
	( 
		ushort frequency, 
		int signalLevel, 
		int signalPercent, 
		bool isTuned, 
		bool isStereo,
		bool hasRdsInfo, 
		string stationName, 
		string programType, 
		string radioText, 
		string region,
		bool trafficProgram, 
		bool trafficAnnouncement
	)
	{
		public ushort Frequency { get; } = frequency;
		public int SignalLevel { get; } = signalLevel;
		/// <summary>Fine-grained signal strength from 0 to 100.</summary>
		public int SignalPercent { get; } = signalPercent;
		public bool IsTuned { get; } = isTuned;
		public bool IsStereo { get; } = isStereo;
		public bool HasRdsInfo { get; } = hasRdsInfo;
		public string StationName { get; } = stationName;
		public string ProgramType { get; } = programType;
		public string RadioText { get; } = radioText;
		public string Region { get; } = region;
		public bool TrafficProgram { get; } = trafficProgram;
		public bool TrafficAnnouncement { get; } = trafficAnnouncement;
	}

	// <summary>Renders FM information and seek status on a particular display.</summary>
	/// <summary>
	/// Renders FM radio information and seek status on a display.
	/// </summary>
	public interface IFmRadioDisplayRenderer
	{
		/// <summary>
		/// Updates the FM radio display to reflect the specified state.
		/// </summary>
		/// <param name="state">The state to apply to the FM radio display.</param>
		void Update( FmRadioDisplayState state );

		/// <summary>
		/// Displays the seek frequency.
		/// </summary>
		/// <param name="frequency">The frequency to display.</param>
		void ShowSeek( ushort frequency );

		/// <summary>
		/// Displays the result of a seek operation.
		/// </summary>
		/// <param name="message">The seek result message to display.</param>
		void ShowSeekResult( string message );
		/// <summary>Resets presentation state without changing the displayed contents.</summary>
		void Reset();
	}


	/// <summary>
	/// Forwards FM radio display updates to two display renderers.
	/// </summary>
	/// <param name="first">The first display renderer.</param>
	/// <param name="second">The second display renderer.</param>
	public sealed class CombinedFmRadioDisplay( IFmRadioDisplayRenderer first, IFmRadioDisplayRenderer second ) : IFmRadioDisplayRenderer
	{
		public void Update( FmRadioDisplayState state ) { first.Update( state ); second.Update( state ); }
		public void ShowSeek( ushort frequency ) { first.ShowSeek( frequency ); second.ShowSeek( frequency ); }
		public void ShowSeekResult( string message ) { first.ShowSeekResult( message ); second.ShowSeekResult( message ); }
		public void Reset() { first.Reset(); second.Reset(); }
	}
}