// Program.cs
//
// Entry point for the THERadioReceiver.Server application.
// This file configures and starts the ASP.NET Core web application, sets up SignalR for real-time communication,
// configures CORS, and defines several HTTP endpoints for monitoring and debugging the SyncHub state.
//
// Key Features:
// - SignalR hub at /sync for real-time pin state updates and event broadcasting.
// - CORS policy allowing any origin, header, and method, with credentials support.
// - Endpoints for retrieving current pin state (/sync/state), hub info (/sync/info), and available routes (/debug/routes).
// - HTML-based live monitor at /sync/monitor, which displays the current pin snapshot and recent events, and subscribes to live updates via SignalR.
// - HubInvocationLogFilter logs all SignalR hub method invocations and failures for monitoring and debugging purposes.

using System.Text;
using THERadioReceiver.Common.Relay;
using THERadioReceiver.Common.Services;
using THERadioReceiver.Server.Api;
using Microsoft.AspNetCore.SignalR;

var builder = WebApplication.CreateBuilder( args );

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Configure SignalR with a custom invocation log filter and JSON protocol settings.
builder.Services
	.AddSignalR( options =>
	{
		options.AddFilter<HubInvocationLogFilter>();
	} )
	.AddJsonProtocol( options =>
	{
		options.PayloadSerializerOptions.PropertyNamingPolicy = null;
		options.PayloadSerializerOptions.DictionaryKeyPolicy = null;
	} );

// Register the custom SignalR invocation log filter as a singleton.
builder.Services.AddSingleton<HubInvocationLogFilter>();

// Configure CORS to allow any origin, header, and method, with credentials.
builder.Services.AddCors( options =>
{
	options.AddDefaultPolicy( policy =>
	{
		policy
			.AllowAnyHeader()
			.AllowAnyMethod()
			.AllowCredentials()
			.WithExposedHeaders( "X-Fm-State-Received-At" )
			.SetIsOriginAllowed( _ => true );
	} );
} );

// Persisted state store (single instance)
builder.Services.AddSingleton<SyncStateStore>();
builder.Services.AddSingleton<FmRadioStateStore>();

var app = builder.Build();

// Load persisted state once on startup
{
	var store = app.Services.GetRequiredService<SyncStateStore>();
	await store.LoadAsync();
}

app.UseHttpsRedirection();
app.UseCors();

app.UseSwagger();
app.UseSwaggerUI();

// Endpoint: Returns a basic status message with the current server time.
app.MapGet( "/", () => "THERadioReceiver IoT " + DateTime.Now.ToString() );

app.MapPost( "/api/fm/state", ( FmRadioState state, FmRadioStateStore store ) =>
{
	if( !state.IsValid() )
		return Results.BadRequest( new { error = "Invalid FM state." } );

	store.Set( state );
	return Results.NoContent();
} );

app.MapGet( "/api/fm/state", ( HttpContext context, FmRadioStateStore store ) =>
{
	context.Response.Headers.CacheControl = "no-store";
	var (state, receivedAt) = store.Get();
	if( state is null )
		return Results.NoContent();

	context.Response.Headers[ "X-Fm-State-Received-At" ] = receivedAt.ToString( "O" );
	return Results.Json( state, new System.Text.Json.JsonSerializerOptions { PropertyNamingPolicy = null } );
} );

// Endpoint: Returns a list of all registered routes for debugging purposes.
app.MapGet( "/debug/routes", ( EndpointDataSource ds ) =>
{
	var sb = new StringBuilder();
	foreach( var ep in ds.Endpoints )
	{
		sb.AppendLine( ( ep.DisplayName ?? "<no-name>" ) + " -> " + ep.ToString() );
	}
	return Results.Text( sb.ToString(), "text/plain; charset=utf-8" );
} );

// Start the web application.
app.Run();

/// <summary>
/// SignalR hub filter that logs all hub method invocations and failures to the SyncHub event log.
/// </summary>
internal sealed class HubInvocationLogFilter : IHubFilter
{
	public async ValueTask<object?> InvokeMethodAsync(
		HubInvocationContext invocationContext,
		Func<HubInvocationContext, ValueTask<object?>> next )
	{
		try
		{
			var id = invocationContext.Context.ConnectionId ?? "unknown";
			var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
			SyncHub.EnqueueEvent( new SyncHub.SyncEvent( now, id, $"Invoke:{invocationContext.HubMethodName}", true ) );

			return await next( invocationContext );
		}
		catch( Exception ex )
		{
			var id = invocationContext.Context.ConnectionId ?? "unknown";
			var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
			SyncHub.EnqueueEvent( new SyncHub.SyncEvent( now, id, $"InvokeFail:{invocationContext.HubMethodName}:{ex.GetType().Name}", false ) );
			throw;
		}
	}
}


