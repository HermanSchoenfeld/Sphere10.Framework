# PCAPNG

Reads and writes PCAPNG packet capture files, the format that packet analyzers such as Wireshark open. The packets' own bytes are neither decoded nor checked.

A PCAPNG file is a sequence of blocks. A section header begins a section and fixes its byte order, an interface description says what the packets captured at one place begin with, and a packet block holds one packet. Each kind of block is a record derived from `PcapngBlock`, and `PcapngBlockSerializer` is the [serializer](../../Sphere10.Framework/Serialization/README.md) that writes and reads them. It frames every block alike, with its type, its total length, its body and the length again, and it reads each body through a stream bounded to that body. The options that end a body are `PcapngOption` records handled by `PcapngOptionsSerializer`. A block of a type the serializer does not take apart is kept as a `PcapngOtherBlock` and written back unchanged.

`PcapngWriter` and `PcapngReader` work on a stream of such blocks. The writer builds the blocks of one little-endian section and sends each to the stream in one asynchronous write. It records timestamps in units of 100 nanoseconds, and `MeasureInterface` and `MeasurePacket` say how many bytes a block will take, so a caller can keep a file within a size. The reader accepts several sections in one stream, each in its own byte order, and hands back each packet with its interface, time, direction and comment. A stream that ends in the middle of a block ends the read after its last whole packet (`PcapngReadEnd.CutShort`), and a block that contradicts the format throws `InvalidDataException`.

```csharp
using Sphere10.Framework.Communications;

await using (var writer = await PcapngWriter.CreateAsync(File.Create(path), "My Application")) {
	var adapter = await writer.AddInterfaceAsync(1, "Ethernet");
	await writer.WritePacketAsync(adapter, DateTime.UtcNow, frame, (uint)frame.Length, PcapngPacketDirection.Outbound);
}

await using var file = File.OpenRead(path);
var reader = new PcapngReader(file);
await foreach (var packet in reader.ReadPacketsAsync())
	Console.WriteLine($"{packet.TimestampUtc:O} {packet.Interface.Name} {packet.Data.Length} bytes");
```

The serializer is used directly to work with single blocks. The reader or writer it is given carries the section's byte order:

```csharp
using Sphere10.Framework;
using Sphere10.Framework.Communications;

var serializer = new PcapngBlockSerializer();
var name = PcapngOption.FromText(PcapngInterfaceDescriptionBlock.NameOption, "Ethernet");
var bytes = serializer.SerializeToBytes(new PcapngInterfaceDescriptionBlock(1, 0, new[] { name }), Endianness.LittleEndian);
var block = (PcapngInterfaceDescriptionBlock)serializer.DeserializeBytes(bytes, Endianness.LittleEndian);
Console.WriteLine($"{bytes.Length} bytes, link type {block.LinkType}, named {block.Options[0].ToText()}");
```

`BoundedPcapngFile` is a PCAPNG file that never grows beyond a maximum size and keeps the newest packets. It writes two parts of half the maximum; when the newer part is full the older one is given up, and `CompleteAsync` joins what is left into one file of two sections. While it is written, each part is a whole PCAPNG file that another program can read. `PacketsWritten` and `PacketsOverwritten` count what went in and what was given up. A product derives from it to write its own packet type through `WritePacketAsync`.

```csharp
using Sphere10.Framework.Communications;

// Keep the newest 64 MiB of a capture.
await using var file = await BoundedPcapngFile.CreateAsync(path, 64 * 1024 * 1024, "My Application");
await file.WritePacketAsync((ushort)NetworkLinkType.Ethernet, "Ethernet", "Intel adapter", DateTime.UtcNow, frame, (uint)frame.Length, PcapngPacketDirection.Inbound);
await file.CompleteAsync();
```

The [Frames](../Frames/README.md) domain decodes the packets' own headers.

## Contents

| Type | Kind | Purpose |
|---|---|---|
| [`BoundedPcapngFile`](BoundedPcapngFile.cs) | class | A PCAPNG file of at most a given size that keeps the newest packets in two parts and joins them when completed. |
| [`PcapngBlock`](PcapngBlock.cs) | abstract record | One block of a PCAPNG file, with the type number it begins with. |
| [`PcapngBlockSerializer`](PcapngBlockSerializer.cs) | class | Serializes every kind of block with its frame, and finds a section's byte order and a block's length from its first twelve bytes. |
| [`PcapngBlockType`](PcapngBlockType.cs) | enum | The type numbers of the blocks the serializer takes apart: `SectionHeader`, `InterfaceDescription`, `SimplePacket` and `EnhancedPacket`. |
| [`PcapngEnhancedPacketBlock`](PcapngEnhancedPacketBlock.cs) | record | A packet block with its interface number, timestamp, captured bytes, original length and options. |
| [`PcapngInterface`](PcapngInterface.cs) | record | An interface as `PcapngReader` hands it back: link type, capture limit, name, description and timestamp unit. |
| [`PcapngInterfaceDescriptionBlock`](PcapngInterfaceDescriptionBlock.cs) | record | An interface description block with its link type, capture limit and options. |
| [`PcapngOption`](PcapngOption.cs) | record | One option of a block as its code and its value's bytes, with conversion to and from text. |
| [`PcapngOptionsSerializer`](PcapngOptionsSerializer.cs) | class | Serializes the options that end a block's body, each padded to four bytes, with the end-of-options marker. |
| [`PcapngOtherBlock`](PcapngOtherBlock.cs) | record | A block of any other type, kept as its type number and its body's bytes. |
| [`PcapngPacket`](PcapngPacket.cs) | record | One packet read from a PCAPNG file with its interface, time, bytes, original length, direction and comment. |
| [`PcapngPacketDirection`](PcapngPacketDirection.cs) | enum | `Unknown`, `Inbound` or `Outbound`, as a packet block's flags record it. |
| [`PcapngReadEnd`](PcapngReadEnd.cs) | enum | Why a `PcapngReader` stopped: `EndOfStream`, `ByteLimit` or `CutShort`. |
| [`PcapngReader`](PcapngReader.cs) | class | Reads the packets of a PCAPNG stream section by section, in either byte order, within a byte limit. |
| [`PcapngSectionHeaderBlock`](PcapngSectionHeaderBlock.cs) | record | A section header block with the format's version, the section's length and its options. |
| [`PcapngSimplePacketBlock`](PcapngSimplePacketBlock.cs) | record | A packet block that records only the packet's original length and its bytes. |
| [`PcapngWriter`](PcapngWriter.cs) | class | Writes one PCAPNG section: header, interface descriptions and enhanced packet blocks, with block sizes known beforehand. |
