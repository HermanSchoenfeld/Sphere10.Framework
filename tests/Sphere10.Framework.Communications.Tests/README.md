# Sphere10.Framework.Communications.Tests

NUnit tests for [Sphere10.Framework.Communications](../../src/Sphere10.Framework.Communications/README.md). They cover anonymous-pipe and TCP channels, the TCP connection-count policy, endpoint messages, the JSON-RPC service layer, the UDP server, `ProtocolChannel` disposal, typed protocol dispatch, the orchestrator queue and awaited requests, the `Tools.Network` diagnostics and decoders, the network probe data sources, PCAPNG packet capture files, the JSON converter that selects a subtype by a discriminator and `Tools.Mail` delivery.

## Run the tests

Run these commands from the repository root. `dotnet test` restores and builds the referenced projects first. `BuildRevision=0` supplies an explicit local build revision. The project targets `net8.0`, `net9.0` and `net10.0`, plus `net11.0` when the building SDK supports .NET 11, and `dotnet test` runs every target. Add `-f net10.0` to run one.

```powershell
dotnet test tests/Sphere10.Framework.Communications.Tests/Sphere10.Framework.Communications.Tests.csproj -c Release -p:BuildRevision=0
```

Run one fixture while developing:

```powershell
dotnet test tests/Sphere10.Framework.Communications.Tests/Sphere10.Framework.Communications.Tests.csproj -c Release -p:BuildRevision=0 --filter "FullyQualifiedName~ProtocolChannelDisposalTests"
```

Leave out the loopback SMTP fixture, the only one in the `Integration` category:

```powershell
dotnet test tests/Sphere10.Framework.Communications.Tests/Sphere10.Framework.Communications.Tests.csproj -c Release -p:BuildRevision=0 --filter "TestCategory!=Integration"
```

## Requirements

- The TCP, UDP and protocol request cases bind ephemeral loopback ports. They need no external network or service. `ChannelAndRpcTests` is not parallelizable because `TcpSecurityPolicies` holds process-wide state.
- `MailTlsIntegrationTests` talks to an in-process loopback SMTP listener. It temporarily changes the process-wide SMTP certificate policy, so the fixture is non-parallel.
- `NetworkDiagnosticsTests` resolves `localhost` and traces the route to `127.0.0.1`. `MacAddressTests` reads the local network interfaces. `NetworkToolProbeTests` connects to listeners it opens on the loopback address, and its closed-port case waits about two seconds for Windows to refuse the connection. None of them sends public network traffic.

## Contents

### Project root

The channel, RPC and disposal fixtures.

| Fixture | Purpose |
| --- | --- |
| [ChannelAndRpcTests](ChannelAndRpcTests.cs) | Anonymous-pipe line decoding, accepted TCP endpoints inheriting the listener's message size, connection-slot release in `TcpSecurityPolicies`, `EndpointMessage.ToSafeString`, `ApiService` error reporting, JSON-RPC 2.0 response members and `UDPServer` start and stop. |
| [ProtocolChannelDisposalTests](ProtocolChannelDisposalTests.cs) | Synchronous `Dispose` joining the whole asynchronous `DisposeAsync` override and its failure, and `AnonymousPipe` disposing each owned pipe asynchronously exactly once. |

`RPCSimpleTests.cs` and `RPCComplexTests.cs` are fully commented out. They contain no compiled fixtures.

### Frames

Tests for the [frames domain](../../src/Sphere10.Framework.Communications/Frames/README.md), against frames written out by hand from the header layouts.

| Fixture | Purpose |
| --- | --- |
| [NetworkFrameDecoderTests](Frames/NetworkFrameDecoderTests.cs) | Ethernet with VLAN tags, IEEE 802.11 data and other frames, IPv4 and IPv6 with extension headers, TCP and UDP, large send offload and every place decoding stops. |

### JSON

Tests for the [JSON domain](../../src/Sphere10.Framework.Communications/JSON/README.md).

| Fixture | Purpose |
| --- | --- |
| [JsonSubTypeConverterTests](JSON/JsonSubTypeConverterTests.cs) | `JsonSubTypeConverter` reading an object as the subtype its discriminator names, a subtype's own discriminator, enumeration discriminators, an unlisted, null or missing value read as the fallback or failing when the requested type has none and cannot be created, base-typed members at any depth, a written object read back as the same subtype and serializer settings reaching the subtype. |

### Misc

| Fixture | Purpose |
| --- | --- |
| [MailTlsIntegrationTests](Misc/MailTlsIntegrationTests.cs) | `Tools.Mail` plain and STARTTLS delivery to a loopback server, certificate trust and borrowed content. |

### Network

Tests for the [network domain](../../src/Sphere10.Framework.Communications/Network/README.md).

