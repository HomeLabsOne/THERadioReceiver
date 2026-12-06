using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace THERadioReceiver.Common.Controls;

/// <summary>
/// Provides 5-by-7 bitmap glyphs for VFD ROM A character codes.
/// </summary>
/// <remarks>Unsupported codes use the question-mark glyph. Codes 136–141 provide progressively filled block
/// glyphs.</remarks>
public static class VfdRomA
{
	private static readonly Dictionary<byte, byte[]> Glyphs = CreateGlyphs();
	private static readonly byte[] MissingGlyph = Glyphs[ ( byte )'?' ];

	/// <summary>
	/// Gets the pixel rows for the specified glyph.
	/// </summary>
	/// <param name="code">The glyph code.</param>
	/// <returns>The glyph's pixel rows, or the missing-glyph rows if the code is not found.</returns>
	public static ReadOnlySpan<byte> GetRows( byte code ) =>
		Glyphs.TryGetValue( code, out var rows ) ? rows : MissingGlyph;

	/// <summary>
	/// Creates glyph definitions for supported characters.
	/// </summary>
	/// <remarks>Includes printable ASCII characters and custom bar-graph glyphs.</remarks>
	/// <returns>A dictionary mapping character codes to their 5-by-7 glyph data.</returns>
	private static Dictionary<byte, byte[]> CreateGlyphs()
	{
		var glyphs = new Dictionary<byte, byte[]>();

		Add( glyphs, ' ', "00000/00000/00000/00000/00000/00000/00000" );

		Add( glyphs, '0', "01110/10001/10011/10101/11001/10001/01110" );
		Add( glyphs, '1', "00100/01100/00100/00100/00100/00100/01110" );
		Add( glyphs, '2', "01110/10001/00001/00010/00100/01000/11111" );
		Add( glyphs, '3', "11110/00001/00001/01110/00001/00001/11110" );
		Add( glyphs, '4', "00010/00110/01010/10010/11111/00010/00010" );
		Add( glyphs, '5', "11111/10000/10000/11110/00001/00001/11110" );
		Add( glyphs, '6', "01110/10000/10000/11110/10001/10001/01110" );
		Add( glyphs, '7', "11111/00001/00010/00100/01000/01000/01000" );
		Add( glyphs, '8', "01110/10001/10001/01110/10001/10001/01110" );
		Add( glyphs, '9', "01110/10001/10001/01111/00001/00001/01110" );

		Add( glyphs, 'A', "01110/10001/10001/11111/10001/10001/10001" );
		Add( glyphs, 'B', "11110/10001/10001/11110/10001/10001/11110" );
		Add( glyphs, 'C', "01111/10000/10000/10000/10000/10000/01111" );
		Add( glyphs, 'D', "11110/10001/10001/10001/10001/10001/11110" );
		Add( glyphs, 'E', "11111/10000/10000/11110/10000/10000/11111" );
		Add( glyphs, 'F', "11111/10000/10000/11110/10000/10000/10000" );
		Add( glyphs, 'G', "01111/10000/10000/10111/10001/10001/01111" );
		Add( glyphs, 'H', "10001/10001/10001/11111/10001/10001/10001" );
		Add( glyphs, 'I', "01110/00100/00100/00100/00100/00100/01110" );
		Add( glyphs, 'J', "00111/00010/00010/00010/00010/10010/01100" );
		Add( glyphs, 'K', "10001/10010/10100/11000/10100/10010/10001" );
		Add( glyphs, 'L', "10000/10000/10000/10000/10000/10000/11111" );
		Add( glyphs, 'M', "10001/11011/10101/10101/10001/10001/10001" );
		Add( glyphs, 'N', "10001/11001/10101/10011/10001/10001/10001" );
		Add( glyphs, 'O', "01110/10001/10001/10001/10001/10001/01110" );
		Add( glyphs, 'P', "11110/10001/10001/11110/10000/10000/10000" );
		Add( glyphs, 'Q', "01110/10001/10001/10001/10101/10010/01101" );
		Add( glyphs, 'R', "11110/10001/10001/11110/10100/10010/10001" );
		Add( glyphs, 'S', "01111/10000/10000/01110/00001/00001/11110" );
		Add( glyphs, 'T', "11111/00100/00100/00100/00100/00100/00100" );
		Add( glyphs, 'U', "10001/10001/10001/10001/10001/10001/01110" );
		Add( glyphs, 'V', "10001/10001/10001/10001/10001/01010/00100" );
		Add( glyphs, 'W', "10001/10001/10001/10101/10101/10101/01010" );
		Add( glyphs, 'X', "10001/10001/01010/00100/01010/10001/10001" );
		Add( glyphs, 'Y', "10001/10001/01010/00100/00100/00100/00100" );
		Add( glyphs, 'Z', "11111/00001/00010/00100/01000/10000/11111" );

		Add( glyphs, 'a', "00000/00000/01110/00001/01111/10001/01111" );
		Add( glyphs, 'b', "10000/10000/10110/11001/10001/10001/11110" );
		Add( glyphs, 'c', "00000/00000/01111/10000/10000/10000/01111" );
		Add( glyphs, 'd', "00001/00001/01101/10011/10001/10001/01111" );
		Add( glyphs, 'e', "00000/00000/01110/10001/11111/10000/01110" );
		Add( glyphs, 'f', "00110/01001/01000/11100/01000/01000/01000" );
		Add( glyphs, 'g', "00000/01111/10001/10001/01111/00001/01110" );
		Add( glyphs, 'h', "10000/10000/10110/11001/10001/10001/10001" );
		Add( glyphs, 'i', "00100/00000/01100/00100/00100/00100/01110" );
		Add( glyphs, 'j', "00010/00000/00110/00010/00010/10010/01100" );
		Add( glyphs, 'k', "10000/10000/10010/10100/11000/10100/10010" );
		Add( glyphs, 'l', "01100/00100/00100/00100/00100/00100/01110" );
		Add( glyphs, 'm', "00000/00000/11010/10101/10101/10101/10101" );
		Add( glyphs, 'n', "00000/00000/10110/11001/10001/10001/10001" );
		Add( glyphs, 'o', "00000/00000/01110/10001/10001/10001/01110" );
		Add( glyphs, 'p', "00000/11110/10001/10001/11110/10000/10000" );
		Add( glyphs, 'q', "00000/01111/10001/10001/01111/00001/00001" );
		Add( glyphs, 'r', "00000/00000/10110/11001/10000/10000/10000" );
		Add( glyphs, 's', "00000/00000/01111/10000/01110/00001/11110" );
		Add( glyphs, 't', "01000/01000/11100/01000/01000/01001/00110" );
		Add( glyphs, 'u', "00000/00000/10001/10001/10001/10011/01101" );
		Add( glyphs, 'v', "00000/00000/10001/10001/10001/01010/00100" );
		Add( glyphs, 'w', "00000/00000/10001/10001/10101/10101/01010" );
		Add( glyphs, 'x', "00000/00000/10001/01010/00100/01010/10001" );
		Add( glyphs, 'y', "00000/10001/10001/10001/01111/00001/01110" );
		Add( glyphs, 'z', "00000/00000/11111/00010/00100/01000/11111" );

		Add( glyphs, '!', "00100/00100/00100/00100/00100/00000/00100" );
		Add( glyphs, '"', "01010/01010/01010/00000/00000/00000/00000" );
		Add( glyphs, '#', "01010/11111/01010/01010/11111/01010/00000" );
		Add( glyphs, '$', "00100/01111/10100/01110/00101/11110/00100" );
		Add( glyphs, '%', "11001/11010/00100/01000/10110/00110/00000" );
		Add( glyphs, '&', "01100/10010/10100/01000/10101/10010/01101" );
		Add( glyphs, '\'', "00100/00100/01000/00000/00000/00000/00000" );
		Add( glyphs, '(', "00010/00100/01000/01000/01000/00100/00010" );
		Add( glyphs, ')', "01000/00100/00010/00010/00010/00100/01000" );
		Add( glyphs, '*', "00000/00100/10101/01110/10101/00100/00000" );
		Add( glyphs, '+', "00000/00100/00100/11111/00100/00100/00000" );
		Add( glyphs, ',', "00000/00000/00000/00000/00110/00100/01000" );
		Add( glyphs, '-', "00000/00000/00000/11111/00000/00000/00000" );
		Add( glyphs, '.', "00000/00000/00000/00000/00000/00110/00110" );
		Add( glyphs, '/', "00001/00010/00010/00100/01000/01000/10000" );
		Add( glyphs, ':', "00000/00110/00110/00000/00110/00110/00000" );
		Add( glyphs, ';', "00000/00110/00110/00000/00110/00100/01000" );
		Add( glyphs, '<', "00010/00100/01000/10000/01000/00100/00010" );
		Add( glyphs, '=', "00000/00000/11111/00000/11111/00000/00000" );
		Add( glyphs, '>', "01000/00100/00010/00001/00010/00100/01000" );
		Add( glyphs, '?', "01110/10001/00001/00010/00100/00000/00100" );
		Add( glyphs, '@', "01110/10001/10111/10101/10111/10000/01110" );
		Add( glyphs, '[', "01110/01000/01000/01000/01000/01000/01110" );
		Add( glyphs, '\\', "10000/01000/01000/00100/00010/00010/00001" );
		Add( glyphs, ']', "01110/00010/00010/00010/00010/00010/01110" );
		Add( glyphs, '^', "00100/01010/10001/00000/00000/00000/00000" );
		Add( glyphs, '_', "00000/00000/00000/00000/00000/00000/11111" );
		Add( glyphs, '`', "01000/00100/00010/00000/00000/00000/00000" );
		Add( glyphs, '{', "00010/00100/00100/01000/00100/00100/00010" );
		Add( glyphs, '|', "00100/00100/00100/00100/00100/00100/00100" );
		Add( glyphs, '}', "01000/00100/00100/00010/00100/00100/01000" );
		Add( glyphs, '~', "00000/00000/01001/10110/00000/00000/00000" );

		// Add more glyphs needed for the VFD character set.

		Add( glyphs, 'Ä', "01010/00000/01110/10001/10001/11111/10001" ); // ROM Code: 1110 0000
		Add( glyphs, 'ä', "01010/00000/01110/10001/10001/11111/10001" ); // ROM Code: 1110 1101
		Add( glyphs, 'Ö', "01010/00000/01110/10001/10001/10001/01110" ); // ROM Code: 1110 0000
		Add( glyphs, 'ö', "01010/00000/01110/10001/10001/10001/01110" ); // ROM Code: 1110 0000
		Add( glyphs, 'Ü', "01010/00000/10001/10001/10001/10001/01110" ); // ROM Code: 1111 0011
		Add( glyphs, 'ü', "01010/00000/10001/10001/10001/10001/01110" ); // ROM Code: 1111 0011
		Add( glyphs, '°', "00000/01110/10001/10001/10001/01110/00000" ); // ROM Code: 1001 0101

		Add( glyphs, '\u0088', "00000/00000/00000/00000/00000/00000/11111" );
		Add( glyphs, '\u0089', "00000/00000/00000/00000/00000/11111/11111" );
		Add( glyphs, '\u008A', "00000/00000/00000/00000/11111/11111/11111" );
		Add( glyphs, '\u008B', "00000/00000/00000/11111/11111/11111/11111" );
		Add( glyphs, '\u008C', "00000/00000/11111/11111/11111/11111/11111" );
		Add( glyphs, '\u008D', "00000/11111/11111/11111/11111/11111/11111" );

		return glyphs;
	}

