// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Communications;

/// <summary>
/// Responsible for orchestrating a protocol over a channel. The responsibilities here include message-based communications,
/// handshaking, request-response workflow, command workflow.
/// </summary>
/// <remarks>
/// The response to a request sent with <see cref="SendMessage(ProtocolDispatchType, object)"/> is handed to its response handler alone, while
/// <see cref="SendRequestAsync{TResponse}(object, CancellationToken)"/> also returns the response to the awaiting sender. An exchange registered without
/// a response handler has only the awaiting sender to take its response.
///
/// Messages leave through the channel one at a time, in the order they were queued. The orchestrator awaits each send, so a send that
/// the transport has not completed holds no thread, however many orchestrators are sending, when the channel's own send is asynchronous.
/// A channel that blocks in its send, as <see cref="AnonymousPipe"/> does on Windows while the pipe drains, still holds a thread for it.
///
/// The orchestrator keeps its channel in use, through <see cref="ProtocolChannel.TryEnterUseScope"/>, while a received message waits for its
/// handler or the handler runs, while a message waits to be sent, and while a request sent with
/// <see cref="SendRequestAsync{TResponse}(object, CancellationToken)"/> awaits its response. A request it received therefore keeps the channel in use
/// until its response has left, so an owner that closes only the channels it could retire with <see cref="ProtocolChannel.TryRetire"/> cuts no
/// answer off.
/// </remarks>
public class ProtocolOrchestrator {
	public const int DefaultTimeoutMS = 5000;
	private readonly SynchronizedDictionary<int, UnfulfilledRequest> _unfulfilledRequests; // TODO add expiration (awaited requests leave when their wait ends)
	private ProtocolOrchestratorState _state;
	private int _activeMode;
	private readonly Synchronized<int> _messageID;
	private HandshakeState _handshakeState;
	private object _handshakeSync, _handshakeAck, _handshakeVerack;
	private readonly TaskCompletionSource<bool> _handshakeFinishedTrigger;
	private readonly ProcessingQueue<QueuedMessage> _outgoingMessages;
	private readonly ProcessingQueue<QueuedMessage> _incomingMessages;


	public event EventHandlerEx<ProtocolMessageEnvelope> ReceivedMessage;
	public event EventHandlerEx<ProtocolMessageEnvelope> SentMessage;
	public event EventHandlerEx<ProtocolOrchestratorState> StateChanged;
	public event EventHandlerEx<ProtocolOrchestratorQueue, ProtocolMessageEnvelope, Exception> MessageError;

	public ProtocolOrchestrator(ProtocolChannel channel, Protocol protocol) {
		Guard.ArgumentNotNull(channel, nameof(channel));
		Guard.ArgumentNotNull(protocol, nameof(protocol));
		var result = protocol.Validate();
		Guard.Argument(result.IsSuccess, nameof(protocol), result.ErrorMessages.ToParagraphCase());
		_unfulfilledRequests = new SynchronizedDictionary<int, UnfulfilledRequest>();
		Channel = channel;
		Protocol = protocol;
		ActiveMode = 0;
		_messageID = new Synchronized<int>(0);
		_state =ProtocolOrchestratorState.NotStarted;
		_handshakeState = HandshakeState.NotStarted;
		_handshakeSync = _handshakeAck = _handshakeVerack = null;
		_handshakeFinishedTrigger = new TaskCompletionSource<bool>();
		_outgoingMessages = new ProcessingQueue<QueuedMessage>(SendQueuedMessageAsync);
		_incomingMessages = new ProcessingQueue<QueuedMessage>(ReceiveQueuedMessage);
		_incomingMessages.Errors += (queued, error) => MessageError?.InvokeAsync(ProtocolOrchestratorQueue.Inbound, queued.Envelope, error);
		_outgoingMessages.Errors += (queued, error) => MessageError?.InvokeAsync(ProtocolOrchestratorQueue.Outbound, queued.Envelope, error);
		Channel.ReceivedBytes += ProcessReceivedBytes;
		Channel.Closed += async () => await FinishAsync();
		Channel.Closed += () => _handshakeFinishedTrigger.TrySetCanceled(CancellationToken.None);

	}

	public ProtocolChannel Channel { get; }

	public Protocol Protocol { get; }

