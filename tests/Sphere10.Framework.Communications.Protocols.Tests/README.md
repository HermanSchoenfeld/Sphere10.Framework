# Sphere10.Framework.Communications.Protocols.Tests

NUnit tests for [Sphere10.Framework.Communications.Protocols](../../src/Sphere10.Framework.Communications.Protocols/README.md). They cover the Kademlia distributed hash table, with its identifiers, storage, routing table, wire messages, value validation and events, and networks of nodes on the loopback address.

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
| [KademliaContentAddressValidator](Kademlia/KademliaContentAddressValidator.cs) | A helper rather than a fixture, which is a validator that accepts a value only under the hash of its bytes, records what it was asked and can be made to throw. |
| [KademliaForeignEndpoint](Kademlia/KademliaForeignEndpoint.cs) | A helper rather than a fixture, which is an endpoint that answers every request at once as a node of another network. A test puts it where a node stopped, so a request to the stopped node fails on a datagram and not after the request timeout. |
| [KademliaGatedStorage](Kademlia/KademliaGatedStorage.cs) | A helper rather than a fixture, which is a storage that holds its snapshots while a test keeps its gate closed, and counts them. |
| [KademliaGatedValidator](Kademlia/KademliaGatedValidator.cs) | A helper rather than a fixture, which is a validator that accepts every value and holds its verdict on a STORE while a test keeps its gate closed, so the test catches a node while it answers a request. |
| [KademliaHostilePeerTests](Kademlia/KademliaHostilePeerTests.cs) | A node against peers that break the rules. Empty envelopes and silent peers keep no channel open, the peer limit of an address, STOREs that need the token of their endpoint and stay within the storage limits, finds that get only a token until their endpoint is proven, contacts that join the table only once they answer, a forged claim that does not lock out the genuine node, a sweep that never closes a channel under a request, expiry that a slow refresh does not hold up, a bucket refresh that a slow republication does not hold up, a hand-over scan that does not hold up the answer that admits a contact, a republication that looks up several pairs at once, requests and answers of another network refused, so that nodes of two networks stay apart, and values copied on the way in and out. |
| [KademliaIDTests](Kademlia/KademliaIDTests.cs) | Big-endian bytes, ordering, XOR and conversion checked against `BigInteger`, shared prefixes, random identifiers under a prefix and the SHA-1 key identifier. |
| [KademliaMemoryStorageTests](Kademlia/KademliaMemoryStorageTests.cs) | A write scope that makes several members one step, usage that follows every change, and removal by key. |
| [KademliaNamingTests](Kademlia/KademliaNamingTests.cs) | Every method of the protocols library that returns a task carries the `Async` suffix, whatever its visibility, local functions included. |
| [KademliaNetworkSimulationTests](Kademlia/KademliaNetworkSimulationTests.cs) | Networks of 64 to 128 nodes with seeded identifiers, checked against a sort of the whole network. Node lookups find exactly the k closest nodes, pairs are held by exactly their k closest nodes and found from every node, pairs are still found after a quarter of the nodes stop, republication restores lost copies and, after an hour of maintenance, the copies of a quarter of the nodes that stopped, and nodes that join later find every pair and store across the grown network. Every test also checks that no request to a running node failed, and a failed comparison lists the requests that failed. The tests that stop nodes put a `KademliaForeignEndpoint` where each node stopped, so no test waits on the request timeout or depends on how quickly the machine answers. |
| [KademliaNodeTests](Kademlia/KademliaNodeTests.cs) | Joining, a pair stored at exactly the k closest nodes, value lookups and caching, a lookup that narrows again after its closest contact fails, hand-over to a joining node, unresponsive nodes, answers that leave out a contact whose last request failed, declined values, replica republishing, the later expiry kept for the same value, a publisher serving its pairs past their lifetime, maintenance renewing published pairs and expiring abandoned ones on a manual clock, answers with more than k contacts refused, the peer limit with the sweep of channels that carried no valid message, and a sweep that leaves a channel open until the answer to its request has left. |
| [KademliaNodeBuilderTests](Kademlia/KademliaNodeBuilderTests.cs) | A builder that gives every part its default, uses the parts it is given, and refuses null parts and settings out of range. |
| [KademliaNodeDisposalTests](Kademlia/KademliaNodeDisposalTests.cs) | A disposed node refusing every operation, a lookup that disposal cut off saying so, and disposal waiting for a maintenance run and for a background request. |
| [KademliaNodeEventTests](Kademlia/KademliaNodeEventTests.cs) | `ValueStored` for new pairs and other values but not for a renewed pair, `ValueRemoved` for expired copies, the routing table's events for contacts that join, and a subscriber that throws affecting nothing else. |
| [KademliaPingOnlyHandler](Kademlia/KademliaPingOnlyHandler.cs) | A helper rather than a fixture, which answers the protocol's PING as a fixed identifier and leaves the other requests unanswered. |
| [KademliaProtocolTests](Kademlia/KademliaProtocolTests.cs) | Every message through the node's envelope serializer and factory, the bytes of each message and of its envelope's type code, a factory holding only the Kademlia messages, the four requests the protocol declares, an endpoint that is no node answering one, contacts that name no single node refused, a message of another version refused, and lengths beyond the message refused. |
| [KademliaRawPeer](Kademlia/KademliaRawPeer.cs) | A helper rather than a fixture, which is a peer on a bare socket that sends and answers the messages a test gives it. |
| [KademliaRoutingTableTests](Kademlia/KademliaRoutingTableTests.cs) | Recency order, refused identifiers, both split rules, replacements and stale contacts, closest contacts against a brute-force sort, answering contacts that leave out a contact whose last request failed until it is seen again, events for the contacts that enter and leave the buckets, and a subscriber that throws not stopping the table. |
| [KademliaTestNetwork](Kademlia/KademliaTestNetwork.cs) | A helper rather than a fixture, which starts, stops and disposes the nodes of a loopback network, optionally with seeded identifiers, and sorts the running nodes by distance for the tests to check against. It keeps what the nodes it built logged, which is each request that failed and each error a node met, and tells the failures against the nodes it replaced with a `KademliaForeignEndpoint` from the rest. |
| [KademliaValueValidatorTests](Kademlia/KademliaValueValidatorTests.cs) | A node that stores only the pairs its validator accepts, a validator that throws declining the STORE, and lookups that pass over a value the validator refuses, a value it fails on and a value beyond `MaxValueLength`. |
| [ManualTimeProvider](Kademlia/ManualTimeProvider.cs) | A helper rather than a fixture, which is a clock the tests move. |
