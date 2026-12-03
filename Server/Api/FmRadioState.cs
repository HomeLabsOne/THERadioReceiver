namespace THERadioReceiver.Server.Api;

/// <summary>FM display information reported by the receiver.</summary>
public sealed class FmRadioState
{
	public required ushort Frequency { get; init; }
	public required int SignalLevel { get; init; }
	public required int SignalPercent { get; init; }
	public required bool IsTuned { get; init; }
	public required bool IsStereo { get; init; }
	public required bool HasRdsInfo { get; init; }
	public required string StationName { get; init; }
	public required string ProgramType { get; init; }
	public required string RadioText { get; init; }
	public required string Region { get; init; }
	public required bool TrafficProgram { get; init; }
	public required bool TrafficAnnouncement { get; init; }

	public bool IsValid() => SignalLevel is >= 0 and <= 6 && SignalPercent is >= 0 and <= 100
		&& StationName is not null && ProgramType is not null && RadioText is not null && Region is not null;
}

/// <summary>Stores the last FM state in memory.</summary>
public sealed class FmRadioStateStore
{
	private readonly object sync = new();
	private FmRadioState? state;
	private DateTimeOffset receivedAt;

	public void Set( FmRadioState value )
	{
		lock( sync )
		{
			state = value;
			receivedAt = DateTimeOffset.UtcNow;
		}
	}

	public (FmRadioState? State, DateTimeOffset ReceivedAt) Get()
	{
		lock( sync )
		{
			return (state, receivedAt);
		}
	}
}