	public ProtocolOrchestratorState State {
		get => _state;
		set {
			if (_state == value)
				return;
			_state = value;
			NotifyStateChanged(_state);
		}
	}

	public int ActiveMode {
		get => _activeMode;
		set {
			Guard.Ensure(Protocol is not null, "Protocol not set");
			Guard.ArgumentInRange(value, 0, Protocol.Modes.Length, nameof(value), "Protocol has no such mode");
			_activeMode = value;
			//_messageID.Value = 0;  // do not reset message id on mode-change
			EnvelopeSerializer = new ProtocolMessageEnvelopeSerializer(Protocol.Factory.GetSerializer<object>());
		}
	}

	public ILogger Logger { get; init; } = new NoOpLogger();

	protected ProtocolMessageEnvelopeSerializer EnvelopeSerializer { get; private set; }

	public static async Task RunToEndAsync(ProtocolChannel channel, Protocol protocol, CancellationToken cancellationToken, ILogger logger = null) {
		var orchestrator = new ProtocolOrchestrator(channel, protocol) { Logger = logger ?? new NoOpLogger() };
		await orchestrator.StartAsync(cancellationToken);
		await orchestrator.RunToEndAsync(cancellationToken);
	}

	public Task StartAsync() => StartAsync(Channel.DefaultTimeout);

	public Task StartAsync(TimeSpan timeout) => StartAsync(new CancellationTokenSource(timeout).Token);

	public async Task StartAsync(CancellationToken cancellationToken) {
		if (!await TryStartAsync(cancellationToken))
			throw new InvalidOperationException("Protocol orchestrator failed to start");
	}

	public async Task<bool> TryStartAsync(CancellationToken cancellationToken) {
		CheckState(ProtocolOrchestratorState.NotStarted);

		// Open channel if closed
		if (Channel.State != ProtocolChannelState.Open)
			if (!await Channel.TryOpenAsync())
				return false;

		// Handshake needs to complete before it is started
		if (Protocol.Handshake.Type != ProtocolHandshakeType.None) {
			BeginHandshake();
		} else {
			State = ProtocolOrchestratorState.Started;
		}

		// Enable in/out message processing now (never loses a message)
		_incomingMessages.Enabled = true;
		_outgoingMessages.Enabled = true;

		if ( /* startWaitsForHandshake && */ Protocol.Handshake.Type != ProtocolHandshakeType.None) {
			await _handshakeFinishedTrigger.Task;
		}

		return State == ProtocolOrchestratorState.Started;
	}

	/// <summary>
	/// Closes the channel if it is open, marks the orchestrator finished and cancels the wait of every request sent with
	/// <see cref="SendRequestAsync{TResponse}(object, CancellationToken)"/>.
	/// </summary>
	public async Task FinishAsync() {
		if (Channel.State.IsIn(ProtocolChannelState.Open, ProtocolChannelState.Opening)) {
			await Channel.CloseAsync();
		}
		State = ProtocolOrchestratorState.Finished;

		// Awaited requests will get no response now, so they are taken from the table and their waits cancelled
		KeyValuePair<int, UnfulfilledRequest>[] awaitedRequests;
		using (_unfulfilledRequests.EnterWriteScope()) {
			awaitedRequests = _unfulfilledRequests.Where(x => x.Value.Completion is not null).ToArray();
			foreach (var awaitedRequest in awaitedRequests)
				_unfulfilledRequests.Remove(awaitedRequest.Key);
		}
		foreach (var awaitedRequest in awaitedRequests)
			awaitedRequest.Value.Completion.SetCanceled();
	}

	public Task RunToEndAsync() => RunToEndAsync(default);

	public async Task RunToEndAsync(CancellationToken cancellationToken) {
		CheckState(ProtocolOrchestratorState.Started);
		// Run until channel closed by other end (or cancelled by token)
		var tcs = new TaskCompletionSource();
		cancellationToken.Register(async () => {
			// cancellation token wants to cancel, so call Finish here (will trigger Finish state changed event)
			if (State != ProtocolOrchestratorState.Finished)
				await FinishAsync();
		});
		StateChanged += state => {
			// Method blocks until finished state is triggered
			if (state == ProtocolOrchestratorState.Finished)
				tcs.SetResult();
		};
		await tcs.Task;
	}

