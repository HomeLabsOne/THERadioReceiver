using System;
using System.Diagnostics;
using System.Threading;

namespace THERadioReceiver
{
	/// <summary>
	/// Creates and initializes the components that make up the radio receiver chassis.
	/// </summary>
	public sealed class Chassis : IDisposable
	{
		/// <summary>
		/// Gets the receiver's main board.
		/// </summary>
		public Board Board { get; private set; } = null!;

		/// <summary>
		/// Gets the receiver's control front panel.
		/// </summary>
		public Panel Panel { get; private set; } = null!;

		/// <summary>
		/// Gets the FM radio component.
		/// </summary>
		public FmRadio FMRadio { get; private set; } = null!;

		/// <summary>
		/// Gets the web radio component.
		/// </summary>
		public WebRadio WebRadio { get; private set; } = null!;

		/// <summary>
		/// Gets the audio system component.
		/// </summary>
		public AudioSystem AudioSystem { get; private set; } = null!;

		/// <summary>
		/// Gets the Ethernet interface associated with the chassis.
		/// </summary>
		public Ethernet Ethernet { get; private set; } = null!;

		/// <summary>
		/// Gets the settings for this instance.
		/// </summary>
		public Settings Settings { get; private set; } = null!;

		/// <summary>
		/// Gets the storage associated with the chassis.
		/// </summary>
		public Storage Storage { get; private set; } = null!;

		/// <summary>Creates the chassis using the configured physical storage locations.</summary>
		public Chassis() : this( null! )
		{
		}

		/// <summary>Creates the chassis with independent, injectable storage locations.</summary>
		public Chassis( Storage storage )
		{
			Storage = storage;
			Board = new();
			Panel = new( this );
			FMRadio = new( this );
			WebRadio = new( this );
			AudioSystem = new( this );

			Initialize();
		}

		/// <summary>
		/// Initializes each chassis component.
		/// </summary>
		private void Initialize()
		{
			Board.Initialize();
			Storage ??= Storage.CreateDefault( Board.I2cController );
			Settings = new Settings( new Persistence( Storage.North, new BsonSerializer() ) );
			Settings.Load();
			Ethernet = new Ethernet( this, Board.ControllerPin.EthernetCS, Board.ControllerPin.EthernetINT,
				Board.ControllerPin.EthernetReset, Settings.EthernetSettings );
			Panel.Initialize();
			FMRadio.Initialize();
			Panel.StartEncoder();
			WebRadio.Initialize();
			AudioSystem.Initialize();
			new Thread( InitializeEthernet ) { Priority = ThreadPriority.Lowest }.Start();
		}

		private void InitializeEthernet()
		{
			try
			{
				Ethernet.Initialize();
			}
			catch( Exception ex )
			{
				Debug.WriteLine( "Ethernet initialization failed: " + ex.ToString() );
			}
		}

		public void Dispose()
		{
			Storage.Dispose();
		}
	}
}