	/// <summary>
	/// Adds a character glyph to the collection using its 5-by-7 bitmap.
	/// </summary>
	/// <param name="glyphs">The collection to which the glyph is added, keyed by the character's byte value.</param>
	/// <param name="character">The character represented by the glyph.</param>
	/// <param name="rows">The glyph bitmap as seven slash-separated rows of five characters; each '1' marks a set pixel.</param>
	/// <exception cref="InvalidOperationException">The bitmap does not contain exactly seven rows or any row does not contain exactly five characters.</exception>
	private static void Add( Dictionary<byte, byte[]> glyphs, char character, string rows )
	{
		var rowTexts = rows.Split( '/' );

		if( rowTexts.Length != 7 )
			throw new InvalidOperationException( $"Glyph U+{( int )character:X4} must have seven rows." );

		var bitmap = new byte[ 7 ];

		for( var y = 0; y < 7; y++ )
		{
			if( rowTexts[ y ].Length != 5 )
				throw new InvalidOperationException( $"Glyph U+{( int )character:X4} must have five columns." );

			for( var x = 0; x < 5; x++ )
			{
				if( rowTexts[ y ][ x ] == '1' )
					bitmap[ y ] |= ( byte )( 1 << ( 4 - x ) );
			}
		}

		glyphs.Add( ( byte )character, bitmap );
	}
}