	public void SendMessage(ProtocolDispatchType dispatchType, object message) {
		CheckState(ProtocolOrchestratorState.Started, ProtocolOrchestratorState.Handshaking);
		int requestID;
		using (_messageID.EnterWriteScope())
			requestID = ++_messageID.Value;
		var envelope = new ProtocolMessageEnvelope {
			DispatchType = dispatchType,
			RequestID = requestID,
			Message = message
		};
		SendMessage(envelope);
	}

	public virtual void SendMessage(ProtocolMessageEnvelope envelope) {
		Enqueue(_outgoingMessages, envelope);
	}

	/// <summary>Sends <paramref name="request"/> and returns its response, once the response handler registered for the pair, if there is one, has run.</summary>
	/// <remarks>
	/// The request is registered before it is queued, so a fast response always finds it, and its first response fulfils it. A send that fails on an
	/// open channel faults the wait, while <see cref="Finish"/>, or the closing of the channel before the request was sent, cancels it, and cancelling
	/// <paramref name="cancellationToken"/> abandons it. Once the wait has ended the request is forgotten, so a response that arrives later raises
	/// <see cref="MessageError"/>. A response of another type than <typeparamref name="TResponse"/> faults the wait with a <see cref="ProtocolException"/>.
	/// </remarks>
	public Task<TResponse> SendRequestAsync<TResponse>(object request, CancellationToken cancellationToken)
		=> SendRequestAsync<TResponse>(request, null, cancellationToken);

	/// <summary>
	/// Sends <paramref name="request"/> and returns the first response that <paramref name="accept"/> accepts, once the response handler registered
	/// for the pair, if there is one, has run.
	/// </summary>
	/// <remarks>
	/// A response that is not a <typeparamref name="TResponse"/>, or that <paramref name="accept"/> refuses, raises <see cref="MessageError"/> and
	/// leaves the request waiting for another, so a response forged for its request ID does not end the wait. With a null
	/// <paramref name="accept"/> the first response fulfils the request, as with <see cref="SendRequestAsync{TResponse}(object, CancellationToken)"/>. The filter
	/// runs while the orchestrator matches responses to requests, so it must be quick and must not call the orchestrator.
	/// </remarks>
	public async Task<TResponse> SendRequestAsync<TResponse>(object request, Func<TResponse, bool> accept, CancellationToken cancellationToken) {
		// Only a started orchestrator sends requests
		Guard.ArgumentNotNull(request, nameof(request));
		CheckState(ProtocolOrchestratorState.Started);

		// Register the request under a new ID before it is queued, with the filter its responses must pass
		int requestID;
		using (_messageID.EnterWriteScope())
			requestID = ++_messageID.Value;
		var awaitedRequest = new UnfulfilledRequest(request, new TaskCompletionSource<object>(TaskCreationOptions.RunContinuationsAsynchronously),
			accept is null ? null : response => response is TResponse typedResponse && accept(typedResponse));
		_unfulfilledRequests.Add(requestID, awaitedRequest);

		// Send it and wait for its response, forgetting the request however the wait ends. The channel is in use for as long.
		using var use = Channel.TryEnterUseScope(out var scope) ? scope : null;
		try {
			SendMessage(new AwaitedRequestEnvelope {
				DispatchType = ProtocolDispatchType.Request,
				RequestID = requestID,
				Message = request
			});
			var response = await awaitedRequest.Completion.Task.WithCancellationToken(cancellationToken);
			return response is TResponse typedResponse
				? typedResponse
				: throw new ProtocolException($"Request '{request.GetType().Name}' was answered with '{response?.GetType().Name ?? "null"}' " +
					$"rather than '{typeof(TResponse).Name}' (mode: {ActiveMode})");
		} finally {
			_unfulfilledRequests.Remove(requestID);
		}
	}

