# Protocol

Message protocols of typed commands, request and response exchanges, two- and three-way handshakes and numbered modes, run by a `ProtocolOrchestrator` over a `ProtocolChannel` byte transport.

A `Protocol` holds a `ProtocolHandshake`, one or more `ProtocolMode` handler tables and a `SerializerFactory` for its message types. A mode maps message types to command handlers, request handlers, response handlers keyed by request and response type, and message generators. `ProtocolBuilder` composes a protocol with `WithHandshake`, `AddCommand`, `OnCommand`, `AddRequest`, `OnRequest`, `OnRequestResponse` and `SetMode`, and `Build()` validates that the handshake and every mode's handler tables are set and that every message type has a serializer, throwing `ProtocolBuilderException` otherwise. The `Action*` handler classes adapt delegates, and the `*HandlerBase` classes are the bases for handwritten handlers. All types here are in the `Sphere10.Framework.Communications` namespace.

`ProtocolChannel` is the abstract transport. Subclasses implement `OpenInternalAsync`, `CloseInternalAsync`, `ReceiveBytesInternalAsync`, `TrySendBytesInternalAsync` and `IsConnectionAlive`, and the base runs the receive loop and raises open, close and byte events. The TCP, UDP, WebSocket and pipe channels are in the sibling folders of this [Communications project](../README.md). `ProtocolOrchestrator` opens the channel when needed, performs the handshake, wraps each message in a `ProtocolMessageEnvelope` with its dispatch type and request ID, serializes envelopes with `ProtocolMessageEnvelopeSerializer`, and dispatches received messages to the active mode. `SendRequestAsync<TResponse>` sends a request and returns its response. It records the request before queuing it, so even an immediate response finds it, and runs the response handler of the request's exchange, if it has one, before the wait ends. The wait fails when the request cannot be serialized or an open channel fails to send it, when the response is of a type that neither a response handler nor the request handler declares for the request, when the response handler throws, or with a `ProtocolException` when the response is not a `TResponse`. It is cancelled when its token is cancelled, when `FinishAsync` runs, or when the channel closed before the request could be sent. An overload takes a filter, and a response that is not a `TResponse` or that the filter refuses raises `MessageError` and leaves the request waiting for another, so a response forged for the request's ID cannot end the wait. The filter runs while the orchestrator matches responses to requests, so it must be quick and must not call the orchestrator. A request sent with `SendMessage` is recorded once it is sent and stays recorded, even after its response, so prefer `SendRequestAsync` for a request that expects one answer. `StartAsync` waits for the handshake to finish without observing its cancellation token, and `RunToEndAsync` waits until the channel closes or the token is cancelled.

Sending queues a message and returns. Messages leave through the channel one at a time, in the order they were queued, and the orchestrator awaits each send. A send that the transport has not completed therefore holds no thread, however many orchestrators are sending, as long as the channel's `TrySendBytesInternalAsync` awaits its transport. A channel that blocks there, as `AnonymousPipe` does on Windows while the pipe drains, holds a thread for as long as it blocks.

A channel counts the work that needs it open. `TryEnterUseScope` marks such work until its scope is disposed, and `InUse` says whether any is in progress. The channel is in use while the handlers of `ReceivedBytes` take a message. The orchestrator keeps it in use while a received message waits for its handler or the handler runs, while a message waits to be sent, and while a request sent with `SendRequestAsync` awaits its response. A request the orchestrator received therefore keeps the channel in use until its response has left. An orchestrator that is never started keeps the messages it received in its queue, so its channel stays in use and `TryRetire` returns false. Start every orchestrator, or close its channel with `CloseAsync`. `TryRetire` retires a channel that nothing uses, after which no use scope opens, so code that closes idle channels retires each one first and closes it only when that succeeded. Such a close cuts off no answer. `CloseAsync` alone closes the channel whatever uses it.

```csharp
if (channel.TryRetire())
	await channel.CloseAsync();
```

Three points of this mechanism are design decisions, accepted by the Framework's owner on 31 December 2026, and not gaps to close:

- **It lives on `ProtocolChannel`.** Every transport therefore has use scopes and retirement, although only `KademliaNode` retires its channels today. The TCP, WebSocket and pipe channels close as before, and nothing there closes idle ones.
- **`CloseAsync` and `UDPServer.CloseChannelAsync` close a channel whatever uses it.** A close is an order, and the answers in progress are cut off. Only code that asks with `TryRetire` first is protected from that.
- **An orchestrator that is never started keeps its channel in use.** The messages it received wait in its queue, and each holds a use until a handler takes it, so such a channel is never retired. Its owner starts the orchestrator or closes the channel.

A request needs a response handler only when something must happen for every response, whoever sent the request. `OnRequest`, `AddRequest(IRequestHandler)` and an `AddRequest` whose child builder sets no response handler register the request handler alone. Its response type declares the exchange, `Build()` requires a serializer for it, and the sender takes the response from `SendRequestAsync`. A response to such a request that nobody awaits, as after `SendMessage`, raises `MessageError`. `OnRequestResponse` and `HandleResponseWith` add a response handler, which runs before an awaited request returns. Both ends run an orchestrator of the same protocol over their channels, here the channels of two `UDPServer`s:

