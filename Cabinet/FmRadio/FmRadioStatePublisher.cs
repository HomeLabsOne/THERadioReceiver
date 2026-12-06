using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using System.Threading;

namespace THERadioReceiver
{
	// <summary>Posts the most recent FM state without blocking the radio or its displays.</summary>
	/// <summary>
	/// Publishes the latest FM radio display state to an HTTP endpoint without blocking the radio or its displays.
	/// </summary>
	/// <remarks>State updates are sent asynchronously as JSON POST requests. Intermediate updates may be coalesced
	/// so that only the latest state is sent.</remarks>
	public sealed class FmRadioStatePublisher : IFmRadioDisplayRenderer
	{
		private const int SendIntervalMilliseconds = 5000;
		/// <summary>
		/// Base64-encoded ISRG Root X1 certificate for relay trust validation.
		/// </summary>
		/// <remarks>SHA-256 fingerprint: 96bcec06264976f37460779acf28c5a7cfe8a3c0aae11a8ffcee05c0bddf08c6.</remarks>
		private const string RelayRootCertificate =
			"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" +
			"m+kXQ99b21/+jh5Xos1AnX5iItreGCc=";
		private readonly string endpoint;
		private readonly object sync = new();
		private readonly AutoResetEvent stateAvailable = new( false );
		private FmRadioDisplayState latestState = null!;
		private int stateVersion;

		/// <summary>
		/// Initializes an FM radio state publisher.
		/// </summary>
		/// <param name="endpoint">The endpoint to which FM radio state is published.</param>
		/// <exception cref="ArgumentException">Thrown when <paramref name="endpoint"/> is null or empty.</exception>
		public FmRadioStatePublisher( string endpoint )
		{
			if( string.IsNullOrEmpty( endpoint ) ) 
				throw new ArgumentException( "An FM state endpoint is required.", nameof( endpoint ) );

			this.endpoint = endpoint;

			new Thread( SendWorker )
			{
				Priority = ThreadPriority.Lowest
			}.Start();
		}

		/// <summary>
		/// Publishes the latest FM radio display state and signals that an update is available.
		/// </summary>
		/// <param name="state">The display state to publish.</param>
		public void Update( FmRadioDisplayState state )
		{
			lock( sync )
			{
				latestState = state;
				stateVersion++;
			}

			stateAvailable.Set();
		}


		public void ShowSeek( ushort frequency ) { }
		public void ShowSeekResult( string message ) { }
		public void Reset() { }

		/// <summary>
		/// Continuously sends the latest FM radio display state to the configured endpoint as JSON.
		/// </summary>
		/// <remarks>Delivery failures are written to the debug output, and sending continues.</remarks>
		private void SendWorker()
		{
			stateAvailable.WaitOne();

			int lastVersion = 0;

			while( true )
			{
				FmRadioDisplayState state;
				int version;

				lock( sync )
				{
					state = latestState;
					version = stateVersion;
				}

				if( version == lastVersion )
				{
					Thread.Sleep( SendIntervalMilliseconds );
					continue;
				}

				lastVersion = version;

				try
				{
					byte[] body = new JsonSerializer().Serialize( state );

					using HttpWebRequest request = ( HttpWebRequest )WebRequest.Create( endpoint );

					request.Method = "POST";
					request.ContentType = "application/json";
					request.ContentLength = body.Length;
					request.AllowAutoRedirect = false;
					request.KeepAlive = false;
					request.Timeout = 5000;
					request.ReadWriteTimeout = 5000;
				
					if( request.RequestUri.Scheme == "https" )
					{
						request.HttpsAuthentCerts = [ new X509Certificate( Convert.FromBase64String( RelayRootCertificate ) ) ];
						request.SslVerification = SslVerification.Required;
					}

					using( Stream stream = request.GetRequestStream() )
					{
						stream.Write( body, 0, body.Length );
					}

					using HttpWebResponse response = ( HttpWebResponse )request.GetResponse();

					if( ( int )response.StatusCode < 200 || ( int )response.StatusCode >= 300 )
						throw new InvalidOperationException( "Unexpected FM state HTTP status: " + response.StatusCode );
				}
				catch( Exception ex )
				{
					Debug.WriteLine( "FM state delivery failed: " + ex.ToString() );
				}

				Thread.Sleep( SendIntervalMilliseconds );
			}
		}
	}
}