	/// <summary>Sends one queued message through the channel and returns whether it left. The outgoing queue awaits it before it starts the next.</summary>
	protected async Task<bool> ProcessSendMessageAsync(ProtocolMessageEnvelope envelope) {
		// A message that cannot be serialized never reaches the channel
		if (!Tools.Lambda.Try( () => EnvelopeSerializer.SerializeBytesLE(envelope), out var data, out var error)) {
			Logger.Exception(error, "Failed to serialize message envelope");
			// An awaited request that cannot be sent fails at once rather than waiting until its sender gives up
			if (TryTakeAwaitedRequest(envelope, out var unserializedRequest))
				unserializedRequest.Completion.SetException(error);
			return false;
		}

		// The send is awaited, so the queue holds no thread while the channel has it
		if (!await Channel.TrySendBytesAsync(data, Channel.DefaultTimeout)) {
			Logger.Error("Failed to transmit message envelope");
			// An awaited request that a closed or closing channel kept from being sent is cancelled, as Finish cancels the requests awaiting a response,
			// while one that an open channel failed to send fails
			if (TryTakeAwaitedRequest(envelope, out var untransmittedRequest)) {
				if (Channel.State != ProtocolChannelState.Open)
					untransmittedRequest.Completion.SetCanceled();
				else
					untransmittedRequest.Completion.SetException(new ProtocolException($"Failed to transmit request {envelope.RequestID} (mode: {ActiveMode})"));
			}
			return false;
		}

		// A message that left is announced and, if it is a request, recorded for its response
		NotifySentMessage(envelope);
		ProcessSentMessage(envelope);
		return true;
	}

	protected void ProcessReceivedBytes(ReadOnlyMemory<byte> bytes) {
		if (!Tools.Lambda.Try( () => EnvelopeSerializer.DeserializeBytesLE(bytes.Span), out var envelope, out var error)) {
			// Deal with problematic channel here (blacklist)
			Logger.Exception(error, $"Failed to deserialize message envelope (byte length: {bytes.Length})");
			// TODO: behaviour on error?
			return;
		}

		// In Started mode, the orchestrator pushes received messages down the usual pipeline
		NotifyReceivedMessage(envelope);
		Enqueue(_incomingMessages, envelope); // calls ProcessReceivedMessage one-at-a-time
	}

	protected virtual void ProcessReceivedMessage(ProtocolMessageEnvelope envelope) {
		CheckState(ProtocolOrchestratorState.Started, ProtocolOrchestratorState.Handshaking);
		if (State == ProtocolOrchestratorState.Handshaking) {
			AdvanceHandshakeStep(envelope);
		} else {
			switch (envelope.DispatchType) {
				case ProtocolDispatchType.Command:
					ProcessReceivedCommand(envelope.Message);
					break;
				case ProtocolDispatchType.Request:
					ProcessReceivedRequest(envelope.RequestID, envelope.Message);
					break;
				case ProtocolDispatchType.Response:
					ProcessReceivedResponse(envelope.RequestID, envelope.Message);
					break;
			}
		}
	}

	/// <summary>
	/// Records a sent request so its response finds it. A request sent with <see cref="SendRequestAsync{TResponse}(object, CancellationToken)"/> was recorded before it
	/// was queued.
	/// </summary>
	protected virtual void ProcessSentMessage(ProtocolMessageEnvelope envelope) {
		// Recording an awaited request again could revive one that its response has already taken
		if (envelope.DispatchType == ProtocolDispatchType.Request && envelope is not AwaitedRequestEnvelope) {
			_unfulfilledRequests[envelope.RequestID] = new UnfulfilledRequest(envelope.Message, null, null);
		}
	}

	protected virtual void ProcessReceivedCommand(object command) {
		var commandType = command.GetType();
		var commandHandler = ResolveCommandHandler(commandType);
		RunHandler(() => {
			try {
				commandHandler.Execute(this, command);
			} catch (Exception error) {
				Logger.Exception(error, $"Command handler for '{commandType.Name}' failed (mode: {ActiveMode})");
			}
		});
	}

	protected virtual void ProcessReceivedRequest(int requestID, object request) {
		var requestType = request.GetType();
		var requestHandler = ResolveRequestHandler(requestType);
		RunHandler(() => {
			try {
				var response = requestHandler.Execute(this, request);
				var envelope = new ProtocolMessageEnvelope {
					DispatchType = ProtocolDispatchType.Response,
					RequestID = requestID,
					Message = response
				};
				SendMessage(envelope);
			} catch (Exception error) {
				Logger.Exception(error, $"Request handler for '{requestType.Name}' failed (mode: {ActiveMode})");
			}
		});
	}