/// <summary>
/// Displays a character from the VFD character ROM using separate brushes for illuminated and unilluminated segments.
/// </summary>
public sealed class VfdCharacterControl : Control
{
	/// <summary>
	/// Identifies the styled property for the character code.
	/// </summary>
	public static readonly StyledProperty<byte> CharacterCodeProperty =
		AvaloniaProperty.Register<VfdCharacterControl, byte>( nameof( CharacterCode ) );

	/// <summary>
	/// Identifies the styled property for the brush used to render illuminated segments.
	/// </summary>
	public static readonly StyledProperty<IBrush> OnBrushProperty =
		AvaloniaProperty.Register<VfdCharacterControl, IBrush>( nameof( OnBrush ), Brushes.LightGreen );

	/// <summary>
	/// Identifies the styled property for the brush used to render unilluminated segments.
	/// </summary>
	public static readonly StyledProperty<IBrush> OffBrushProperty =
		AvaloniaProperty.Register<VfdCharacterControl, IBrush>( nameof( OffBrush ), Brushes.DarkGreen );

	/// <summary>
	/// Gets or sets the character code.
	/// </summary>
	public byte CharacterCode
	{
		get => GetValue( CharacterCodeProperty );
		set => SetValue( CharacterCodeProperty, value );
	}

	public IBrush OnBrush
	{
		get => GetValue( OnBrushProperty );
		set => SetValue( OnBrushProperty, value );
	}

