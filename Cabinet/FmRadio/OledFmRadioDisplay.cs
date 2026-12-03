using System;
using System.Diagnostics;
using System.Drawing;
using System.Threading;
using HomeLabsOne.TinyCLR.Drivers.Display;

namespace THERadioReceiver
{
	/// <summary>
	/// Draws FM radio information on an SSD1322 OLED display using a TinyCLR font resource.
	/// </summary>
	public sealed class OledFmRadioDisplay : IFmRadioDisplayRenderer
	{
		private readonly Ssd1322 display;
		private const int FrequencyRowHeight = 20;
		private const int StationRowHeight = 16;
		private const int RadioTextRowHeight = 14;
		private const int SignalBarX = 120;
		private readonly object sync = new();
		private readonly AutoResetEvent initialized = new( false );
		private readonly AutoResetEvent changed = new( false );
		private Exception workerError = null!;
		private string pendingTop = string.Empty;
		private string pendingStation = string.Empty;
		private string pendingText = string.Empty;
		private int pendingSignal = -1;

		/// <summary>
		/// Initializes the OLED FM radio display and starts its renderer.
		/// </summary>
		/// <remarks>Construction blocks until initialization completes. Renderer failures are logged and do not stop the VFD.</remarks>
		/// <param name="display">The SSD1322 display to render to.</param>
		/// <exception cref="ArgumentNullException">Thrown when <paramref name="display"/> is <see langword="null"/>.</exception>
		public OledFmRadioDisplay( Ssd1322 display )
		{
			this.display = display ?? throw new ArgumentNullException( nameof( display ) );

			new Thread( RenderWorker ).Start();

			initialized.WaitOne();
		}

		/// <summary>
		/// Updates the OLED FM radio display with the specified state.
		/// </summary>
		/// <param name="state">The FM radio display state.</param>
		public void Update( FmRadioDisplayState state )
		{
			int percent = 
				state.SignalPercent < 0 ? 0 : 
				state.SignalPercent > 100 ? 100 : 
				state.SignalPercent;

			SetLines( $"{state.Frequency / 100.0:F1} MHz",
				state.HasRdsInfo ? $"{state.StationName} {state.ProgramType}".Trim() : 
				string.Empty, state.HasRdsInfo ? state.RadioText : 
				string.Empty, percent );
		}

		/// <summary>
		/// Displays the FM search status and target frequency.
		/// </summary>
		/// <param name="frequency">The target FM frequency in units of 100 kHz.</param>
		public void ShowSeek( ushort frequency )
		{
			SetLines( "Searching FM...", $"{frequency / 100}.{frequency % 100:D2} MHz", string.Empty );
		}
		
		/// <summary>
		/// Displays the result of an FM search.
		/// </summary>
		/// <param name="message">The search result message.</param>
		public void ShowSeekResult( string message )
		{
			SetLines( "Searching FM...", message, string.Empty );
		}

		/// <summary>Resets the OLED FM radio display.</summary>
		public void Reset() { }

		/// <summary>
		/// Shows a status message while another source or menu owns the VFD.
		/// </summary>
		/// <param name="message">The status message to display.</param>
		public void ShowStatus( string message )
		{
			SetLines( message, string.Empty, string.Empty );
		}

		/// <summary>
		/// Updates the pending display content and signal indicator.
		/// </summary>
		/// <remarks>Repeated values are ignored, and updates are skipped when the display has reported an
		/// error.</remarks>
		/// <param name="top">The top line to display.</param>
		/// <param name="station">The station name to display.</param>
		/// <param name="text">The descriptive text to display.</param>
		/// <param name="signalPercent">The signal strength percentage, or a negative value to hide the signal bar.</param>
		private void SetLines( string top, string station, string text, int signalPercent = -1 )
		{
			lock( sync )
			{
				if( workerError != null )
					return; // OLED failure must not stop FM/VFD operation

				if( pendingTop == top && 
					pendingStation == station && 
					pendingText == text && 
					pendingSignal == signalPercent ) 
					return;

				pendingSignal = signalPercent;
				pendingTop = top;
				pendingStation = station;
				pendingText = text;
				changed.Set();
			}
		}