	/// <summary>
	/// Runs the response handler of the request a response answers, if its exchange has one, then completes the wait of a request sent with
	/// <see cref="SendRequestAsync{TResponse}(object, CancellationToken)"/>.
	/// </summary>
	/// <remarks>
	/// An awaited request is taken from the table by its first response, which makes this the one place that completes its wait. An exchange registered
	/// without a response handler gives its response to the awaiting sender alone, so a response to a request of it that nobody awaits is an error.
	/// </remarks>
	protected virtual void ProcessReceivedResponse(int requestID, object response) {
		var responseType = response.GetType();
		UnfulfilledRequest unfulfilledRequest;
		IResponseHandler responseHandler;
		using (_unfulfilledRequests.EnterWriteScope()) {
			if (!_unfulfilledRequests.TryGetValue(requestID, out unfulfilledRequest))
				throw new ProtocolException($"No unfulfilled Request with ID {requestID} was found (mode: {ActiveMode})");
			// A response that the awaiting sender refuses leaves its request waiting for another
			if (unfulfilledRequest.Accepts is not null && !unfulfilledRequest.Accepts(response))
				throw new ProtocolException($"Response '{responseType.Name}' to request {requestID} was refused by its sender (mode: {ActiveMode})");
			if (unfulfilledRequest.Completion is not null)
				_unfulfilledRequests.Remove(requestID);
			var requestType = unfulfilledRequest.Request.GetType();
			// A response that its exchange does not declare, or that nobody takes, also ends the wait for it
			try {
				responseHandler = ResolveResponseHandler(requestType, responseType, unfulfilledRequest.Completion is not null);
			} catch (Exception error) {
				unfulfilledRequest.Completion?.SetException(error);
				throw;
			}
		}

		// Without a response handler the awaiting sender takes the response at once
		if (responseHandler is null) {
			unfulfilledRequest.Completion.SetResult(response);
			return;
		}
		RunHandler(() => {
			try {
				responseHandler.Execute(this, unfulfilledRequest.Request, response);
			} catch (Exception error) {
				Logger.Exception(error, $"Response handler for '{responseType.Name}' failed");
				unfulfilledRequest.Completion?.SetException(error);
				return;
			}
			unfulfilledRequest.Completion?.SetResult(response);
		});
	}

	protected virtual void OnReceivedMessage(ProtocolMessageEnvelope messageEnvelope) {
	}

	protected virtual void OnSentMessage(ProtocolMessageEnvelope messageEnvelope) {
	}

	protected virtual void OnStateChanged(ProtocolOrchestratorState state) {
	}

	private void BeginHandshake() {
		CheckState(ProtocolOrchestratorState.NotStarted);
		Guard.Ensure(Protocol.Handshake.Type != ProtocolHandshakeType.None);
		Guard.Ensure(_handshakeState == HandshakeState.NotStarted, "Handshake already started");
		State = ProtocolOrchestratorState.Handshaking;
		if (Channel.LocalRole == Protocol.Handshake.Initiator) {
			_handshakeSync = Protocol.Handshake.Handler.GenerateHandshake(this);
			SendMessage(ProtocolDispatchType.Command, _handshakeSync);
			_handshakeState = HandshakeState.AwaitingAck;
		} else {
			_handshakeState = HandshakeState.AwaitingSync;
		}
	}