	public IBrush OffBrush
	{
		get => GetValue( OffBrushProperty );
		set => SetValue( OffBrushProperty, value );
	}

	/// <summary>
	/// Renders the character glyph within the control's bounds.
	/// </summary>
	/// <remarks>Draws the glyph selected by the character code using the configured on and off brushes.</remarks>
	/// <param name="context">The drawing context used to render the control.</param>
	public override void Render( DrawingContext context )
	{
		base.Render( context );

		VfdMatrixDrawing.DrawGlyph( context, VfdRomA.GetRows( CharacterCode ), Bounds, OnBrush, OffBrush );
	}

	/// <summary>
	/// Updates the control's visual representation when a relevant property changes.
	/// </summary>
	/// <param name="change">The property change information.</param>
	protected override void OnPropertyChanged( AvaloniaPropertyChangedEventArgs change )
	{
		base.OnPropertyChanged( change );

		if( change.Property == CharacterCodeProperty || change.Property == OnBrushProperty || change.Property == OffBrushProperty )
			InvalidateVisual();
	}
}

/// <summary>
/// A control that renders a two-line, 16-character VFD display.
/// </summary>
/// <remarks>Characters not supported by the display are shown as question marks. Unused character positions are
/// blank.</remarks>
public sealed class Vfd16x2Control : Control
{
	public static readonly StyledProperty<string> Line1Property =
		AvaloniaProperty.Register<Vfd16x2Control, string>( nameof( Line1 ), string.Empty );

	public static readonly StyledProperty<string> Line2Property =
		AvaloniaProperty.Register<Vfd16x2Control, string>( nameof( Line2 ), string.Empty );

	public static readonly StyledProperty<IBrush> OnBrushProperty =
		AvaloniaProperty.Register<Vfd16x2Control, IBrush>( nameof( OnBrush ), Brushes.LightGreen );

	public static readonly StyledProperty<IBrush> OffBrushProperty =
		AvaloniaProperty.Register<Vfd16x2Control, IBrush>( nameof( OffBrush ), Brushes.DarkGreen );

	public string Line1
	{
		get => GetValue( Line1Property );
		set => SetValue( Line1Property, value );
	}

	public string Line2
	{
		get => GetValue( Line2Property );
		set => SetValue( Line2Property, value );
	}

	public IBrush OnBrush
	{
		get => GetValue( OnBrushProperty );
		set => SetValue( OnBrushProperty, value );
	}

	public IBrush OffBrush
	{
		get => GetValue( OffBrushProperty );
		set => SetValue( OffBrushProperty, value );
	}

