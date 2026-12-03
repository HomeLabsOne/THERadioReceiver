using System;
using System.Diagnostics;
using GHIElectronics.TinyCLR.Pins;
using GHIElectronics.TinyCLR.Devices.Gpio;
using GHIElectronics.TinyCLR.Devices.Spi;
using GHIElectronics.TinyCLR.Devices.Network;

namespace THERadioReceiver
{
	public sealed partial class Ethernet( 
		Chassis chassis,
		int chipSelectPinId,
		int interruptPinId,
		int resetPinId,
		EthernetNetworkInterfaceSettings ethernetNetworkInterfaceSettings,
		string spiApiName = SC20100.SpiBus.Spi4,
		string spiGpioApiName = SC20100.GpioPin.Id,
		string networkControllerName = SC20100.NetworkController.Enc28j60
	)
	{
		public Chassis Chassis { get; private set; } = chassis;

		private NetworkController networkController = null!;

		public void Initialize()
		{
			GpioController gpioController = Chassis.Board.GpioController;
			networkController = NetworkController.FromName( networkControllerName );

			var spiSettings = new SpiConnectionSettings
			{
				ChipSelectLine = gpioController.OpenPin( chipSelectPinId ),
				ClockFrequency = 4_000_000,
				Mode = SpiMode.Mode0,
				ChipSelectType = SpiChipSelectType.Gpio,
				ChipSelectHoldTime = TimeSpan.FromTicks( 10 ),
				ChipSelectSetupTime = TimeSpan.FromTicks( 10 ),
			};

			var communicationSettings = new SpiNetworkCommunicationInterfaceSettings
			{
				SpiApiName = spiApiName,
				GpioApiName = spiGpioApiName,
				SpiSettings = spiSettings,
				InterruptPin = gpioController.OpenPin( interruptPinId ),
				InterruptEdge = GpioPinEdge.FallingEdge,
				InterruptDriveMode = GpioPinDriveMode.InputPullUp,
				ResetPin = gpioController.OpenPin( resetPinId ),
				ResetActiveState = GpioPinValue.Low,
			};

			networkController.SetInterfaceSettings( ethernetNetworkInterfaceSettings );
			networkController.SetCommunicationInterfaceSettings( communicationSettings );
			networkController.NetworkAddressChanged += NetworkController_NetworkAddressChanged;
			networkController.NetworkLinkConnectedChanged += NetworkController_NetworkLinkConnectedChanged;
			networkController.Enable();
			networkController.SetAsDefaultController();
			Debug.WriteLine( "Ethernet controller enabled; link connected: " + networkController.GetLinkConnected() );
		}

		private void NetworkController_NetworkLinkConnectedChanged( NetworkController sender, NetworkLinkConnectedChangedEventArgs e )
		{
			Debug.WriteLine( "Network link connected changed: " + e.Connected );
		}

		private void NetworkController_NetworkAddressChanged( NetworkController sender, NetworkAddressChangedEventArgs e )
		{
			Debug.WriteLine( "Network address changed: " + e.Timestamp.ToString() );
		}
	}
}