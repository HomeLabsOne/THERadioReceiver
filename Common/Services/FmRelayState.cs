using System.Text.Json.Serialization;

namespace THERadioReceiver.Common.Services;

public sealed class FmRelayState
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

[JsonSerializable( typeof( FmRelayState ) )]
internal partial class FmRelayJsonContext : JsonSerializerContext;