	// Advanced the handshake state-machine. Not a task since called by ProcessingQueue
	private void AdvanceHandshakeStep(ProtocolMessageEnvelope envelope) {
		CheckState(ProtocolOrchestratorState.Handshaking);
		Guard.Ensure(Protocol.Handshake.Type != ProtocolHandshakeType.None);
		Guard.Ensure(_handshakeState != HandshakeState.NotStarted, "Handshake has not been started");
		var handshakePassed = false;
		var handshakeFailed = false;
		if (Channel.LocalRole == Protocol.Handshake.Initiator) {

			#region Initiator workflow

			switch (_handshakeState) {
				case HandshakeState.AwaitingSync:
					throw new InternalErrorException("Handshake initiator should never be awaiting sync");
				case HandshakeState.AwaitingAck:
					if (envelope.Message.GetType() != Protocol.Handshake.AckMessageType) {
						handshakeFailed = true;
						break;
					}
					_handshakeAck = envelope.Message;
					var outcome = Protocol.Handshake.Handler.VerifyHandshake(this, _handshakeSync, _handshakeAck, out _handshakeVerack);
					if (outcome != HandshakeOutcome.Accepted) {
						handshakeFailed = true;
						// TODO: add channel blacklisting/reporting behaviours here
						break;
					}
					handshakePassed = true;
					if (Protocol.Handshake.Type == ProtocolHandshakeType.ThreeWay) {
						SendMessage(ProtocolDispatchType.Command, _handshakeVerack);
					}
					break;
				case HandshakeState.AwaitingVerack:
					throw new InternalErrorException("Handshake initiator should never be awaiting verack");
			}

			#endregion

		} else {

			#region Receiver workflow

			switch (_handshakeState) {
				case HandshakeState.NotStarted:
				case HandshakeState.AwaitingSync:
					if (envelope.Message.GetType() != Protocol.Handshake.SyncMessageType) {
						handshakeFailed = true;
						break;
					}
					_handshakeSync = envelope.Message;
					var outcome = Protocol.Handshake.Handler.ReceiveHandshake(this, _handshakeSync, out _handshakeAck);
					if (outcome != HandshakeOutcome.Accepted) {
						handshakeFailed = true;
						// TODO: add channel blacklisting/reporting behaviours here
						break;
					}
					SendMessage(ProtocolDispatchType.Command, _handshakeAck);
					if (Protocol.Handshake.Type == ProtocolHandshakeType.TwoWay)
						handshakePassed = true;
					else
						_handshakeState = HandshakeState.AwaitingVerack;
					break;
				case HandshakeState.AwaitingAck:
					throw new InternalErrorException("Handshake receiver should never be awaiting ack");
				case HandshakeState.AwaitingVerack:
					if (envelope.Message.GetType() != Protocol.Handshake.VerackMessageType) {
						handshakeFailed = true;
						break;
					}
					if (Protocol.Handshake.Handler.AcknowledgeHandshake(this, _handshakeSync, _handshakeAck, _handshakeVerack)) {
						handshakePassed = true;
					} else {
						handshakeFailed = true;
					}
					break;
			}

			#endregion

		}

		if (handshakeFailed) {
			State = ProtocolOrchestratorState.Finished;
			_handshakeFinishedTrigger.SetResult(false);
		} else if (handshakePassed) {
			State = ProtocolOrchestratorState.Started;
			_handshakeFinishedTrigger.SetResult(true);
		}
	}

	private IMessageGenerator ResolveMessageGenerator(Type messageType) {
		if (!Protocol.Modes[ActiveMode].MessageGenerators.TryGetValue(messageType, out var messageGenerator))
			throw new ProtocolException($"Message Generator for '{messageType.Name}' not found (mode: {ActiveMode})");
		return messageGenerator;
	}

	private ICommandHandler ResolveCommandHandler(Type commandType) {
		if (!Protocol.Modes[ActiveMode].CommandHandlers.TryGetValue(commandType, out var commandHandler))
			throw new ProtocolException($"Command handler for '{commandType}' not found (mode: {ActiveMode})");
		return commandHandler;
	}

	private IRequestHandler ResolveRequestHandler(Type requestType) {
		if (!Protocol.Modes[ActiveMode].RequestHandlers.TryGetValue(requestType, out var requestHandler))
			throw new ProtocolException($"Request handler for '{requestType}' not found (mode: {ActiveMode})");
		return requestHandler;
	}

	// The response handler of an exchange, or null for an exchange registered without one when its sender awaits the response
	private IResponseHandler ResolveResponseHandler(Type requestType, Type responseType, bool awaited) {
		// A registered response handler takes the response whether or not its sender awaits it
		var mode = Protocol.Modes[ActiveMode];
		if (mode.ResponseHandlers.TryGetValue(requestType, responseType, out var responseHandler))
			return responseHandler;

		// Otherwise the request handler declares the exchange's response type, and only an awaiting sender takes a response of it
		if (awaited && mode.RequestHandlers.TryGetValue(requestType, out var requestHandler) && requestHandler.ResponseType == responseType)
			return null;
		throw new ProtocolException($"Response handler for '{responseType}' for Request '{requestType}' not found (mode: {ActiveMode})");
	}

	private void NotifyReceivedMessage(ProtocolMessageEnvelope messageEnvelope) {
		OnReceivedMessage(messageEnvelope);
		Tools.Threads.RaiseAsync(ReceivedMessage, messageEnvelope);
	}

