# Kademlia

A Kademlia distributed hash table node that stores and finds key-value pairs among its peers over UDP, with its identifiers, routing table, storages and wire messages.

The node follows the Kademlia paper by Petar Maymounkov and David Mazières and the design of Marc Clifton's book *The Kademlia Protocol Succinctly*, from which it takes the separate storages for published, replicated and cached pairs and the replacement contacts of full buckets. It is written anew on this Framework's [protocols](../../Sphere10.Framework.Communications/Protocol/README.md), [UDP server](../../Sphere10.Framework.Communications/UDP/README.md), synchronized collections, serializers and scheduler, and the [choices](#choices) below say where it differs from the book's code. All types are in the `Sphere10.Framework.Communications.Protocols` namespace. The WinForms tester's **Protocols** block has a Kademlia DHT screen that runs a network of these nodes on the loopback interface.

```csharp
await using var node = new KademliaNode(new IPEndPoint(IPAddress.Any, 4000));
node.Start();
await node.Bootstrap(new IPEndPoint(IPAddress.Parse("192.0.2.10"), 4000));
await node.Store(KademliaID.FromKey("greeting"), Encoding.UTF8.GetBytes("hello"));
var value = await node.FindValue(KademliaID.FromKey("greeting"));
```

## Identifiers and routing

`KademliaID` is a 160-bit identifier held as big-endian bytes, so bit 0 is the most significant bit of byte 0. Nodes and keys share the identifier space, the distance between two identifiers is their XOR, and identifiers compare as unsigned integers, so comparing two distances compares closeness. `KademliaID.Random()` draws a node's identifier from the cryptographic random generator, and `FromKey` hashes a key with SHA-1, as the paper does.

`KademliaRoutingTable` keeps up to k contacts in each bucket of a binary tree of identifier ranges, the least recently seen first. A full bucket splits when its range contains the node's own identifier, or when its depth is not a multiple of b, which is the rule of the paper's accelerated lookups. The depth is the length of the bucket's prefix. A contact for a full bucket that cannot split waits among the bucket's replacements, the most recently seen first, and the node pings the bucket's least recently seen contact, one ping at a time. A contact that fails `EvictionLimit` requests in a row is stale, and the newest replacement takes its place as soon as there is one. Without a replacement a stale contact stays, so a node whose own network fails keeps its table. `GetClosestAnsweringContacts` leaves out the contacts whose last request failed, and the node answers its peers with it. An identifier keeps the endpoint it was first seen at until it leaves the table, so a node cannot take another node's place by sending its identifier from elsewhere.

## Messages

Each node builds a `Protocol` with `ProtocolBuilder` and gives the channel of every peer of its `UDPServer` its own `ProtocolOrchestrator`. The paper's four RPCs are the request and response pairs of `KademliaPingRequest`, `KademliaStoreRequest`, `KademliaFindNodeRequest` and `KademliaFindValueRequest`, and the node awaits each response with `ProtocolOrchestrator.SendRequest`. Every message carries the sender's identifier, which the recipient records as seen, and a random identifier that the response echoes. A response that does not echo the request's random identifier leaves the request waiting, so a forged response cannot end it, and a response from another node than the one asked counts as a failed request.

The serializers write each field explicitly and check every length against the bytes the message has left before they allocate. The contact serializer refuses an endpoint that names no single node, which is port 0, an unspecified address, the IPv4 broadcast address or a multicast address, so a message that carries one is dropped. The protocol's serializer factory holds `object` and the eight messages and nothing else, under the type codes from `SerializerFactory.UserTypeCodeStart + 0x4B00` onwards, so a peer cannot make a node build any other type.

## Lookups, storage and maintenance

A lookup starts from the k closest contacts the node knows. Each round asks the α closest contacts not yet asked, or all of the k closest not yet asked after a round that found no closer contact, and the lookup ends once the k closest contacts that did not fail have all answered. An answer that names more than k contacts breaks the protocol and counts as a failed request, which is why the nodes of one network share k. `FindNode` returns those contacts. `Store` holds the pair in the node's `OriginatorStorage` and stores it at the k closest nodes, which hold it in their `ReplicaStorage`. The node serves and republishes its own pairs until they are removed from `OriginatorStorage`, while the copies at other nodes expire. A node declines a value larger than its `MaxValueLength` and says so in its response. A STORE of the value a node already holds keeps the later of the two expiries, so a republication that carries what remains of an old lifetime never cuts a renewed lifetime short. Pairs carry no version, so of two different values under one key the one stored last wins. `FindValue` answers from the node's own storages when it can, and otherwise stops its lookup at the first value. It then stores the value, marked as cached, at the closest node that answered without it, which keeps the copy in its `CacheStorage` for `ValueLifetime` halved once for every node the lookup found closer to the key than that node. A copy that would live less than a second is not stored.

A node that learns a new contact hands it the pairs whose k closest nodes it joins, provided no other known node is closer to the pair's key than the node itself. `Bootstrap` pings a known node to learn its identifier, looks up its own identifier and then looks up a random identifier in every distance range farther away than its closest neighbour, so that nodes across the network learn of it.

The maintenance job runs every `MaintenanceInterval` on the `Scheduler` the node was given, which is `Scheduler.Asynchronous` by default, and skips an interval while its previous run is still going. It removes expired replicas and cached copies, closes the channels whose idle deadline has passed, refreshes the buckets that had no lookup for `BucketRefreshInterval` and republishes what is due. A replica is due `RepublishInterval` after it was last stored or republished, and is stored at the k closest nodes again with what remains of its lifetime. A published pair is due `OriginatorRepublishInterval` after its last publication, and is stored again with a renewed `ValueLifetime`. Each pair is read again when its turn comes, and a pair that a STORE or the application replaced meanwhile keeps its replacement. `RefreshBuckets`, `Republish` and `ExpireValues` run these duties on demand, and the `TimeProvider` given to the node decides the time they see.

A new channel must carry a valid message within `RequestTimeout`, and every message keeps it open for `ChannelIdleTimeout`, so datagrams that open channels without a valid message are swept at the next run. The node keeps channels for at most `MaxPeers` peers. Beyond them a datagram from a new peer is dropped and a request to a new peer fails, without counting against that peer.

## Settings

`KademliaSettings.Default` holds the values below, which are the paper's where it gives one, apart from `OriginatorRepublishInterval`. Change a value with a `with` expression. The nodes of one network must share `BucketCapacity` and should share the intervals. A node validates its settings when it is created, which refuses a value out of range and requires `OriginatorRepublishInterval` and `MaintenanceInterval` together to be shorter than `ValueLifetime`.

| Setting | Default | Meaning |
|---|---|---|
| `BucketCapacity` | 20 | The paper's k, which is the contacts a bucket holds, the nodes a lookup returns and the nodes a pair is stored at. |
| `LookupParallelism` | 3 | The paper's α, which is the requests a lookup round sends at once. |
| `DigitBits` | 5 | The paper's b, which decides how deep the buckets that exclude the node's own identifier may split. |
| `EvictionLimit` | 5 | The failed requests in a row that make a contact stale. |
| `RequestTimeout` | 2 seconds | How long a request waits for its response. |
| `BucketRefreshInterval` | 1 hour | How long a bucket goes without a lookup before it is refreshed. |
| `RepublishInterval` | 1 hour | How long a replica waits before this node republishes it. |
| `OriginatorRepublishInterval` | 23 hours | How often a node republishes the pairs it published, an hour short of the paper's 24 hours so that the renewal arrives before the copies expire. |
| `ValueLifetime` | 24 hours | How long the copies of a published pair live at other nodes unless its publisher republishes it. |
| `MaintenanceInterval` | 1 minute | How often the maintenance job runs. |
| `ChannelIdleTimeout` | 10 minutes | How long a peer's channel stays open without traffic. |
| `MaxValueLength` | 32 KiB | The largest value a node publishes or stores, at most 60,000 bytes so that a STORE fits in one datagram. |
| `MaxPeers` | 10,000 | The most peers a node keeps a channel for at once, at least `BucketCapacity`. |

## Choices

- The bucket depth in the split rule is the length of the bucket's prefix, as the paper defines it. The book's code measures the prefix that the bucket's contacts share, which can be longer, so it can split a bucket that the paper's rule keeps whole.
- A contact is replaced only once it is stale and a replacement exists, as section 4.1 of the paper describes, so a dropped datagram does not cost a node its place.
- FIND_NODE and FIND_VALUE answers leave out every contact whose last request failed, which the paper does not do. The contact stays in the node's own table, where the node keeps asking it, and is named again once it is seen. Without this, nodes go on naming the nodes that left until they are replaced, so after many nodes leave, lookups find fewer than k running nodes and republication cannot restore k copies. A node that drops one reply is left out of answers until it next replies.
- `KademliaStoreResponse.Stored` tells the publisher whether the pair was stored, so `Store` returns the nodes that hold it.
- The paper refreshes, after joining, the buckets further away than the closest neighbour. A routing table that has just joined holds few contacts in one bucket, so `Bootstrap` refreshes the distance ranges themselves, one for each leading bit the node shares with its closest neighbour, whether or not a bucket covers them yet.
- The paper republishes a node's own pairs every 24 hours and expires pairs 24 hours after publication, so a renewal sent at the next maintenance run would reach the other nodes after their copies expired. A node republishes an hour earlier, and the publisher keeps its own pairs until the application removes them.
- A STORE of the value a node holds keeps the later expiry, so the replicas that other nodes republish with what remains of an old lifetime cannot undo a renewal.
- A response must echo its request's random identifier before it ends the request's wait, and an answer with more than k contacts is refused, which bounds what one peer can add to a lookup.

## Not implemented

- Persistence. The storages are in memory unless the node is given other `IKademliaStorage` implementations, and the routing table starts empty.
- NAT traversal and dual-stack sockets. A node listens on one address family and reaches its peers at the endpoints their datagrams came from.
- The paper's exponential back-off, which stops sending requests to an unresponsive contact for a growing interval. Here a contact is asked again at once and becomes stale after `EvictionLimit` failures in a row.
- Defences against Sybil and eclipse attacks and against forged values. Values are opaque and unsigned, and a lookup runs until its shortlist has answered or its token is cancelled, so peers that name fabricated contacts, up to k in each answer, can prolong it.

## Contents

| Type | Kind | Purpose |
|---|---|---|
| [`IKademliaStorage`](IKademliaStorage.cs) | interface | Holds the key-value pairs of one role of a node, such as the pairs it published, with conditional replacement and removal. |
| [`KademliaBucket`](KademliaBucket.cs) | record | Snapshot of one bucket, with its prefix, depth, contacts, replacements and last lookup. |
| [`KademliaContact`](KademliaContact.cs) | record | A node's identifier and the UDP endpoint that reaches it. |
| [`KademliaContactAdmission`](KademliaContactAdmission.cs) | enum | What adding a contact did, which is added, updated, pending or refused. |
| [`KademliaContactSerializer`](KademliaContactSerializer.cs) | class | Serializes a contact as its identifier followed by its endpoint, refusing an endpoint that names no single node. |
| [`KademliaFindNodeRequest`](KademliaFindNodeRequest.cs) | class | The paper's FIND_NODE, which asks for the contacts closest to a target. |
| [`KademliaFindNodeRequestSerializer`](KademliaFindNodeRequestSerializer.cs) | class | Serializes a FIND_NODE request. |
| [`KademliaFindNodeResponse`](KademliaFindNodeResponse.cs) | class | Up to k contacts closest to the target. |
| [`KademliaFindNodeResponseSerializer`](KademliaFindNodeResponseSerializer.cs) | class | Serializes a FIND_NODE response. |
| [`KademliaFindValueRequest`](KademliaFindValueRequest.cs) | class | The paper's FIND_VALUE, which asks for a key's value or else the closest contacts. |
| [`KademliaFindValueRequestSerializer`](KademliaFindValueRequestSerializer.cs) | class | Serializes a FIND_VALUE request. |
| [`KademliaFindValueResponse`](KademliaFindValueResponse.cs) | class | The value, or the contacts closest to the key when the node does not hold it. |
| [`KademliaFindValueResponseSerializer`](KademliaFindValueResponseSerializer.cs) | class | Serializes a FIND_VALUE response. |
| [`KademliaID`](KademliaID.cs) | struct | 160-bit identifier with XOR distance, unsigned ordering, prefix arithmetic and SHA-1 keys. |
| [`KademliaIDSerializer`](KademliaIDSerializer.cs) | class | Serializes an identifier as its 20 big-endian bytes. |
| [`KademliaMemoryStorage`](KademliaMemoryStorage.cs) | class | Holds key-value pairs in memory. |
| [`KademliaMessage`](KademliaMessage.cs) | abstract class | Base of every request and response, with the sender's identifier and the random identifier. |
| [`KademliaMessageSerializerBase<TMessage>`](KademliaMessageSerializerBase.cs) | abstract class | Writes the message header and gives the message serializers bounded value and contact readers. |
| [`KademliaNode`](KademliaNode.cs) | class | The node, which joins a network, publishes, finds and maintains key-value pairs over one UDP socket. |
| [`KademliaPingRequest`](KademliaPingRequest.cs) | class | The paper's PING. |
| [`KademliaPingRequestSerializer`](KademliaPingRequestSerializer.cs) | class | Serializes a PING request. |
| [`KademliaPingResponse`](KademliaPingResponse.cs) | class | Answers a PING. |
| [`KademliaPingResponseSerializer`](KademliaPingResponseSerializer.cs) | class | Serializes a PING response. |
| [`KademliaRoutingTable`](KademliaRoutingTable.cs) | class | The buckets of contacts, with the split rule, replacements, stale contacts and closest-contact queries, including one that leaves out contacts whose last request failed. |
| [`KademliaSettings`](KademliaSettings.cs) | record | The node's parameters, whose defaults are the paper's values where it gives one. |
| [`KademliaStoreRequest`](KademliaStoreRequest.cs) | class | The paper's STORE, with the pair's lifetime and whether it is a cached copy. |
| [`KademliaStoreRequestSerializer`](KademliaStoreRequestSerializer.cs) | class | Serializes a STORE request. |
| [`KademliaStoreResponse`](KademliaStoreResponse.cs) | class | Answers a STORE with whether the pair was stored. |
| [`KademliaStoreResponseSerializer`](KademliaStoreResponseSerializer.cs) | class | Serializes a STORE response. |
| [`KademliaStoredValue`](KademliaStoredValue.cs) | record | A held pair, with when it was last stored and when it expires. |