		/// <summary>
		/// Continuously renders pending radio information and signal data on the display.
		/// </summary>
		/// <remarks>Rendering errors are recorded and reported through debug output.</remarks>
		private void RenderWorker()
		{
			bool ready = false;
			string step = "Init";

			try
			{
				using Font stationFont = Resources.GetFont( Resources.FontResources.fmstation );
				using Font frequencyFont = Resources.GetFont( Resources.FontResources.frequency );
				using Font radioTextFont = Resources.GetFont( Resources.FontResources.fmrdstext );
				using Bitmap bitmap = new( Ssd1322.Width, FrequencyRowHeight );

				Graphics graphics = Graphics.FromImage( bitmap );

				using SolidBrush brush = new( Color.White );

				if( stationFont.Height > StationRowHeight || frequencyFont.Height > FrequencyRowHeight || radioTextFont.Height > RadioTextRowHeight )
					Debug.WriteLine( $"OLED font heights (station={stationFont.Height}, frequency={frequencyFont.Height}, radio text={radioTextFont.Height}) exceed the available row height; text will be clipped." );

				ready = true;

				initialized.Set();

				while( true )
				{
					changed.WaitOne();
					
					string top, station, text;
					int signal;

					lock( sync )
					{
						signal = pendingSignal;
						top = pendingTop;
						station = pendingStation;
						text = pendingText;
					}

					step = "Draw";

					display.Clear();

					DrawText( graphics, signal >= 0 ? frequencyFont : stationFont, brush, top, 0, FrequencyRowHeight, signal >= 0 ? SignalBarX : Ssd1322.Width );

					if( signal >= 0 )
						DrawSignalBar( signal );

					DrawText( graphics, stationFont, brush, station, FrequencyRowHeight, StationRowHeight, Ssd1322.Width );

					int firstLineLength = DrawText( graphics, radioTextFont, brush, text, FrequencyRowHeight + StationRowHeight, RadioTextRowHeight, Ssd1322.Width );

					if( firstLineLength < text.Length )
						_ = DrawText( graphics, radioTextFont, brush, text[ firstLineLength.. ], FrequencyRowHeight + StationRowHeight + RadioTextRowHeight, RadioTextRowHeight, Ssd1322.Width );

					step = "Update";

					display.Update();
				}
			}
			catch( Exception ex )
			{
				lock( sync ) workerError = ex;

				Debug.WriteLine( $"OLED renderer failed at step '{step}': {ex}" );
				
				if( !ready ) 
					initialized.Set();
			}
		}

		/// <summary>
		/// Draws an outlined signal bar with quarter tick marks and fills it proportionally to the specified percentage.
		/// </summary>
		/// <param name="percent">The signal percentage to represent.</param>
		private void DrawSignalBar( int percent )
		{
			const int width = Ssd1322.Width - SignalBarX;
			const int height = 14;

			for( int x = 0; x < width; x++ )
			{
				display.SetPixel( SignalBarX + x, 0, true );
				display.SetPixel( SignalBarX + x, height - 1, true );
			}

			for( int y = 0; y < height; y++ )
			{
				display.SetPixel( SignalBarX, y, true );
				display.SetPixel( Ssd1322.Width - 1, y, true );
			}

			int inner = width - 4;
			int filled = percent * inner / 100;

			for( int x = 0; x < filled; x++ )
			{
				for( int y = 3; y < height - 3; y++ ) display.SetPixel( SignalBarX + 2 + x, y, true );
			}

			for( int quarter = 1; quarter < 4; quarter++ )
			{
				int x = SignalBarX + 2 + quarter * inner / 4;

				display.SetPixel( x, 1, true );
				display.SetPixel( x, height - 2, true );
			}
		}

		/// <summary>
		/// Draws the longest prefix of the text that fits within the specified width and copies it to the display.
		/// </summary>
		/// <param name="graphics">The graphics surface used to measure and render the text.</param>
		/// <param name="font">The font used to measure and render the text.</param>
		/// <param name="brush">The brush used to render the text.</param>
		/// <param name="text">The text to draw.</param>
		/// <param name="y">The vertical position on the display where the text begins.</param>
		/// <param name="height">The height, in pixels, available for the text.</param>
		/// <param name="width">The maximum width, in pixels, available for the text.</param>
		/// <returns>The number of characters drawn, or 0 if no characters fit.</returns>
		private int DrawText( Graphics graphics, Font font, SolidBrush brush, string text, int y, int height, int width )
		{
			if( text.Length == 0 ) return 0;

			int low = 0;
			int high = text.Length;

			while( low < high )
			{
				int count = low + ( high - low + 1 ) / 2;

				font.ComputeExtent( text.Substring( 0, count ), out int textWidth, out int _ );

				if( textWidth <= width ) 
					low = count;
				else 
					high = count - 1;
			}

			if( low == 0 ) 
				return 0;

			graphics.Clear();
			graphics.DrawString( text[ ..low ], font, brush, 0, 0 );

			for( int row = 0; row < height; row++ )
			{
				for( int x = 0; x < width; x++ )
				{
					if( ( graphics.GetPixel( x, row ) & 0x00FFFFFF ) != 0 )
						display.SetPixel( x, y + row, true );
				}
			}

			return low;
		}
	}
}
