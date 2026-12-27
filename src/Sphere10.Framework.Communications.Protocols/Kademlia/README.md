# Kademlia

A Kademlia distributed hash table node that stores and finds key-value pairs among its peers over UDP, with its identifiers, routing table, storages and wire messages.

The node follows the Kademlia paper by Petar Maymounkov and David Mazières and the design of Marc Clifton's book *The Kademlia Protocol Succinctly*, from which it takes the separate storages for published, replicated and cached pairs and the replacement contacts of full buckets. It is written anew on this Framework's [protocols](../../Sphere10.Framework.Communications/Protocol/README.md), [UDP server](../../Sphere10.Framework.Communications/UDP/README.md), synchronized collections and serializers, and the [choices](#choices) below say where it differs from the book's code. All types are in the `Sphere10.Framework.Communications.Protocols` namespace. The WinForms tester's **Protocols** block has a Kademlia DHT screen that runs a network of these nodes on the loopback interface.

```csharp
await using var node = new KademliaNode(new IPEndPoint(IPAddress.Any, 4000));
node.Start();
await node.BootstrapAsync(new IPEndPoint(IPAddress.Parse("192.0.2.10"), 4000));
await node.StoreAsync(KademliaID.FromKey("greeting"), Encoding.UTF8.GetBytes("hello"));
var value = await node.FindValueAsync(KademliaID.FromKey("greeting"));
```

A node created this way has a random identifier, the default settings and storages in memory. `KademliaNodeBuilder` creates a node from parts of the application's own, which are its identifier, settings, any of its three storages, a value validator, a logger and a clock:

```csharp
await using var node = new KademliaNodeBuilder(new IPEndPoint(IPAddress.Any, 4000))
	.WithSettings(KademliaSettings.Default with { NetworkID = 0x53313044 })
	.WithValueValidator(validator)
	.WithLogger(logger)
	.Build();
```

## Identifiers and routing

`KademliaID` is a 160-bit identifier held as big-endian bytes, so bit 0 is the most significant bit of byte 0. Nodes and keys share the identifier space, the distance between two identifiers is their XOR, and identifiers compare as unsigned integers, so comparing two distances compares closeness. `KademliaID.Random()` draws a node's identifier from the cryptographic random generator, and `FromKey` hashes a key with SHA-1, as the paper does.

`KademliaRoutingTable` keeps up to k contacts in each bucket of a binary tree of identifier ranges, the least recently seen first. A full bucket splits when its range contains the node's own identifier, or when its depth is not a multiple of b, which is the rule of the paper's accelerated lookups. The depth is the length of the bucket's prefix. A contact for a full bucket that cannot split waits among the bucket's replacements, the most recently seen first, and the node pings the bucket's least recently seen contact, one ping at a time. A contact that fails `EvictionLimit` requests in a row is stale, and the newest replacement takes its place as soon as there is one. Without a replacement a stale contact stays, so a node whose own network fails keeps its table. `GetClosestAnsweringContacts` leaves out the contacts whose last request failed, and the node answers its peers with it.

A contact enters the table only once it has answered a request of the node, so a request with a forged source address or identifier adds nothing. `Add` returns `Unverified` for a contact that only sent a request, and the node then pings it, at most k such pings at once. An identifier keeps its endpoint while its contact answers, so no node can take another's place by sending its identifier from elsewhere. Once a request to the contact has failed, another endpoint that answers for the identifier takes its place, so a node whose address changed is not shut out. `RecordFailure` counts a failure only against the contact at the endpoint that failed.

The table raises `ContactAdded` when a contact has entered a bucket and `ContactRemoved` when one has left because another took its place. It raises them after the change and outside its lock, on the thread that made the change, so a subscriber reads the table's state from the table, such as its `Count` or its `Contacts` snapshot. A subscriber that throws is logged and stops nothing.

## Messages

`KademliaProtocol.Build` composes the wire protocol as a Framework `Protocol` with `ProtocolBuilder`. It registers the serializers of the eight messages and the paper's four RPCs as requests, `KademliaPingRequest`, `KademliaStoreRequest`, `KademliaFindNodeRequest` and `KademliaFindValueRequest`, each answered by the `Ping`, `Store`, `FindNode` or `FindValue` method of the `IKademliaRequestHandler` it is given. A `KademliaNode` builds the protocol with itself as the handler and gives the channel of every peer of its `UDPServer` its own `ProtocolOrchestrator`. The requests have no response handlers, so the node takes each response from `ProtocolOrchestrator.SendRequestAsync`. Another endpoint that speaks the protocol, such as a crawler or a test peer, builds it with a handler of its own:

```csharp
var protocol = KademliaProtocol.Build(handler);
server.ChannelCreated += channel => {
	// The channel of each peer runs the protocol on its own orchestrator
	var orchestrator = new ProtocolOrchestrator(channel, protocol);
	_ = orchestrator.StartAsync(CancellationToken.None);
};
```

The messages are records that derive from `KademliaMessage` and do not change once created. Every message starts with the protocol's version, `KademliaProtocol.Version`, which is 1, and a message of another version is refused at that byte. It then names its sender's network, which is `KademliaSettings.NetworkID`. A node leaves a request of another network unanswered and counts an answer of another network as a failed request, so networks that share addresses or bootstrap nodes stay apart. Every message also carries the sender's identifier, which the recipient records as seen, and a random identifier that the response echoes. A response that does not echo the request's random identifier leaves the request waiting, so a forged response cannot end it, and a response from another node than the one asked counts as a failed request.

Every response also carries a token for the endpoint the request came from. The token is the first 16 bytes of an HMAC-SHA256 of the endpoint and the current half of `TokenLifetime`, under a key the node draws at random. A request proves its endpoint by carrying a token of the current or the previous half, or by arriving on a channel whose peer has answered a request of the node. The node answers a PING in any case. It withholds the contacts or value of a FIND_NODE or FIND_VALUE that proves nothing, and refuses a STORE without a valid token, and sends the token alone with `Withheld` set. A response to a request whose source address was forged therefore carries no more than the request and a token, so the node cannot be used to flood that address. The node repeats a withheld request once with the token it received, and its later requests to that peer carry the token, so a first exchange with a peer costs one extra round trip.

Each message has a serializer that derives from `KademliaMessageSerializerBase<TMessage>`, which writes the header and leaves the message's own fields to it. Numbers and flags go through `PrimitiveSerializer<T>`, identifiers through `KademliaIDSerializer`, a value through the Framework's `ByteArraySerializer` and a list of contacts through `KademliaContactsSerializer`. Both check a length or a count against the bytes the message has left before they allocate. The header is the version as a byte, the network as a little-endian `UInt32`, the two identifiers, the token's length, at most 32 bytes, the token and the withheld flag. A STORE carries its value as a `UInt32` length and the bytes, and a FIND_VALUE response says with a flag whether a value follows. The contact serializer refuses an endpoint that names no single node, which is port 0, an unspecified address, the IPv4 broadcast address or a multicast address, so a message that carries one is dropped. The protocol's serializer factory holds `object` and the eight messages and nothing else, under the type codes from `KademliaProtocol.MessageTypeCodeStart` onwards, which is `SerializerFactory.UserTypeCodeStart + 0x4B00`, so a peer cannot make a node build any other type.

## Lookups, storage and maintenance

A lookup starts from the k closest contacts the node knows. Each round asks the α closest contacts not yet asked, or all of the k closest not yet asked after a round that found no contact closer than the closest that had not failed, and the lookup ends once the k closest contacts that did not fail have all answered. An answer that names more than k contacts breaks the protocol and counts as a failed request, which is why the nodes of one network share k. `FindNodeAsync` returns those contacts. `StoreAsync` holds the pair in the node's `OriginatorStorage` and stores it at the k closest nodes, which hold it in their `ReplicaStorage`. The node serves and republishes its own pairs until they are removed from `OriginatorStorage`, while the copies at other nodes expire. A node declines a value larger than its `MaxValueLength`, and a new pair or a changed value that would take a storage beyond `MaxStoredPairs` or `MaxStoredBytes`, or the address it came from beyond `MaxStoredPairsPerSource` or `MaxStoredBytesPerSource`, and says so in its response. Each stored pair records its `Source` address. A STORE of the value a node already holds keeps the later of the two expiries, so a republication that carries what remains of an old lifetime never cuts a renewed lifetime short. Pairs carry no version, so of two different values under one key the one stored last wins. `FindValueAsync` answers from the node's own storages when it can, and otherwise stops its lookup at the first value it accepts. It then stores the value, marked as cached, at the closest node that answered without it, which keeps the copy in its `CacheStorage` for `ValueLifetime` halved once for every node the lookup found closer to the key than that node. A copy that would live less than a second is not stored. The node copies a value that `StoreAsync` is given and a value that `FindValueAsync` returns, so the caller and the node never share an array.

A lookup accepts a found value only when it is within `MaxValueLength` and the node's validator accepts it. A value that fails either check counts as a failed request of the node that returned it, and the lookup goes on to the other nodes.

A node that admits a new contact, once the contact has answered, hands it the pairs whose k closest nodes it joins, provided no other known node is closer to the pair's key than the node itself. The hand-over runs in the background, one STORE after another, so the request that revealed the contact does not wait for it. `BootstrapAsync` pings a known node to learn its identifier, looks up its own identifier and then looks up a random identifier in every distance range farther away than its closest neighbour, so that nodes across the network learn of it.

A started node runs a maintenance loop of its own, which it paces by real time. Every `MaintenanceInterval` the loop removes expired replicas and cached copies, starts a refresh of the buckets that had no lookup for `BucketRefreshInterval` and starts a republication of what is due. The refresh and the republication are separate runs, and each is skipped while its previous run is still going, so a slow republication holds up neither expiry nor the refresh. A republication sends out `RepublishParallelism` pairs at a time, each with a lookup of its own. A replica is due `RepublishInterval` after it was last stored or republished, and is stored at the k closest nodes again with what remains of its lifetime. A published pair is due `OriginatorRepublishInterval` after its last publication, and is stored again with a renewed `ValueLifetime`. Each pair is read again when its turn comes, and a pair that a STORE or the application replaced meanwhile keeps its replacement. The loop also starts a sweep of idle channels every `RequestTimeout`. A channel stays open for `RequestTimeout` after it opens, after the node sends a request on it and after it carries a request from an endpoint that is not proven. It stays open for `ChannelIdleTimeout` after it carries an answer to the node or a request from a proven endpoint. Other datagrams, such as an envelope without a message, keep no channel open. The sweep never closes a channel that is in use, which a channel is while it carries a request of the node and from the arrival of a peer's request until the node's answer has left. So a deadline that passes while the node is still answering costs the peer no answer. `RefreshBucketsAsync`, `RepublishAsync`, `ExpireValues` and `CloseIdleChannelsAsync` run these duties on demand, and the `TimeProvider` given to the node decides the time they see.

Disposing the node ends the loop and waits for it, for the runs it started and for the requests the node sent on its own account, which are the pings that admit or check a contact and the hand-over of pairs, so none of them touches a storage afterwards. A disposed node throws `ObjectDisposedException` from every operation, and so does a lookup or a request that the disposal cut off.

The node keeps channels for at most `MaxPeers` peers, and for at most `MaxPeersPerAddress` of them at one IP address. Beyond them a datagram from a new peer is dropped and a request to a new peer fails, without counting against that peer. Nodes that share a host, such as the nodes of a test network on the loopback address, need a `MaxPeersPerAddress` as high as `MaxPeers`.

## Storages, validation and events

A node keeps its pairs in three `IKademliaStorage` instances, which are in memory unless a `KademliaNodeBuilder` gives it others. A storage is a synchronized object. Each member is one step by itself, and a caller that needs several members to be one step takes the storage's write scope around them, as the node does when it admits a STORE against the storage's limits:

```csharp
using (storage.EnterWriteScope()) {
	// Nothing else changes the storage between the check and the change
	if (storage.Usage.Pairs < limit)
		storage.Set(pair);
}
```

`Count`, `Usage` and `GetUsage` report what a storage holds, in total and for one source address, without copying its pairs. A storage keeps a pair until it is removed, as the node decides what has expired. An implementation that keeps its pairs elsewhere, such as in an Object Space, implements the seven members and the scopes of `ISynchronizedObject`.

Kademlia accepts any value under any key, so one node can answer a key with a value of its own. A network whose values can be checked against their keys gives every node the same `IKademliaValueValidator`:

```csharp
public sealed class ContentAddressValidator : IKademliaValueValidator {
	public Result ValidateStore(KademliaContact sender, KademliaID key, byte[] value, bool isCached) => Check(key, value);

	public Result ValidateFoundValue(KademliaContact source, KademliaID key, byte[] value) => Check(key, value);

	// A value belongs only under the hash of its own bytes
	private static Result Check(KademliaID key, byte[] value)
		=> KademliaID.FromKey(value) == key ? Result.Success : Result.Error("The value does not hash to its key");
}
```

The node calls `ValidateStore` for a STORE that has proven its endpoint and whose value is within `MaxValueLength`, before it checks the storage's limits, and declines the STORE when the validator refuses it. It calls `ValidateFoundValue` for each value a lookup is offered. The validator runs on several threads at once and outside the node's locks, and one that throws refuses the value.

The node raises `ValueStored` when it has put a new pair, or another value for a key, into one of its storages, and `ValueRemoved` when it has removed an expired copy, each with the storage and the pair. A pair whose value did not change, such as a republication that renewed it, raises nothing, and neither does a change the application makes to a storage directly. Both are raised after the change and outside the storage's lock, on the thread that made the change, as the routing table's `ContactAdded` and `ContactRemoved` are. The tester's Kademlia screen follows a network by these four events.

## Settings

`KademliaSettings.Default` holds the values below, which are the paper's where it gives one, apart from `OriginatorRepublishInterval`. Change a value with a `with` expression. The nodes of one network must share `NetworkID` and `BucketCapacity` and should share the intervals. A node validates its settings when it is created, which refuses a value out of range and requires `OriginatorRepublishInterval` and `MaintenanceInterval` together to be shorter than `ValueLifetime`, and `ChannelIdleTimeout` and `TokenLifetime` to be longer than `RequestTimeout`.

| Setting | Default | Meaning |
|---|---|---|
| `NetworkID` | 0 | The network the node belongs to, which every message names. Any value serves, as long as every node of the network uses it. |
| `BucketCapacity` | 20 | The paper's k, which is the contacts a bucket holds, the nodes a lookup returns and the nodes a pair is stored at. |
| `LookupParallelism` | 3 | The paper's α, which is the requests a lookup round sends at once. |
| `DigitBits` | 5 | The paper's b, which decides how deep the buckets that exclude the node's own identifier may split. |
| `EvictionLimit` | 5 | The failed requests in a row that make a contact stale. |
| `RequestTimeout` | 2 seconds | How long a request waits for its response. |
| `BucketRefreshInterval` | 1 hour | How long a bucket goes without a lookup before it is refreshed. |
| `RepublishInterval` | 1 hour | How long a replica waits before this node republishes it. |
| `OriginatorRepublishInterval` | 23 hours | How often a node republishes the pairs it published, an hour short of the paper's 24 hours so that the renewal arrives before the copies expire. |
| `RepublishParallelism` | 10 | The pairs a republication sends out at once, each with a lookup of its own. |
| `ValueLifetime` | 24 hours | How long the copies of a published pair live at other nodes unless its publisher republishes it. |
| `MaintenanceInterval` | 1 minute | How often the node removes expired copies and starts a refresh and a republication. |
| `ChannelIdleTimeout` | 10 minutes | How long a peer's channel stays open after it carries an answer to the node or a request from a proven endpoint. |
| `MaxValueLength` | 32 KiB | The largest value a node publishes or stores, at most 60,000 bytes so that a STORE fits in one datagram. |
| `MaxPeers` | 10,000 | The most peers a node keeps a channel for at once, at least `BucketCapacity`. |
| `MaxPeersPerAddress` | 16 | The most peers at one IP address a node keeps a channel for at once, at most `MaxPeers`. |
| `TokenLifetime` | 10 minutes | How long a token proves its endpoint, which is between half this time and this time after it was given. |
| `MaxStoredPairs` | 65,536 | The most pairs a node holds for other nodes in each of its replica and cache storages. |
| `MaxStoredBytes` | 64 MiB | The most value bytes a node holds for other nodes in each of those storages. |
| `MaxStoredPairsPerSource` | 4,096 | The most pairs one IP address may have stored in each of those storages, at most `MaxStoredPairs`. |
| `MaxStoredBytesPerSource` | 4 MiB | The most value bytes one IP address may have stored in each of those storages, at most `MaxStoredBytes`. |

## Choices

- The bucket depth in the split rule is the length of the bucket's prefix, as the paper defines it. The book's code measures the prefix that the bucket's contacts share, which can be longer, so it can split a bucket that the paper's rule keeps whole.
- A contact is replaced only once it is stale and a replacement exists, as section 4.1 of the paper describes, so a dropped datagram does not cost a node its place.
- FIND_NODE and FIND_VALUE answers leave out every contact whose last request failed, which the paper does not do. The contact stays in the node's own table, where the node keeps asking it, and is named again once it is seen. Without this, nodes go on naming the nodes that left until they are replaced, so after many nodes leave, lookups find fewer than k running nodes and republication cannot restore k copies. A node that drops one reply is left out of answers until it next replies.
- `KademliaStoreResponse.Stored` tells the publisher whether the pair was stored, so `StoreAsync` returns the nodes that hold it.
- The paper refreshes, after joining, the buckets further away than the closest neighbour. A routing table that has just joined holds few contacts in one bucket, so `BootstrapAsync` refreshes the distance ranges themselves, one for each leading bit the node shares with its closest neighbour, whether or not a bucket covers them yet.
- The paper republishes a node's own pairs every 24 hours and expires pairs 24 hours after publication, so a renewal sent at the next maintenance run would reach the other nodes after their copies expired. A node republishes an hour earlier, and the publisher keeps its own pairs until the application removes them.
- A STORE of the value a node holds keeps the later expiry, so the replicas that other nodes republish with what remains of an old lifetime cannot undo a renewal.
- A response must echo its request's random identifier before it ends the request's wait, and an answer with more than k contacts is refused, which bounds what one peer can add to a lookup.
- Tokens follow BitTorrent's BEP 5, where a peer must show the token from an earlier answer before it may announce, and extend it to FIND_NODE and FIND_VALUE, whose answers the node withholds until the requester proves its endpoint. The paper has no tokens.
- A contact enters the routing table only once it has answered, so the paper's rule of recording every sender as seen applies only to senders that answered. A forged request can no longer place a contact in the table, receive hand-over STOREs or claim an identifier before the genuine node.
- A node does not refuse a STORE for a key whose k closest nodes it is not among. After nodes join or leave, the nodes that republish a pair may know other k closest nodes than this one does, so such a check would refuse valid republications. The storage limits bound what a peer can store instead.
- Every message starts with a version byte and a network identifier, which the paper does not have. They let a later version change the layout without being misread, and keep the nodes of two networks out of each other's routing tables.
- A value validator decides which pairs a node stores and which found values it accepts. The paper leaves values unchecked, and so does a node without a validator.

## Not implemented

- Persistence. The storages are in memory unless the node is given other `IKademliaStorage` implementations, which the library does not include, and the routing table starts empty.
- NAT traversal and dual-stack sockets. A node listens on one address family and reaches its peers at the endpoints their datagrams came from.
- The paper's exponential back-off, which stops sending requests to an unresponsive contact for a growing interval. Here a contact is asked again at once and becomes stale after `EvictionLimit` failures in a row.
- Rate limits. The node bounds the channels and the stored pairs a peer can hold, but not how often it asks.
- Defences against Sybil and eclipse attacks. Values are opaque and unchecked unless the application gives its nodes a validator, and a lookup runs until its shortlist has answered or its token is cancelled, so peers that name fabricated contacts, up to k in each answer, can prolong it.

## Contents

| Type | Kind | Purpose |
|---|---|---|
| [`IKademliaRequestHandler`](IKademliaRequestHandler.cs) | interface | Answers the protocol's four requests for one endpoint, which `KademliaProtocol.Build` composes into a `Protocol`. |
| [`IKademliaStorage`](IKademliaStorage.cs) | interface | Holds the key-value pairs of one role of a node, such as the pairs it published, as a synchronized object whose scopes make several members one step, with its usage in total and per source. |
| [`IKademliaValueValidator`](IKademliaValueValidator.cs) | interface | Decides which pairs a node stores for other nodes and which values its lookups accept. |
| [`KademliaBucket`](KademliaBucket.cs) | record | Snapshot of one bucket, with its prefix, depth, contacts, replacements and last lookup. |
| [`KademliaContact`](KademliaContact.cs) | record | A node's identifier and the UDP endpoint that reaches it. |
| [`KademliaContactAdmission`](KademliaContactAdmission.cs) | enum | What adding a contact did, which is added, updated, pending, unverified or refused. |
| [`KademliaContactSerializer`](KademliaContactSerializer.cs) | class | Serializes a contact as its identifier followed by its endpoint, refusing an endpoint that names no single node. |
| [`KademliaContactsSerializer`](KademliaContactsSerializer.cs) | class | Serializes the contacts a message names as their count and each contact, refusing a count the message cannot hold. |
| [`KademliaFindNodeRequest`](KademliaFindNodeRequest.cs) | record | The paper's FIND_NODE, which asks for the contacts closest to a target. |
| [`KademliaFindNodeRequestSerializer`](KademliaFindNodeRequestSerializer.cs) | class | Serializes a FIND_NODE request. |
| [`KademliaFindNodeResponse`](KademliaFindNodeResponse.cs) | record | Up to k contacts closest to the target. |
| [`KademliaFindNodeResponseSerializer`](KademliaFindNodeResponseSerializer.cs) | class | Serializes a FIND_NODE response. |
| [`KademliaFindValueRequest`](KademliaFindValueRequest.cs) | record | The paper's FIND_VALUE, which asks for a key's value or else the closest contacts. |
| [`KademliaFindValueRequestSerializer`](KademliaFindValueRequestSerializer.cs) | class | Serializes a FIND_VALUE request. |
| [`KademliaFindValueResponse`](KademliaFindValueResponse.cs) | record | The value, or the contacts closest to the key when the node does not hold it. |
| [`KademliaFindValueResponseSerializer`](KademliaFindValueResponseSerializer.cs) | class | Serializes a FIND_VALUE response. |
| [`KademliaID`](KademliaID.cs) | struct | 160-bit identifier with XOR distance, unsigned ordering, prefix arithmetic and SHA-1 keys. |
| [`KademliaIDSerializer`](KademliaIDSerializer.cs) | class | Serializes an identifier as its 20 big-endian bytes. |
| [`KademliaMemoryStorage`](KademliaMemoryStorage.cs) | class | Holds key-value pairs in memory. |
| [`KademliaMessage`](KademliaMessage.cs) | abstract record | Base of every request and response, with the sender's network and identifier, the random identifier, the token and the withheld flag. |
| [`KademliaMessageSerializerBase<TMessage>`](KademliaMessageSerializerBase.cs) | abstract class | Writes and reads the message header, starting with the protocol version, around the fields that each message serializer adds. |
| [`KademliaNode`](KademliaNode.cs) | class | The node, which joins a network, publishes, finds and maintains key-value pairs over one UDP socket, and answers the protocol's requests. Its [source files](#node-source-files) are listed below. |
| [`KademliaNodeBuilder`](KademliaNodeBuilder.cs) | class | Builds a node from an identifier, settings, storages, a validator, a logger and a clock of the application's own, with a default for each. |
| [`KademliaPingRequest`](KademliaPingRequest.cs) | record | The paper's PING. |
| [`KademliaPingRequestSerializer`](KademliaPingRequestSerializer.cs) | class | Serializes a PING request. |
| [`KademliaPingResponse`](KademliaPingResponse.cs) | record | Answers a PING. |
| [`KademliaPingResponseSerializer`](KademliaPingResponseSerializer.cs) | class | Serializes a PING response. |
| [`KademliaProtocol`](KademliaProtocol.cs) | static class | Builds the wire protocol as a `Protocol`, with the eight messages under their type codes and the four requests answered by a handler, and names the protocol's version. |
| [`KademliaRoutingTable`](KademliaRoutingTable.cs) | class | The buckets of contacts, with the split rule, replacements, stale contacts and closest-contact queries, including one that leaves out contacts whose last request failed, and events for the contacts that enter and leave. |
| [`KademliaSettings`](KademliaSettings.cs) | record | The node's parameters, whose defaults are the paper's values where it gives one. |
| [`KademliaStoreRequest`](KademliaStoreRequest.cs) | record | The paper's STORE, with the pair's lifetime and whether it is a cached copy. |
| [`KademliaStoreRequestSerializer`](KademliaStoreRequestSerializer.cs) | class | Serializes a STORE request. |
| [`KademliaStoreResponse`](KademliaStoreResponse.cs) | record | Answers a STORE with whether the pair was stored. |
| [`KademliaStoreResponseSerializer`](KademliaStoreResponseSerializer.cs) | class | Serializes a STORE response. |
| [`KademliaStorageUsage`](KademliaStorageUsage.cs) | record | The pairs a storage holds and the length of their values together. |
| [`KademliaStoredValue`](KademliaStoredValue.cs) | record | A held pair, with when it was last stored, when it expires and the address that stored it. |

### Node source files

`KademliaNode` is one class in six files, each of which holds one aspect of the node.

| File | Holds |
|---|---|
| [`KademliaNode.cs`](KademliaNode.cs) | The node's parts and identity, its start and disposal, and the background work that disposal waits for. |
| [`KademliaNode.Lookups.cs`](KademliaNode.Lookups.cs) | The operations an application asks of the node, which are `BootstrapAsync`, `PingAsync`, `StoreAsync`, `FindValueAsync` and `FindNodeAsync`, and the paper's lookup that they share. |
| [`KademliaNode.Requests.cs`](KademliaNode.Requests.cs) | The node's answers to its peers' requests, with the admission that every request passes, the tokens that prove a requester's endpoint and the protocol's four handlers. |
| [`KademliaNode.Peers.cs`](KademliaNode.Peers.cs) | The channel and orchestrator of each peer, the requests the node sends on them, the sweep that closes idle channels and what a sighting of a contact sets off. |
| [`KademliaNode.Values.cs`](KademliaNode.Values.cs) | The three storages, the validator, the `ValueStored` and `ValueRemoved` events, republication and expiry. |
| [`KademliaNode.Maintenance.cs`](KademliaNode.Maintenance.cs) | The maintenance loop and the bucket refresh. |