	private void NotifySentMessage(ProtocolMessageEnvelope messageEnvelope) {
		OnSentMessage(messageEnvelope);
		Tools.Threads.RaiseAsync(SentMessage, messageEnvelope);
	}

	private void NotifyStateChanged(ProtocolOrchestratorState state) {
		OnStateChanged(state);
		Tools.Threads.RaiseAsync(StateChanged, state);
	}

	private void CheckState(params ProtocolOrchestratorState[] expectedStates) {
		if (!State.IsIn(expectedStates))
			throw new InvalidOperationException($"Orchestrator state was not in {expectedStates.ToDelimittedString(", ")} (was {State})");
	}

	// Queues a message with a use of the channel, which the queue's processor ends once it has finished with the message
	private void Enqueue(ProcessingQueue<QueuedMessage> queue, ProtocolMessageEnvelope envelope) {
		// A retired channel is closing and gives no use, and a message queued on it fails as it is processed
		var use = Channel.TryEnterUseScope(out var scope) ? scope : null;
		try {
			queue.Enqueue(new QueuedMessage(envelope, use));
		} catch (Exception) {
			use?.Dispose();
			throw;
		}
	}

	// Sends one queued message, which uses the channel until it has left or failed
	private async Task<bool> SendQueuedMessageAsync(QueuedMessage queued) {
		// The use ends whatever the send returns or throws
		using (queued.Use)
			return await ProcessSendMessageAsync(queued.Envelope);
	}

	// Processes one received message, which uses the channel until its handler has been started with a use of its own
	private void ReceiveQueuedMessage(QueuedMessage queued) {
		// The use ends whether the message reached a handler or failed on the way
		using (queued.Use)
			ProcessReceivedMessage(queued.Envelope);
	}

	// Runs a handler on a worker. The channel is in use until the handler has returned, by when the message it answers with is queued under a use
	// of its own.
	private void RunHandler(Action handler) {
		// A retired channel is closing and gives no use
		var use = Channel.TryEnterUseScope(out var scope) ? scope : null;
		ThreadPool.QueueUserWorkItem(_ => {
			using (use)
				handler();
		});
	}

	// Takes the awaited request an envelope carries out of the table, which makes the caller the one party that completes its wait
	private bool TryTakeAwaitedRequest(ProtocolMessageEnvelope envelope, out UnfulfilledRequest awaitedRequest) {
		// The look-up and the removal happen under one write scope
		using (_unfulfilledRequests.EnterWriteScope()) {
			if (envelope is not AwaitedRequestEnvelope || !_unfulfilledRequests.TryGetValue(envelope.RequestID, out awaitedRequest)) {
				awaitedRequest = null;
				return false;
			}
			_unfulfilledRequests.Remove(envelope.RequestID);
			return true;
		}
	}

	#region Inner Types

	private enum HandshakeState {
		NotStarted,
		AwaitingSync,
		AwaitingAck,
		AwaitingVerack,
	}

	/// <summary>A message in one of the orchestrator's two queues, with the use of the channel that lasts until the queue has processed it.</summary>
	/// <param name="Envelope">The message's envelope.</param>
	/// <param name="Use">The use scope to dispose once the message is processed, or null when the channel was retired as the message was queued.</param>
	private sealed record QueuedMessage(ProtocolMessageEnvelope Envelope, IDisposable Use);

	/// <summary>
	/// A sent request that awaits its response, with the completion its sender awaits and the filter its responses must pass when it was sent by
	/// <see cref="SendRequestAsync{TResponse}(object, Func{TResponse, bool}, CancellationToken)"/>.
	/// </summary>
	/// <param name="Request">The request message.</param>
	/// <param name="Completion">The awaited completion, or null for a request sent without awaiting its response.</param>
	/// <param name="Accepts">Whether the awaiting sender takes a response, or null when it takes the first one.</param>
	private sealed record UnfulfilledRequest(object Request, TaskCompletionSource<object> Completion, Func<object, bool> Accepts);

	/// <summary>
	/// The envelope of a request sent by <see cref="SendRequestAsync{TResponse}(object, Func{TResponse, bool}, CancellationToken)"/>, which was recorded
	/// before it was queued.
	/// </summary>
	private sealed class AwaitedRequestEnvelope : ProtocolMessageEnvelope {
	}

	#endregion

}

