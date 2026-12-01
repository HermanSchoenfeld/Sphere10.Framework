# Frames

Decodes the headers of a captured network frame: the link layer, the IPv4 or IPv6 header and the TCP or UDP header. It reads what a packet capture holds, such as the packets of a [PCAPNG](../Pcapng/README.md) file, and reassembles and decrypts nothing.

`Tools.Network.DecodeFrame(linkType, bytes)` returns a `NetworkFrame` with every layer it read. The link type, as pcap and PCAPNG number it, says what the frame begins with: an Ethernet header with up to two VLAN tags, an IEEE 802.11 data frame whose payload follows an LLC/SNAP header, or a raw IPv4 or IPv6 packet. The frame then holds the hardware addresses, the EtherType, the IP addresses and protocol (after any IPv6 extension headers), the ports, the TCP flags, sequence, acknowledgement and window, and where the payload starts and how long it is.

Decoding stops at the first layer it cannot read, and `NetworkFrame.Limit` says why: a header cut short, an IP fragment, an encrypted or aggregated wireless frame, an unknown link type and so on. A frame that is not IP, or whose IP packet carries neither TCP nor UDP, was decoded as far as it goes and has no limit. `IsIp` says whether the IP header was read whole. A segment captured before the adapter splits it (large send offload) has an IP length of zero and is read to the end of the frame.

```csharp
using Sphere10.Framework.Communications;

await foreach (var packet in new PcapngReader(File.OpenRead(path)).ReadPacketsAsync()) {
	var frame = Tools.Network.DecodeFrame((NetworkLinkType)packet.Interface.LinkType, packet.Data);
	if (frame.Limit != NetworkFrameLimit.None)
		Console.WriteLine($"Not decoded: {frame.Limit}");
	else if (frame.IsIp && frame.SourcePort.HasValue)
		Console.WriteLine($"{frame.SourceAddress}:{frame.SourcePort} -> {frame.DestinationAddress}:{frame.DestinationPort}, {frame.PayloadBytes} bytes");
}
```

## Contents

| Type | Kind | Purpose |
|---|---|---|
| [`NetworkFrame`](NetworkFrame.cs) | record | The decoded headers of one frame, layer by layer, with offsets into the frame and where decoding stopped. |
| [`NetworkFrameLimit`](NetworkFrameLimit.cs) | enum | Why decoding stopped before the transport header, or `None`. |
| [`NetworkLinkType`](NetworkLinkType.cs) | enum | What a frame begins with, as pcap and PCAPNG number it: `Ethernet`, `RawIp`, `Ieee80211`, `IPv4`, `IPv6`. |
