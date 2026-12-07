using System.Buffers.Binary;
using THERadioReceiver.Portal.Linux.Endpoint;

var token = new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 };
byte[] Packet(DateTimeOffset time)
{
	var packet = new byte[48];
	packet[0] = 0x24;
	packet[1] = 3;
	token.CopyTo(packet, 24);
	var seconds = (ulong)(time.ToUnixTimeSeconds() + 2208988800L);
	BinaryPrimitives.WriteUInt32BigEndian(packet.AsSpan(40), (uint)(seconds & uint.MaxValue));
	return packet;
}
void Check(DateTimeOffset expected)
{
	if (TimeSynchronization.ParseResponse(Packet(expected), token) != expected)
		throw new Exception($"Timestamp did not round-trip: {expected:O}");
}
void Reject(byte[] packet)
{
	try { TimeSynchronization.ParseResponse(packet, token); }
	catch (InvalidDataException) { return; }
	throw new Exception("Invalid NTP packet was accepted");
}
Check(new DateTimeOffset(2026, 12, 7, 22, 0, 0, TimeSpan.Zero));
Check(new DateTimeOffset(2040, 1, 1, 0, 0, 0, TimeSpan.Zero));
Reject(new byte[47]);
var packet = Packet(DateTimeOffset.Parse("2026-12-07T22:00:00Z"));
packet[24] ^= 1; Reject(packet);
packet = Packet(DateTimeOffset.Parse("2026-12-07T22:00:00Z"));
packet[0] = 0xe4; Reject(packet);
packet = Packet(DateTimeOffset.Parse("2026-12-07T22:00:00Z"));
packet[1] = 0; Reject(packet);
packet = Packet(DateTimeOffset.Parse("2026-12-07T22:00:00Z"));
packet[0] = 0x23; Reject(packet);
Console.WriteLine("NTP timestamp and invalid response checks passed.");
