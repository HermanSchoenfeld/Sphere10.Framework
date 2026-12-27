# Sphere10.Framework.Communications.Protocols

Network protocol implementations for Sphere10 Framework. Each protocol is a domain of this project and runs on the typed protocols, channels and UDP server of [Sphere10.Framework.Communications](../Sphere10.Framework.Communications/README.md). The first is a Kademlia distributed hash table.

## Installation

```bash
dotnet add package Sphere10.Framework.Communications.Protocols
```

The package depends on [Sphere10.Framework.Communications](../Sphere10.Framework.Communications/README.md), and through it on [Sphere10.Framework](../Sphere10.Framework/README.md). It targets `net8.0`, `net9.0` and `net10.0`, and also `net11.0` when it is built with a .NET 11 SDK. To build against a Framework source checkout instead, reference `src/Sphere10.Framework.Communications.Protocols/Sphere10.Framework.Communications.Protocols.csproj`.

All types are in the `Sphere10.Framework.Communications.Protocols` namespace, and each protocol prefixes its type names with its own name, such as `KademliaNode`.

## A Kademlia node

A node listens on one UDP socket, joins a network through any node it knows, and then stores and finds key-value pairs.

```csharp
using System.Net;
using System.Text;
using Sphere10.Framework.Communications.Protocols;

await using var node = new KademliaNode(new IPEndPoint(IPAddress.Any, 4000));
node.Start();
await node.BootstrapAsync(new IPEndPoint(IPAddress.Parse("192.0.2.10"), 4000));
await node.StoreAsync(KademliaID.FromKey("greeting"), Encoding.UTF8.GetBytes("hello"));
var value = await node.FindValueAsync(KademliaID.FromKey("greeting"));
```

The [Kademlia](Kademlia/README.md) README describes the routing table, lookups, replication, storages, value validation, events, settings and where the implementation departs from the paper. The WinForms tester's **Protocols** block has a Kademlia DHT screen that starts a network of nodes on the loopback interface, adds and removes nodes, and stores and looks up pairs from any node.

<!-- domains:begin -->
## Domains

Every folder of `Sphere10.Framework.Communications.Protocols` is a domain with its own README, which lists all of its public types.

| Domain | What it provides | Source |
|---|---|---|
| [Kademlia](Kademlia/README.md) | A Kademlia distributed hash table node that stores and finds key-value pairs among its peers over UDP, with its identifiers, routing table, storages and wire messages. | [source](Kademlia/) |
<!-- domains:end -->

## Tests

The [Protocols tests](../../tests/Sphere10.Framework.Communications.Protocols.Tests/README.md) cover each protocol's types and run networks of its nodes on loopback ports. Run them from the repository root:

```powershell
dotnet test ./tests/Sphere10.Framework.Communications.Protocols.Tests/Sphere10.Framework.Communications.Protocols.Tests.csproj --configuration Release
```

GitHub Actions runs this test assembly in its test job.

## License

Distributed under the **MIT License**. See [LICENSE](../../LICENSE) for full details.
