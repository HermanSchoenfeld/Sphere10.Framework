# Communications 3.3 migration

Framework 3.3.0 changes the UDP server, the protocol channels, the protocol orchestrator, the processing queue and the length-prefixed serializers of the core library, and the Kademlia node in ways that break source, binary or wire compatibility with 3.2.7 and 3.2.8. Recompile against 3.3.0 and upgrade every peer of a network together. This guide lists each change and what to do about it.

## UDP server

These changes apply to code written for 3.2.7. Code written for 3.2.8 meets only the last two rows. The server's methods that return a task are also renamed, as [Channel and UDP server method names](#channel-and-udp-server-method-names) lists, and this section uses the new names for 3.3.0.

| Change | 3.2.7 | 3.3.0 | What to do |
|---|---|---|---|
| `ChannelCreated` and `ChannelDestroyed` | Public delegate fields, raised with `InvokeAsync` | Events, raised synchronously | Subscribe with `+=`. Assigning the field no longer compiles, and an assembly built against 3.2.7 fails with `MissingFieldException`. |
| `UDPServerChannel` constructor | Public | Internal | Take a channel from `GetChannelAsync` or from `ChannelCreated`. |
| When the handlers run | On another thread, possibly after the channel carried datagrams | `ChannelCreated` runs before the channel carries its first datagram, on the thread that creates it, while the server changes its channels | Attach what must see all of a channel's traffic, such as a `ProtocolOrchestrator`, in the handler. Follow the rule below. |
| Channel limits | None | `MaxChannels`, added in 3.2.8, and `MaxChannelsPerAddress`, both unlimited by default | Set both when the server faces untrusted peers, and close idle channels, as `KademliaNode` does. |
| Closing a channel | Only `CloseChannel` made the server forget it | Any close does, including the channel's own `CloseAsync()` and `ProtocolOrchestrator.FinishAsync()`, and `ChannelDestroyed` is raised once | Nothing, unless code kept a closed channel to reuse it. The endpoint's next datagram or `GetChannelAsync` creates a new channel. |

Handlers of `ChannelCreated`, and of `ChannelDestroyed` when `CloseChannelAsync` closed the channel, run while the server holds its channel-change gate. A handler that calls `GetChannelAsync` or `CloseChannelAsync`, or waits for work that does, deadlocks. Start that work on its own task, which runs once the handler has returned:

```csharp
server.ChannelCreated += channel => {
	// The orchestrator sees the channel's first datagram
	var orchestrator = new ProtocolOrchestrator(channel, protocol);
	_ = orchestrator.StartAsync(CancellationToken.None);

	// Opening another channel waits for this change to finish, so it runs on its own task
	_ = Task.Run(async () => await server.GetChannelAsync(relayEndpoint));
};
```

## Message envelope

The 3.2.7 envelope writer wrote the payload length as an `Int64` while its reader read an `Int32`, so no orchestrator could read a 3.2.7 envelope, not even a 3.2.7 one. From 3.2.8 an envelope is the marker, the dispatch type as a byte, the request ID as an `Int32`, the payload length as an `Int32` and the payload. Peers on 3.2.7 cannot exchange messages with peers on 3.2.8 or later.

## Orchestrator method names

The methods of `ProtocolOrchestrator` that return a task now end in `Async`, as the Framework's asynchronous methods do. Only the names change.

| 3.2.8 | 3.3.0 |
|---|---|
| `Start()`, `Start(TimeSpan)`, `Start(CancellationToken)` | `StartAsync` with the same parameters |
| `TryStart(CancellationToken)` | `TryStartAsync` |
| `Finish()` | `FinishAsync` |
| `RunToEnd()`, `RunToEnd(CancellationToken)` and the static `RunToEnd(channel, protocol, cancellationToken, logger)` | `RunToEndAsync` with the same parameters |
| `SendRequest<TResponse>(request, cancellationToken)` and its overload with a filter | `SendRequestAsync<TResponse>` with the same parameters |