	/// <summary>
	/// Renders the two-line VFD matrix within the control's bounds.
	/// </summary>
	/// <remarks>The matrix is scaled to fit the available bounds and centered. No matrix is drawn when the
	/// calculated cell size is zero or less.</remarks>
	/// <param name="context">The drawing context used to render the matrix.</param>
	public override void Render( DrawingContext context )
	{
		base.Render( context );

		const int columns = 16;
		const int rows = 2;

		var pitch = Math.Min( Bounds.Width / ( columns * 6 ), Bounds.Height / ( rows * 8 ) );

		if( pitch <= 0 )
			return;

		var left = ( Bounds.Width - columns * 6 * pitch ) / 2;
		var top = ( Bounds.Height - rows * 8 * pitch ) / 2;

		DrawLine( context, Line1, 0, left, top, pitch );
		DrawLine( context, Line2, 1, left, top, pitch );
	}

	/// <summary>
	/// Updates the control's visual when a line or brush property changes.
	/// </summary>
	/// <param name="change">The property change event data.</param>
	protected override void OnPropertyChanged( AvaloniaPropertyChangedEventArgs change )
	{
		base.OnPropertyChanged( change );

		if( change.Property == Line1Property || change.Property == Line2Property ||
			change.Property == OnBrushProperty || change.Property == OffBrushProperty )
			InvalidateVisual();
	}

	/// <summary>
	/// Draws a line of text as glyphs.
	/// </summary>
	/// <remarks>Up to 16 characters are drawn. Characters with values greater than 255 are rendered as question
	/// marks; unused columns are rendered as spaces.</remarks>
	/// <param name="context">The drawing surface on which to render the glyphs.</param>
	/// <param name="text">The text to draw; null is treated as an empty string.</param>
	/// <param name="line">The line index used to determine the vertical position.</param>
	/// <param name="left">The left coordinate of the line.</param>
	/// <param name="top">The top coordinate of the line.</param>
	/// <param name="pitch">The scale factor applied to glyph dimensions and spacing.</param>
	private void DrawLine( DrawingContext context, string? text, int line, double left, double top, double pitch )
	{
		text ??= string.Empty;

		for( var column = 0; column < 16; column++ )
		{
			var code = column < text.Length && text[ column ] <= byte.MaxValue ? ( byte )text[ column ] : ( byte )' ';

			if( column < text.Length && text[ column ] > byte.MaxValue )
				code = ( byte )'?';

			var origin = new Point( left + column * 6 * pitch, top + line * 8 * pitch );

			VfdMatrixDrawing.DrawGlyph( context,
				VfdRomA.GetRows( code ), new Rect( origin, new Size( 5 * pitch, 7 * pitch ) ), OnBrush, OffBrush, pitch );
		}
	}
}

/// <summary>
/// Provides drawing support for 5-by-7 VFD glyphs.
/// </summary>
/// <remarks>Glyph rows are centered within the supplied bounds and rendered using separate brushes for
/// illuminated and unilluminated cells. Cell pitch defaults to the smaller of one-sixth of the bounds width and
/// one-eighth of the bounds height.</remarks>
internal static class VfdMatrixDrawing
{
	public static void DrawGlyph( DrawingContext context, ReadOnlySpan<byte> rows, Rect bounds, IBrush onBrush, IBrush offBrush, double? cellPitch = null )
	{
		var pitch = cellPitch ?? Math.Min( bounds.Width / 6, bounds.Height / 8 );

		if( pitch <= 0 )
			return;

		var dotGap = Math.Max( 0.5, pitch * 0.16 );
		var dotSize = Math.Max( 0, pitch - dotGap );
		var glyphWidth = 5 * pitch;
		var glyphHeight = 7 * pitch;
		var left = bounds.X + ( bounds.Width - glyphWidth ) / 2;
		var top = bounds.Y + ( bounds.Height - glyphHeight ) / 2;

		for( var y = 0; y < 7; y++ )
		{
			for( var x = 0; x < 5; x++ )
			{
				var brush = ( rows[ y ] & ( 1 << ( 4 - x ) ) ) != 0 ? onBrush : offBrush;
				var dot = new Rect( left + x * pitch + dotGap / 2, top + y * pitch + dotGap / 2, dotSize, dotSize );

				context.FillRectangle( brush, dot );
			}
		}
	}
}
