using Android.App;
using Android.Content.PM;
using Avalonia;
using Avalonia.Android;

namespace THERadioReceiver.Portal.Android;

[Activity(
	Label = "THE Radio Receiver",
	Theme = "@style/MyTheme.NoActionBar",
	Icon = "@drawable/homelabsone",
	MainLauncher = true,
	ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode )]
public class MainActivity : AvaloniaMainActivity
{
}