`SendMessage` returns nothing and keeps its name. The protected `ProcessSendMessage(envelope)`, which returned `bool`, is `ProcessSendMessageAsync(envelope)` and returns `Task<bool>`. See [Sending no longer holds a thread](#sending-no-longer-holds-a-thread).

## Channel and UDP server method names

The methods of `ProtocolChannel`, of the channels that derive from it and of `UDPServer` that return a task end in `Async` as well. Only the names change. A channel class written for 3.2.8 must rename its overrides, because the template methods it implements are renamed too.

| Type | 3.2.8 | 3.3.0 |
|---|---|---|
| `ProtocolChannel`, for callers | `Open`, `TryOpen`, `Close`, `TrySendBytes`, `TryWaitClose` | `OpenAsync`, `TryOpenAsync`, `CloseAsync`, `TrySendBytesAsync`, `TryWaitCloseAsync` |
| `ProtocolChannel`, for subclasses | `OpenInternal`, `CloseInternal`, `BeginClose`, `ReceiveBytesInternal`, `TrySendBytesInternal`, `ReceiveLoop`, `StopReceiveLoop` | `OpenInternalAsync`, `CloseInternalAsync`, `BeginCloseAsync`, `ReceiveBytesInternalAsync`, `TrySendBytesInternalAsync`, `ReceiveLoopAsync`, `StopReceiveLoopAsync` |
| `AnonymousPipe` | `TrySendString`, `TryWaitForString`, and `OpenPipeInternal` for subclasses | `TrySendStringAsync`, `TryWaitForStringAsync`, `OpenPipeInternalAsync` |
| `UDPServer` | `Run`, `GetChannel`, `CloseChannel` | `RunAsync`, `GetChannelAsync`, `CloseChannelAsync` |

Members that return no task keep their names. These are `StartReceiveLoop` and `IsConnectionAlive` of a channel, `Stop` of the server, the events, and `TrySendBytes` of `ServerWebSocketsChannelHub`.

## Sending no longer holds a thread

Until 3.2.8 the orchestrator's outgoing queue blocked a thread-pool thread on each send until the channel had completed it. A process with one orchestrator for each peer, as a Kademlia node has, could tie up a pool thread for every peer whose send was slow. In 3.3.0 the orchestrator awaits each send. Messages still leave one at a time and in the order they were queued, and `SendMessage` still queues and returns.

| What you have | What to do |
|---|---|
| A class derived from `ProtocolOrchestrator` that calls `ProcessSendMessage` | Call `await ProcessSendMessageAsync(envelope)`. The method was not virtual and is not now. |
| A channel class of your own | Await the transport in `TrySendBytesInternalAsync`. A send that blocks there still holds a thread for as long as it blocks. |
| A `TCPChannel` | Nothing. Its send connected and wrote synchronously inside an asynchronous method, and it now awaits both. A send to an endpoint that does not answer reports false when the time its caller allowed is up, where it used to wait for the operating system's connect timeout. |
| An `AnonymousPipe` on Windows | Nothing, but know that each send still waits on a worker thread until the other end has read the previous line. Windows offers no asynchronous form of that wait. |
| A `MessageError` handler for outbound messages that looks for `AggregateException` | Match the exception itself. A channel send that threw reached the handler wrapped in an `AggregateException`, because the send was waited on with `.Result`. It is awaited now, so the handler gets the channel's own exception, such as the `WebSocketException` or `TaskCanceledException` of a WebSocket channel. |

`ProcessingQueue<T>` of the core library, which carries the orchestrator's queues, changes with it.

- It accepts an asynchronous processor: `Func<T, Task>`, `Func<T, Task<bool>>` or `Func<T, Task<Result>>`, each with or without a queue to use. The queue awaits the processor for each item and starts the next item when it has completed.
- An `async` lambda or a lambda that returns a `Task`, such as `async item => await HandleAsync(item)` or `item => SendAsync(item)`, bound to the `Action<T>` constructor in 3.2.8. The queue did not wait for it, so items overlapped. An exception from an `async` lambda was rethrown on the thread pool and ended the process, and one from a lambda that returned its task was lost with the task. Compiled against 3.3.0, the same lambda binds to an asynchronous constructor without a warning: `Func<T, Task<bool>>` or `Func<T, Task<Result>>` when its task gives a `bool` or a `Result`, so a `false` or failed result raises `Failed`, and `Func<T, Task>` otherwise. Each item then runs alone until its task completes, and an exception raises `Errors`. A processor that awaits something only a later item of the same queue provides now waits for good: start that work without awaiting it, or give it a queue of its own. A lambda that returns a `ValueTask` without `async` still binds to `Action<T>` and is still not waited for.
- A processor of the form `Func<T, bool>` passed without a queue had its result ignored, so `Succeeded` was raised for an item it reported as failed. `Failed` is raised for it now, as it was when a queue was passed.
- An item that arrived at the instant the queue finished its last one could stay in the queue until the next item arrived. It is processed now. In an orchestrator that item is a message, so in 3.2.8 a request or its response could wait for the channel's next message, and a request with a timeout could fail against a peer that had answered. A Kademlia node then counted a failure against that peer and left it out of the lookup.

## Requests cut off by a closing channel

`ProtocolOrchestrator.SendRequestAsync` now cancels a request that a closed or closing channel kept from being sent, as `FinishAsync()` cancels the requests awaiting a response. In 3.2.8 such a request failed with a `ProtocolException` ("Failed to transmit request …") when its send ran after the channel had started closing, and was cancelled when `Finish` came first. Code that treated that exception as the end of the conversation should catch `OperationCanceledException` instead. A send that fails on an open channel still fails with a `ProtocolException`.

## Channels in use

A `ProtocolChannel` now counts the work that needs it open, so code that closes idle channels can ask the channel first.

| Member | What it does |
|---|---|
| `TryEnterUseScope(out IDisposable scope)` | Marks work that needs the channel open until the scope is disposed. Returns false on a retired channel. |
| `InUse` | Whether any use scope is open. |
| `TryRetire()` | Retires the channel if nothing uses it, after which no use scope opens. The caller then closes the channel. |
| `Retired` | Whether the channel was retired, has begun to close, or closed by itself when its connection was lost. |

The channel is in use while the handlers of `ReceivedBytes` take a message. A `ProtocolOrchestrator` keeps its channel in use while a received message waits for its handler or the handler runs, while a message waits to be sent and while `SendRequestAsync` awaits a response. A request it received therefore keeps the channel in use until its response has left. A `UDPServer` closes a retired channel when a datagram arrives for it, and gives the datagram to a new channel.

In 3.2.8, code that closed the idle channels of a `UDPServer` on a timer could close one between a peer's request and the answer, which lost the answer. Retire the channel first:

```csharp
if (channel.TryRetire())
	await server.CloseChannelAsync(channel);
```

Code that closes only the channels it has finished with changes nothing. `CloseAsync` and `CloseChannelAsync` still close a channel whatever uses it.

## Requests without a response handler

`ProtocolBuilder` no longer requires a response handler for a request. `OnRequest<TRequest, TResponse>`, `AddRequest(IRequestHandler)` and an `AddRequest` whose child builder sets no response handler register the request handler alone, and the sender takes the response from `SendRequestAsync`. Protocols that registered an empty response handler for this keep working, and can drop it:

```csharp
var protocol = new ProtocolBuilder()
	.OnRequest<string, string>(text => text.ToUpperInvariant())
	.Build();
```

Three things change for existing code. `ProtocolRequestBuilder<TRequest>.Build()` returns a null response handler instead of throwing when none was set, and so does the registration that `AddRequest(requestBuild, out registration)` returns. `Build()` now also requires a serializer for the response type of every request handler, which a protocol with a response handler for each request already had. A response to a request that has no response handler and that nobody awaits raises `MessageError`, as a response without a handler always did.

## Lengths and counts that announce more than the stream holds

The serializers of byte arrays, strings, arrays and collections in the core library write a length or a count and then the bytes or items. Until 3.2.8 a reader took that number at its word and reserved an array, a buffer or a collection of that size before it had read anything, so a few damaged or hostile bytes could make a process reserve gigabytes. From 3.3.0 the number is trusted only as far as the stream holds what it announces. Bytes that 3.2.8 wrote read back unchanged.

| Serializer | 3.2.8 | 3.3.0 |
|---|---|---|
| `ByteArraySerializer` | Allocated the announced length, and returned a shorter array when the stream ended early | Throws `InvalidDataException` for a length beyond the bytes the stream holds, before it allocates |
| `StringSerializer` | Took a buffer of the announced length, and returned the string of the bytes that had arrived when the stream ended early | Throws `InvalidDataException` for a length beyond the bytes the stream holds, before it takes the buffer |
| `StringSerializer`, a negative length or one above the longest array | `ArgumentOutOfRangeException` or `NotImplementedException` | `InvalidDataException` |
| `ArraySerializer<T>`, `EnumerableSerializer<T>` and the serializers that derive from `CollectionSerializerBase` | Created the array or the collection with the announced count, then failed with `EndOfStreamException` when the items ran out | Throw `InvalidDataException` for a count that the bytes left in the stream cannot hold. A count that the stream cannot vouch for reserves at most 4,096 items, and the array or collection grows as its items arrive. |
| The same serializers, a negative count | `OverflowException` or `ArgumentOutOfRangeException` | `InvalidDataException` |
| `EndianBinaryReader.ReadBytes(count)` | Allocated `count` bytes, then trimmed the array to the bytes that had arrived | Returns the same bytes, and reserves only what the stream is known to hold, or grows the array in steps of 64 KB and doubling when the stream cannot tell |

Code that relied on a shorter byte array or string from a stream that ended early should catch `InvalidDataException` instead. `StringSerializer` still throws `InvalidOperationException` for a length above its own `MaximumByteCount`, and checks that before it looks at the stream.

A stream vouches for a count when it can seek, so that it knows its length, and when the item serializer is one of the Framework's that states the fewest bytes one item takes. The serializers of constant size, the length-prefixed ones, `ReferenceSerializer<TItem>` (one byte) and `CompositeSerializer<TItem>` (the sum of its members) state theirs. Decorators and serializers of your own state none. A collection of their items is not refused up front, and its reservation is capped as the table says. The members that carry this are internal to the core library, so 3.3.0 adds no public API for it.

`CollectionSerializerBase.Activate(capacity)` receives a capacity that may now be below the count of the items that follow. A collection serializer of your own that indexed into a fixed-size store of that capacity should add its items instead, as the Framework's do.

Two cases are not bounded. A stream that cannot seek vouches for nothing, so a truncated collection fails with `EndOfStreamException` when its items run out, after reserving no more than the items that arrived. An array that a `ReferenceSerializer<TItem>` wraps must exist in full before its first item is read, because its items may refer back to it. It is reserved as announced when nothing vouches for its count, which is the case on a stream that cannot seek and for items whose serializer states no minimum, a serializer of your own included. Read such graphs from a buffer that holds the whole message, as `DeserializeBytes` and the protocol orchestrator do.

## The constant size of a reference serializer

`ReferenceSerializer<TItem>` writes a discriminator byte before every item. It writes a null as that byte alone and an instance it has already written as that byte and an index. Until 3.2.8 it reported the constant size of the serializer it wraps, which was one byte short for a value and wrong for a null or a reference. A composite or a tuple with such a member reported a constant size in turn.

| Serializer | 3.2.8 | 3.3.0 |
|---|---|---|
| `ReferenceSerializer<TItem>` around a constant-size serializer, in a mode that supports nulls or references (the default does) | `IsConstantSize` true, `ConstantSize` that of the inner serializer | `IsConstantSize` false, `ConstantSize` -1 |
| The same with `ReferenceSerializerMode.None` | `ConstantSize` that of the inner serializer | `IsConstantSize` true, `ConstantSize` one byte more |
| `CompositeSerializer<TItem>` and the tuple serializers with such a member | Constant size | Variable size |
| `ConstantSizeReferenceTypeSerializer<TItem>` and `AsNullableConstantSize()` | Constant size, the inner size and one byte | Unchanged |

The bytes written are the same as before. What changes is the choice that code makes from the report. A unique Object Space index over a member of a class type with fixed-size fields took the fixed-size layout in 3.2.8 and failed at the first save with "Static serializer wrote 9 bytes expected 8". In 3.3.0 it is a checksum index and works. Identifiers and other member indexes choose their layout from the same report. Where you need a constant size for a nullable reference type, wrap the serializer with `AsNullableConstantSize()` or `AsConstantSize(length)`, which pad to it.

`Tools.Crypto.HMAC(CHF, key, data)` is new, with an overload that writes into a span and `Tools.Crypto.GetHMACSizeBytes`. Code that created `HMACSHA256` and its siblings itself can call it instead.

## Kademlia

The Kademlia node first shipped in 3.2.8, in `Sphere10.Framework.Communications.Protocols`. Every 3.3.0 message starts with a version byte and a network identifier, carries a token and a withheld flag after its two identifiers, and writes a value's length as a `UInt32`, so 3.3.0 nodes and 3.2.8 nodes cannot talk to each other.

| 3.2.8 | 3.3.0 | What to do |
|---|---|---|
| `KademliaRoutingTable.Add(contact, out leastRecentlySeen)` | `Add(contact, answered, out leastRecentlySeen)`, which admits a contact only when `answered` is true and returns `Unverified` otherwise | Pass true for a contact that answered a request of the node. |
| `KademliaRoutingTable.RecordFailure(KademliaID)` | `RecordFailure(KademliaContact)`, which counts only against the contact at that endpoint | Pass the contact the failed request went to. |
| `KademliaContactAdmission` | Adds `Unverified` | Handle the new value in switches. |
| `IKademliaStorage` with `Replace(expected, replacement)` and `Remove(KademliaStoredValue)`, which compare and write in one step | Extends `ISynchronizedObject`, has no `Replace`, removes by key with `Remove(KademliaID)`, and adds `Usage` and `GetUsage(IPAddress)` | Take the storage's write scope around the members that must be one step, in place of the two conditional members. An implementation supplies the scopes, for which `KademliaMemoryStorage` derives from `SynchronizedObject`, and keeps the pairs and value bytes it holds, in total and for each `Source`. |
| `KademliaStoredValue(Key, Value, StoredOn, ExpiresOn)` | Adds an optional trailing `Source` | Nothing for pairs the application sets. A deconstruction takes a fifth variable. |
| `KademliaMessage` and the eight messages are classes | Records with init-only properties, which add `NetworkID`, `Token`, `Withheld` and `MaxTokenLength` | Set a message's properties when creating it, and copy it with a `with` expression. The node fills in the network and the token. |
| `KademliaNode(localEndpoint, id, settings, storages…, logger, scheduler, timeProvider)` | `KademliaNode(localEndpoint, settings, logger)`, and `KademliaNodeBuilder` for every other part | Build a node that needs an identifier, storages, a validator or a clock of its own with `new KademliaNodeBuilder(endpoint).WithID(…).Build()`. The node runs its own maintenance loop, so there is no scheduler to pass. |
| `Bootstrap`, `Ping`, `Store`, `FindValue`, `FindNode`, `RefreshBuckets`, `Republish` | `BootstrapAsync`, `PingAsync`, `StoreAsync`, `FindValueAsync`, `FindNodeAsync`, `RefreshBucketsAsync`, `RepublishAsync`, and the new `CloseIdleChannelsAsync` | Rename the calls. `Start` and `ExpireValues` return nothing and keep their names. |
| The node builds its protocol in its constructor | `KademliaProtocol.Build(IKademliaRequestHandler)` builds it, and the node is the handler | Nothing for a node. Another endpoint builds the protocol with a handler of its own. |
| `KademliaContactSerializer.Instance`, and `MinimumSize` as an `int` constant | No shared instance, and `MinimumSize` is a static `long` property | Create the serializer with `new`. |
| `KademliaMessageSerializerBase<TMessage>` with a `HeaderSize` constant, `DeserializeBody(senderID, randomID, reader, context)` and static value and contact helpers | `HeaderSize` is a static property, `DeserializeBody(reader, context)` creates the message without its header, and `ByteArraySerializer` and `KademliaContactsSerializer` replace the helpers | In a serializer of your own, return the message's own fields and own the two serializers in fields. |
| `KademliaNode` | Copies the values `StoreAsync` is given and `FindValueAsync` returns, and raises `ValueStored` and `ValueRemoved` | Stop relying on a shared array. |
| `KademliaRoutingTable` | Adds the `ContactAdded` and `ContactRemoved` events and the `Contacts` snapshot | Follow a node by its events in place of polling it. |
| No check of values | `IKademliaValueValidator`, which a builder gives the node | Nothing. A node without a validator accepts every value, as before. |
| `KademliaSettings` | Adds `NetworkID` (0), `RepublishParallelism` (10), `MaxPeersPerAddress` (16), `TokenLifetime` (10 minutes), `MaxStoredPairs`, `MaxStoredBytes`, `MaxStoredPairsPerSource` and `MaxStoredBytesPerSource` | Give the nodes of one network the same `NetworkID`. Raise `MaxPeersPerAddress` for nodes that share a host, as below. |

Nodes on one host share an IP address, so a test network or a demonstration on the loopback address needs a higher limit:

```csharp
var settings = KademliaSettings.Default with { MaxPeersPerAddress = KademliaSettings.Default.MaxPeers };
```

The node also behaves differently in ways a caller can notice:

- A contact enters the routing table only once it has answered a request of the node. A node that receives a request learns its sender only after the sender answers the node's ping, so the table fills one round trip later than in 3.2.8.
- A FIND_NODE or FIND_VALUE from an endpoint that has not proven itself gets a token alone, and a STORE without a valid token is refused. A node repeats such a request once with the token, so the first exchange with a peer costs one extra round trip.
- A STORE is refused when it would take a storage, or the address it came from, beyond the storage limits, and when the node's validator refuses its value.
- A node leaves a request of another network unanswered and counts an answer of another network as a failed request. A message of another version is refused when it is read.
- A value lookup passes over a value that is larger than `MaxValueLength` or that the node's validator refuses, counts it as a failed request of the node that returned it, and goes on to the other nodes. In 3.2.8 it returned the first value it was given.
- Expired copies are removed at every maintenance interval, even while an earlier refresh or republication still runs, and idle channels are swept at every `RequestTimeout`. Both run on a loop the node owns, which starts with `Start` and is paced by real time. The refresh and the republication are separate runs, so neither waits for the other, and a republication sends out `RepublishParallelism` pairs at a time.
- The sweep closes no channel that is in use. In 3.2.8 it could close a channel between the arrival of a peer's request and the node's answer, which lost the answer, and the peer then counted a failed request against a running node.
- The node chooses the pairs to hand over to a new contact in the background, where 3.2.8 chose them before the request that revealed the contact returned. A node that holds many pairs therefore no longer delays that request.
- Disposing a node waits for its maintenance and for the requests it sent on its own account. A disposed node throws `ObjectDisposedException` from every operation, where 3.2.8 returned no value and no contacts, and a lookup that the disposal cut off throws it too.
- A lookup whose closest known contact fails goes back to asking α contacts a round once a round brings a contact closer than those left. In 3.2.8 it kept asking all of the k closest until it ended.
