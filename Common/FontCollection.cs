using System;
using Avalonia.Media.Fonts;

namespace THERadioReceiver.Common
{
	public sealed class FontCollection : EmbeddedFontCollection
	{
		public FontCollection() : base(
			new Uri( "fonts:THERadioReceiverFonts", UriKind.Absolute ),
			new Uri( "avares://THERadioReceiver.Common/Assets/Fonts", UriKind.Absolute ) )
		{
		}
	}
}