| Fixture | Purpose |
| --- | --- |
| [MacAddressTests](Network/MacAddressTests.cs) | MAC address listing and the default salted address. |
| [NetworkDiagnosticsTests](Network/NetworkDiagnosticsTests.cs) | Whois against a loopback server, host resolution and a loopback trace route. |
| [NetworkProtocolTests](Network/NetworkProtocolTests.cs) | DNS response and TLS ClientHello decoding, including malformed input. |
| [NetworkToolProbeTests](Network/NetworkToolProbeTests.cs) | The server a WHOIS answer refers to, and the TCP port probe against open and released loopback ports, invalid arguments and cancellation. |

### Pcapng

Tests for the [PCAPNG domain](../../src/Sphere10.Framework.Communications/Pcapng/README.md). Each fixture checks against bytes written out by hand from the PCAPNG specification, so that the writer and the reader are not only checked by one another.

| Fixture | Purpose |
| --- | --- |
| [BoundedPcapngFileTests](Pcapng/BoundedPcapngFileTests.cs) | A capture kept whole, one that outgrows its file keeping the newest packets, each part a whole file while written, deletion and refusals. |
| [PcapngBlockSerializerTests](Pcapng/PcapngBlockSerializerTests.cs) | Every kind of block in both byte orders, calculated sizes, options with and without the end-of-options marker, damaged options and wrongly framed blocks. |
| [PcapngReaderTests](Pcapng/PcapngReaderTests.cs) | Sections in either byte order, timestamp units and offsets, simple packet blocks, blocks of other types, the byte limit, a file cut short and blocks that contradict the format. |
| [PcapngWriterTests](Pcapng/PcapngWriterTests.cs) | The exact bytes of a written section, measured block sizes, several interfaces in one file, text cut to an option's size and stream ownership. |

### Probes

Tests for the [probes domain](../../src/Sphere10.Framework.Communications/Probes/README.md). The ping, route and port scan fixtures use the loopback address.

| Fixture | Purpose |
| --- | --- |
| [NetworkProbeDataSourceTests](Probes/NetworkProbeDataSourceTests.cs) | One step per refresh with results served as they arrive, steps on the scheduler, a failed step, cancellation and stopping, with a scripted probe. |
| [PingAndTracerouteDataSourceTests](Probes/PingAndTracerouteDataSourceTests.cs) | A counted ping and a route to this computer, refused inputs and a name without addresses. |
| [PortScanAndWhoisDataSourceTests](Probes/PortScanAndWhoisDataSourceTests.cs) | Open and unopened ports with their counts, a WHOIS lookup along scripted referrals and the next-server rule. |

### Protocol

Tests for the [protocol domain](../../src/Sphere10.Framework.Communications/Protocol/README.md).

| Fixture | Purpose |
| --- | --- |
| [AsynchronousNamingTests](Protocol/AsynchronousNamingTests.cs) | Every method of a protocol channel, the UDP server or the orchestrator that returns a task carries the `Async` suffix, whatever its visibility, local functions included. |
| [ProtocolOrchestratorQueueTests](Protocol/ProtocolOrchestratorQueueTests.cs) | Outgoing messages wait for orchestrator startup and keep their order, and a failing message reports its envelope while the queue continues. |
| [ProtocolChannelUseTests](Protocol/ProtocolChannelUseTests.cs) | A channel in use until every use scope is disposed, retirement that fails while in use and is final, closing that retires and reopening that ends it, a channel that is retired when its lost connection closes it, and the work an orchestrator keeps its channel in use for: a received request until its response has left, a failed handler or send, messages nothing handles, and an awaited request until its wait ends. |
| [ProtocolOrchestratorSendTests](Protocol/ProtocolOrchestratorSendTests.cs) | Sends that have not completed hold no thread-pool thread, messages leave one at a time and in order when each send completes later, and a send that fails later ends its awaited request while the queue continues. |
| [ProtocolRequestTests](Protocol/ProtocolRequestTests.cs) | The envelope's calculated size, the builder's own serializer factory, and awaited requests over loopback UDP with wrong response types, a forged response refused by the sender's filter, timeouts and `FinishAsync`. |
| [TypedProtocolAdapterTests](Protocol/TypedProtocolAdapterTests.cs) | Typed command, request, response, handshake and generator dispatch, and `ProtocolBuilder` composition. |

### TCP

Tests for the [TCP domain](../../src/Sphere10.Framework.Communications/TCP/README.md).

| Fixture | Purpose |
| --- | --- |
| [TCPChannelTests](TCP/TCPChannelTests.cs) | A send delivering its bytes to a loopback listener and closing the connection, and a send to an endpoint where nothing listens reporting false. |

### UDP

Tests for the [UDP domain](../../src/Sphere10.Framework.Communications/UDP/README.md).

| Fixture | Purpose |
| --- | --- |
| [UDPServerTests](UDP/UDPServerTests.cs) | One client channel per endpoint from `GetChannelAsync`, datagrams reaching their sender's channel, a closed channel replaced by the next datagram, the channel limit dropping new endpoints, a datagram for a retired channel opening a new one, `Stop` destroying every channel, and a `ChannelDestroyed` handler that throws still letting the channel raise `Closed`. |