```csharp
var protocol = new ProtocolBuilder()
	.OnRequest<string, string>(text => text.ToUpperInvariant())
	.Build();

var orchestrator = new ProtocolOrchestrator(await clientServer.GetChannelAsync(serverEndpoint), protocol);
await orchestrator.StartAsync(cancellationToken);
var answer = await orchestrator.SendRequestAsync<string>("hello", cancellationToken);
```

`ProtocolBuilder` gives its protocol a `Factory` of its own, which copies the registrations of the base factory passed to its constructor, or of `SerializerFactory.Default` when none is passed. `AddSerializers` and `AutoBuildSerializers` register into that copy, so `BaseFactory` never changes. A `Protocol` created without the builder copies `SerializerFactory.Default`. The default factory includes serializers for `Type` and `Assembly`, which load the type or assembly the bytes name, so a protocol that faces untrusted peers starts from a factory of its own, as the [Kademlia](../../Sphere10.Framework.Communications.Protocols/Kademlia/README.md) node does. Serializer registration is described in the core [Serialization](../../Sphere10.Framework/Serialization/README.md) domain.

## Contents

| Type | Kind | Purpose |
|---|---|---|
| [`Acknowledge3WayHandshakeDelegate<THandshake, TAck, TVerack>`](HandshakeDelegates.cs) | delegate | Final step of a three-way handshake, where the initiator checks the verification acknowledgement. |
| [`Action2WayHandshakeHandler<THandshake, TAck>`](Action2WayHandshakeHandler.cs) | class | Two-way handshake handler built from generate, receive and verify delegates, with `Void` as its verification type. |
| [`Action3WayHandshakeHandler<THandshake, TAck, TVerack>`](Action3WayHandshakeHandler.cs) | class | Three-way handshake handler built from generate, receive, verify and acknowledge delegates. |
| [`ActionCommandHandler`](ActionCommandHandler.cs) | class | Untyped command handler that runs an `Action<ProtocolOrchestrator, object>`. |
| [`ActionCommandHandler<TMessage>`](ActionCommandHandlerT.cs) | class | Typed command handler that runs an `Action<ProtocolOrchestrator, TMessage>`. |
| [`ActionMessageGeneratorT<TMessage>`](ActionMessageGeneratorT.cs) | class | Message generator that creates a message with a `Func<ProtocolOrchestrator, TMessage>`. |
| [`ActionRequestHandler`](ActionRequestHandler.cs) | class | Untyped request handler that returns the response of a delegate. |
| [`ActionRequestHandler<TRequest, TResponse>`](ActionRequestHandlerT.cs) | class | Typed request handler that returns the response of a `Func<ProtocolOrchestrator, TRequest, TResponse>`. |
| [`ActionResponseHandler`](ActionResponseHandler.cs) | class | Untyped response handler that runs a delegate with the request and its response. |
| [`ActionResponseHandler<TRequest, TResponse>`](ActionResponseHandlerT.cs) | class | Typed response handler that runs an `Action<ProtocolOrchestrator, TRequest, TResponse>`. |
| [`CommandHandlerBase`](CommandHandlerBase.cs) | abstract class | Base command handler declaring its message type and an untyped `Execute`. |
| [`CommandHandlerBase<TMessage>`](CommandHandlerBaseT.cs) | abstract class | Typed command handler base that casts the message and calls the typed `Execute`. |
| [`CommunicationRole`](CommunicationRole.cs) | enum | Server or client side of a channel. |
| [`GenerateHandshakeDelegate<THandshake>`](HandshakeDelegates.cs) | delegate | Creates the initiator's handshake message. |
| [`HandshakeHandlerBase`](HandshakeHandlerBase.cs) | abstract class | Untyped handshake handler base with generate, receive, verify and acknowledge steps. |
| [`HandshakeHandlerBase<THandshake, TAck, TVerack>`](HandshakeHandlerBaseT.cs) | abstract class | Typed handshake handler base that seals the untyped steps and casts to the typed ones. |
| [`HandshakeOutcome`](HandshakeOutcome.cs) | enum | Result of a handshake step, which is accepted, too busy, report or block. |
| [`ICommandHandler`](ICommandHandler.cs) | interface | Executes a received command message of a declared type. |
| [`ICommandHandler<TMessage>`](ICommandHandlerT.cs) | interface | Typed command handler with a default untyped `Execute`. |
| [`IHandshakeHandler`](IHandshakeHandler.cs) | interface | Untyped generate, receive, verify and acknowledge steps of a handshake. |
| [`IHandshakeHandler<THandshake, TAck, TVerack>`](IHandshakeHandlerT.cs) | interface | Typed handshake steps with default untyped implementations. |
| [`IMessageGenerator`](IMessageGenerator.cs) | interface | Creates an outgoing message for an orchestrator. |
| [`IMessageGenerator<TMessage>`](IMessageGeneratorT.cs) | interface | Typed message generator with a default untyped `Execute`. |
| [`IRequestHandler`](IRequestHandler.cs) | interface | Answers a request of a declared type with a response of a declared type. |
| [`IRequestHandler<TRequest, TResponse>`](IRequestHandlerT.cs) | interface | Typed request handler with a default untyped `Execute`. |
| [`IResponseHandler`](IResponseHandler.cs) | interface | Handles a received response together with the request that caused it. |
| [`IResponseHandler<TRequest, TResponse>`](IResponseHandlerT.cs) | interface | Typed response handler with a default untyped `Execute`. |
| [`MessageGeneratorBase`](MessageGeneratorBase.cs) | abstract class | Base message generator with an untyped `Execute`. |
| [`MessageGeneratorBase<TMessage>`](MessageGeneratorBaseT.cs) | abstract class | Typed message generator base whose subclasses implement `ExecuteInternal`. |
| [`Protocol`](Protocol.cs) | class | Protocol definition of handshake, modes and serializer factory, with `AddMode` and `Validate`. |
| [`ProtocolChannel`](ProtocolChannel.cs) | abstract class | Disposable byte transport with open and close lifecycle, state, timeouts, a receive loop and byte events. It counts the work that uses it and retires only when unused. |
| [`ProtocolChannelInitiator`](ProtocolChannelInitiator.cs) | enum | Whether the local or the remote end initiated a channel. |
| [`ProtocolChannelState`](ProtocolChannelState.cs) | enum | Channel opening, open, closing or closed. |
| [`ProtocolDispatchType`](ProtocolDispatchType.cs) | enum | Envelope kind, which is a command, request or response. |
| [`ProtocolException`](ProtocolException.cs) | class | `SoftwareException` for protocol runtime errors. |
| [`ProtocolHandshake`](ProtocolHandshake.cs) | class | Handshake definition with type, initiator, handler and the sync, ack and verack message types. |
| [`ProtocolHandshakeType`](ProtocolHandshakeType.cs) | enum | No handshake, two-way or three-way. |
| [`ProtocolMessageEnvelope`](ProtocolMessageEnvelope.cs) | class | Wire envelope carrying a dispatch type, request ID and message. |
| [`ProtocolMessageEnvelopeSerializer`](ProtocolMessageEnvelopeSerializer.cs) | class | Serializes an envelope as a marker, dispatch type, request ID, payload length and payload. |
| [`ProtocolMode`](ProtocolMode.cs) | class | Numbered table of request, response and command handlers and message generators, with `Validate`. |
| [`ProtocolOrchestrator`](ProtocolOrchestrator.cs) | class | Runs a protocol over a channel with the handshake, queued sending and receiving, dispatch to handlers, awaited requests, and state and message events. |
| [`ProtocolOrchestratorQueue`](ProtocolOrchestratorQueue.cs) | enum | Inbound or outbound queue, reported with message errors. |
| [`ProtocolOrchestratorState`](ProtocolOrchestratorState.cs) | enum | Orchestrator not started, handshaking, started or finished. |
| [`ReceiveHandshakeDelegate<THandshake, TAck>`](HandshakeDelegates.cs) | delegate | Responder step that inspects a handshake and returns an outcome and acknowledgement. |
| [`RequestHandlerBase`](RequestHandlerBase.cs) | abstract class | Base request handler declaring request and response types and an untyped `Execute`. |
| [`RequestHandlerBase<TRequest, TResponse>`](RequestHandlerBaseT.cs) | abstract class | Typed request handler base that seals the untyped `Execute`. |
| [`ResponseHandlerBase`](ResponseHandlerBase.cs) | abstract class | Base response handler declaring request and response types and an untyped `Execute`. |
| [`ResponseHandlerBase<TRequest, TResponse>`](ResponseHandlerBaseT.cs) | abstract class | Typed response handler base that seals the untyped `Execute`. |
| [`Verify2WayHandshakeDelegate<THandshake, TAck>`](HandshakeDelegates.cs) | delegate | Initiator step that verifies the acknowledgement of a two-way handshake. |
| [`Verify3WayHandshakeDelegate<THandshake, TAck, TVerack>`](HandshakeDelegates.cs) | delegate | Initiator step that verifies an acknowledgement and returns a verification acknowledgement. |

### Builder

| Type | Kind | Purpose |
|---|---|---|
| [`ProtocolBuilder`](Builder/ProtocolBuilder.cs) | class | Fluent composition of handshake, modes, commands and requests with or without response handlers, ending in a validated `Build()`. |
| [`ProtocolBuilderException`](Builder/ProtocolException.cs) | class | `SoftwareException` thrown when a built protocol fails validation or a builder is misused. |
| [`ProtocolCommandBuilder<TMessage>`](Builder/ProtocolCommandBuilder.cs) | class | Configures the handler of one command type from a delegate or handler instance. |
| [`ProtocolHandshakeBuilder`](Builder/ProtocolHandshakeBuilder.cs) | class | Selects a two-way or three-way handshake and configures its delegates through nested builders. |
| [`ProtocolRequestBuilder<TRequest>`](Builder/ProtocolRequestBuilder.cs) | class | Configures the request handler of one request type and, when one is wanted, its response handler through a nested `ResponseBuilder`. |
