# Sphere10.Framework.Communications.Protocols.Tests

NUnit tests for [Sphere10.Framework.Communications.Protocols](../../src/Sphere10.Framework.Communications.Protocols/README.md). They cover the Kademlia distributed hash table, with its identifiers, storage, routing table and wire messages, and networks of nodes on the loopback address.

## Run the tests

Run these commands from the repository root. `dotnet test` restores and builds the referenced projects first. `BuildRevision=0` supplies an explicit local build revision. The project targets `net8.0`, `net9.0` and `net10.0`, plus `net11.0` when the building SDK supports .NET 11, and `dotnet test` runs every target. Add `-f net10.0` to run one.

```powershell
dotnet test tests/Sphere10.Framework.Communications.Protocols.Tests/Sphere10.Framework.Communications.Protocols.Tests.csproj -c Release -p:BuildRevision=0
```

Run one fixture while developing:

```powershell
dotnet test tests/Sphere10.Framework.Communications.Protocols.Tests/Sphere10.Framework.Communications.Protocols.Tests.csproj -c Release -p:BuildRevision=0 --filter "FullyQualifiedName~KademliaNodeTests"
```

## Requirements

The node cases bind ephemeral loopback ports and need no external network or service.

## Fixtures

### Kademlia

Tests for the [Kademlia domain](../../src/Sphere10.Framework.Communications.Protocols/Kademlia/README.md). The node fixture runs networks of up to 31 nodes on loopback ports, and the simulation fixture networks of up to 128 nodes, which take about 25 seconds together.

| Fixture | Purpose |
| --- | --- |
| [KademliaIDTests](Kademlia/KademliaIDTests.cs) | Big-endian bytes, ordering, XOR and conversion checked against `BigInteger`, shared prefixes, random identifiers under a prefix and the SHA-1 key identifier. |
| [KademliaMemoryStorageTests](Kademlia/KademliaMemoryStorageTests.cs) | Conditional replacement and removal, which keep a pair stored again since it was read. |
| [KademliaNetworkSimulationTests](Kademlia/KademliaNetworkSimulationTests.cs) | Networks of 64 to 128 nodes with seeded identifiers, checked against a sort of the whole network. Node lookups find exactly the k closest nodes, pairs are held by exactly their k closest nodes and found from every node, pairs are still found after a quarter of the nodes stop, republication restores lost copies and, after an hour of maintenance, the copies of a quarter of the nodes that stopped, and nodes that join later find every pair and store across the grown network. |
| [KademliaNodeTests](Kademlia/KademliaNodeTests.cs) | Joining, a pair stored at exactly the k closest nodes, value lookups and caching, hand-over to a joining node, unresponsive nodes, answers that leave out a contact whose last request failed, declined values, replica republishing, the later expiry kept for the same value, a publisher serving its pairs past their lifetime, maintenance renewing published pairs and expiring abandoned ones on a manual clock, answers with more than k contacts refused, and the peer limit with the sweep of channels that carried no valid message. |
| [KademliaProtocolTests](Kademlia/KademliaProtocolTests.cs) | Every message through the node's envelope serializer and factory, a factory holding only the Kademlia messages, contacts that name no single node refused, and lengths beyond the message refused. |
| [KademliaRoutingTableTests](Kademlia/KademliaRoutingTableTests.cs) | Recency order, refused identifiers, both split rules, replacements and stale contacts, closest contacts against a brute-force sort, and answering contacts that leave out a contact whose last request failed until it is seen again. |
| [KademliaTestNetwork](Kademlia/KademliaTestNetwork.cs) | A helper rather than a fixture, which starts, stops and disposes the nodes of a loopback network, optionally with seeded identifiers, and sorts the running nodes by distance for the tests to check against. `ManualTimeProvider` beside it is a clock the tests move. |
