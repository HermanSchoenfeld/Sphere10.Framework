// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using Sphere10.Framework.Communications;

namespace Sphere10.Framework.Communications.Tests;

[TestFixture]
[Parallelizable(ParallelScope.Children)]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public class TypedProtocolAdapterTests {
	private TestChannel _channel;
	private ProtocolOrchestrator _orchestrator;

	[SetUp]
	public void SetUp() {
		_channel = new TestChannel();
		_orchestrator = new ProtocolOrchestrator(_channel, new Protocol());
	}

	[TearDown]
	public void TearDown() => _channel.Dispose();

	[Test]
	public void CommandDispatchUsesTypedOperation([Values(false, true)] bool useBaseClass) {
		string receivedCommand = null;
		ProtocolOrchestrator receivedOrchestrator = null;
		var handler = CreateCommandHandler(useBaseClass, (orchestrator, command) => {
			receivedOrchestrator = orchestrator;
			receivedCommand = command;
		});
		var untyped = (ICommandHandler)handler;

		untyped.Execute(_orchestrator, "command");

		Assert.That(receivedCommand, Is.EqualTo("command"));
		Assert.That(receivedOrchestrator, Is.SameAs(_orchestrator));
	}

	[Test]
	public void CommandRejectsWrongTypeAndNullBeforeCallingHandler([Values(false, true)] bool useBaseClass, [Values(null, 7)] object command) {
		var called = false;
		var handler = (ICommandHandler)CreateCommandHandler(useBaseClass, (_, _) => called = true);

		Assert.That(() => handler.Execute(_orchestrator, command), Throws.TypeOf<ArgumentException>().With.Property("ParamName").EqualTo("command"));
		Assert.That(called, Is.False);
	}

	[Test]
	public void RequestDispatchBoxesTypedResult([Values(false, true)] bool useBaseClass) {
		var handler = CreateRequestHandler(useBaseClass, (orchestrator, request) => {
			Assert.That(orchestrator, Is.SameAs(_orchestrator));
			return request.Length;
		});
		var untyped = (IRequestHandler)handler;

		var response = untyped.Execute(_orchestrator, "request");

		Assert.That(response, Is.TypeOf<int>().And.EqualTo(7));
	}

	[Test]
	public void RequestRejectsWrongTypeAndNullBeforeCallingHandler([Values(false, true)] bool useBaseClass, [Values(null, 7)] object request) {
		var called = false;
		var handler = (IRequestHandler)CreateRequestHandler(useBaseClass, (_, _) => {
			called = true;
			return 0;
		});

		Assert.That(() => handler.Execute(_orchestrator, request), Throws.TypeOf<ArgumentException>().With.Property("ParamName").EqualTo("request"));
		Assert.That(called, Is.False);
	}

	[Test]
	public void ResponseDispatchUnboxesResponse([Values(false, true)] bool useBaseClass) {
		(string Request, int Response) received = default;
		var handler = CreateResponseHandler(useBaseClass, (orchestrator, request, response) => {
			Assert.That(orchestrator, Is.SameAs(_orchestrator));
			received = (request, response);
		});
		var untyped = (IResponseHandler)handler;

		untyped.Execute(_orchestrator, "request", 11);

		Assert.That(received, Is.EqualTo(("request", 11)));
	}

	[TestCase(false, 7, 11, "request")]
	[TestCase(true, 7, 11, "request")]
	[TestCase(false, null, 11, "request")]
	[TestCase(true, null, 11, "request")]
	[TestCase(false, "request", "wrong", "response")]
	[TestCase(true, "request", "wrong", "response")]
	[TestCase(false, "request", null, "response")]
	[TestCase(true, "request", null, "response")]
	public void ResponseRejectsInvalidArgumentsBeforeCallingHandler(bool useBaseClass, object request, object response, string parameterName) {
		var called = false;
		var handler = (IResponseHandler)CreateResponseHandler(useBaseClass, (_, _, _) => called = true);

		Assert.That(() => handler.Execute(_orchestrator, request, response), Throws.TypeOf<ArgumentException>().With.Property("ParamName").EqualTo(parameterName));
		Assert.That(called, Is.False);
	}

	[Test]
	public void HandshakeDispatchPreservesOutValuesAndOutcome([Values(false, true)] bool useBaseClass) {
		var handler = CreateHandshakeHandler(useBaseClass);
		var untyped = (IHandshakeHandler)handler;

		var handshake = untyped.GenerateHandshake(_orchestrator);
		var received = untyped.ReceiveHandshake(_orchestrator, handshake, out var acknowledgement);
		var verified = untyped.VerifyHandshake(_orchestrator, handshake, acknowledgement, out var verifyAcknowledgement);
		var acknowledged = untyped.AcknowledgeHandshake(_orchestrator, handshake, acknowledgement, verifyAcknowledgement);

		Assert.That(handshake, Is.EqualTo("handshake"));
		Assert.That(acknowledgement, Is.TypeOf<int>().And.EqualTo(9));
		Assert.That(verifyAcknowledgement, Is.TypeOf<long>().And.EqualTo(10L));
		Assert.That(received, Is.EqualTo(HandshakeOutcome.Accepted));
		Assert.That(verified, Is.EqualTo(HandshakeOutcome.TooBusy));
		Assert.That(acknowledged, Is.True);
	}

	[Test]
	public void HandshakePreservesRawCastFailures([Values(false, true)] bool useBaseClass) {
		var handler = (IHandshakeHandler)CreateHandshakeHandler(useBaseClass);

		Assert.That(() => handler.ReceiveHandshake(_orchestrator, 7, out _), Throws.TypeOf<InvalidCastException>());
		Assert.That(() => handler.VerifyHandshake(_orchestrator, "handshake", "wrong", out _), Throws.TypeOf<InvalidCastException>());
		Assert.That(() => handler.AcknowledgeHandshake(_orchestrator, "handshake", 9, 10), Throws.TypeOf<InvalidCastException>());
		Assert.That(() => handler.VerifyHandshake(_orchestrator, "handshake", null, out _), Throws.TypeOf<NullReferenceException>());
	}

	[Test]
	public void HandshakeAllowsNullReferenceMessage([Values(false, true)] bool useBaseClass) {
		var handler = (IHandshakeHandler)CreateHandshakeHandler(useBaseClass);

		var outcome = handler.ReceiveHandshake(_orchestrator, null, out var acknowledgement);

		Assert.That(outcome, Is.EqualTo(HandshakeOutcome.Accepted));
		Assert.That(acknowledgement, Is.EqualTo(0));
	}

	[Test]
	public void GeneratorDispatchBoxesTypedValueAndPreservesHook([Values(false, true)] bool useBaseClass) {
		var handler = (IMessageGenerator)CreateGenerator(useBaseClass);

		Assert.That(handler.Execute(_orchestrator), Is.TypeOf<int>().And.EqualTo(17));
	}

	[Test]
	public void GeneratorRejectsNullOrchestrator([Values(false, true)] bool useBaseClass) {
		var handler = (IMessageGenerator)CreateGenerator(useBaseClass);

		Assert.That(() => handler.Execute(null), Throws.TypeOf<ArgumentNullException>().With.Property("ParamName").EqualTo("orchestrator"));
	}

	[Test]
	public void PublicBaseClassApisRetainUntypedDispatchAndMetadata() {
		var command = new ActionCommandHandler<string>((_, _) => { });
		var request = new ActionRequestHandler<string, int>((_, value) => value.Length);
		var response = new ActionResponseHandler<string, int>((_, _, _) => { });
		var handshake = new BaseHandshakeHandler();
		var generator = new BaseGenerator();

		Assert.That(command.MessageType, Is.EqualTo(typeof(string)));
		Assert.That(request.RequestType, Is.EqualTo(typeof(string)));
		Assert.That(request.ResponseType, Is.EqualTo(typeof(int)));
		Assert.That(response.RequestType, Is.EqualTo(typeof(string)));
		Assert.That(response.ResponseType, Is.EqualTo(typeof(int)));
		Assert.That(((RequestHandlerBase)request).Execute(_orchestrator, "request"), Is.EqualTo(7));
		Assert.That(handshake.GenerateHandshake(_orchestrator), Is.EqualTo("handshake"));
		Assert.That(generator.Execute(_orchestrator), Is.EqualTo(17));
	}

	[Test]
	public void ClassOverridesStillTakePrecedenceOverInterfaceDefaults() {
		var handler = new OverriddenCommandHandler();
		var untyped = (ICommandHandler)handler;

		untyped.Execute(_orchestrator, 7);

		Assert.That(handler.UntypedCommand, Is.EqualTo(7));
		Assert.That(untyped.MessageType, Is.EqualTo(typeof(object)));
	}

	[Test]
	public void PublicClassAdaptersRetainVirtualDispatchWhenTypedInterfacesAreReimplemented() {
		var command = new RemappedCommandHandler();
		var request = new RemappedRequestHandler();
		var response = new RemappedResponseHandler();

		((ICommandHandler<string>)command).Execute(_orchestrator, "command");
		Assert.That(command.Received, Is.EqualTo("interface"));
		((ICommandHandler)command).Execute(_orchestrator, "command");
		Assert.That(command.Received, Is.EqualTo("class"));

		Assert.That(((IRequestHandler<string, int>)request).Execute(_orchestrator, "request"), Is.EqualTo(-1));
		Assert.That(((IRequestHandler)request).Execute(_orchestrator, "request"), Is.EqualTo(7));

		((IResponseHandler<string, int>)response).Execute(_orchestrator, "request", 7);
		Assert.That(response.Received, Is.EqualTo("interface"));
		((IResponseHandler)response).Execute(_orchestrator, "request", 7);
		Assert.That(response.Received, Is.EqualTo("class"));
	}

	[Test]
	public void PublicHandshakeAdaptersRetainVirtualDispatchWhenTypedInterfaceIsReimplemented() {
		var handler = new RemappedHandshakeHandler();
		var typed = (IHandshakeHandler<string, int, long>)handler;
		var untyped = (IHandshakeHandler)handler;

		Assert.That(typed.ReceiveHandshake(_orchestrator, "handshake", out var typedAcknowledgement), Is.EqualTo(HandshakeOutcome.TooBusy));
		Assert.That(typedAcknowledgement, Is.EqualTo(-1));
		Assert.That(typed.VerifyHandshake(_orchestrator, "handshake", 9, out var typedVerifyAcknowledgement), Is.EqualTo(HandshakeOutcome.Accepted));
		Assert.That(typedVerifyAcknowledgement, Is.EqualTo(-2L));
		Assert.That(typed.AcknowledgeHandshake(_orchestrator, "handshake", 9, 10L), Is.False);

		Assert.That(untyped.ReceiveHandshake(_orchestrator, "handshake", out var acknowledgement), Is.EqualTo(HandshakeOutcome.Accepted));
		Assert.That(acknowledgement, Is.EqualTo(9));
		Assert.That(untyped.VerifyHandshake(_orchestrator, "handshake", 9, out var verifyAcknowledgement), Is.EqualTo(HandshakeOutcome.TooBusy));
		Assert.That(verifyAcknowledgement, Is.EqualTo(10L));
		Assert.That(untyped.AcknowledgeHandshake(_orchestrator, "handshake", 9, 10L), Is.True);
		Assert.That(untyped.GenerateHandshake(_orchestrator), Is.EqualTo("remapped"));
	}

	[Test]
	public void ProtocolBuilderRegistersAndDispatchesDirectTypedHandlers() {
		string receivedCommand = null;
		var receivedResponse = 0;
		var commandHandler = new DirectCommandHandler((_, command) => receivedCommand = command);
		var requestHandler = new DirectRequestHandler((_, request) => request.Length);
		var responseHandler = new DirectResponseHandler((_, _, response) => receivedResponse = response);
		var protocol = new ProtocolBuilder()
			.AddCommand<string>(command => command.HandleWith(commandHandler))
			.AddRequest<string>(request => request
				.HandleRequestWith(requestHandler)
				.HandleResponseWith(responseHandler)
			)
			.Build();

		var mode = protocol.Modes[0];
		mode.CommandHandlers[typeof(string)].Execute(_orchestrator, "command");
		var response = mode.RequestHandlers[typeof(string)].Execute(_orchestrator, "request");
		mode.ResponseHandlers[typeof(string), typeof(int)].Execute(_orchestrator, "request", response);

		Assert.That(receivedCommand, Is.EqualTo("command"));
		Assert.That(receivedResponse, Is.EqualTo(7));
		Assert.That(protocol.Validate().IsSuccess, Is.True);
	}

	/// <summary>Composition callbacks run immediately; runtime callbacks wait for a typed dispatch.</summary>
	[Test]
	public void BuilderCompositionAndRuntimeCallbacksRemainDistinct() {
		var configured = 0;
		var commandCalls = 0;
		var responseValue = 0L;
		var builder = new ProtocolBuilder()
			.AddCommand<string>(command => {
				configured++;
				command.HandleWith(_ => commandCalls++);
			})
			.AddRequest<int>(request => {
				configured++;
				request
					.HandleRequestWith(value => (long)value + 1)
					.HandleResponseWith((_, response) => responseValue = response);
			})
			.OnCommand<byte[]>(_ => commandCalls++);

		Assert.That(configured, Is.EqualTo(2));
		Assert.That(commandCalls, Is.Zero);
		Assert.That(responseValue, Is.Zero);
		var protocol = builder.Build();
		Assert.That(builder.Build(), Is.SameAs(protocol), "Protocol builders retain their configured product.");

		// Execute the already registered handlers without opening a channel or starting an orchestrator.
		protocol.Modes[0].CommandHandlers[typeof(string)].Execute(_orchestrator, "command");
		protocol.Modes[0].CommandHandlers[typeof(byte[])].Execute(_orchestrator, new byte[] { 1 });
		var response = protocol.Modes[0].RequestHandlers[typeof(int)].Execute(_orchestrator, 7);
		protocol.Modes[0].ResponseHandlers[typeof(int), typeof(long)].Execute(_orchestrator, 7, response);
		Assert.That(commandCalls, Is.EqualTo(2));
		Assert.That(responseValue, Is.EqualTo(8L));
		Assert.That(configured, Is.EqualTo(2));
	}

	/// <summary>Every runtime command overload still dispatches through the explicit handler API.</summary>
	[TestCase(0)]
	[TestCase(1)]
	[TestCase(2)]
	public void RuntimeCommandOverloadsRunOnlyAtDispatch(int overload) {
		var called = false;
		var builder = new ProtocolBuilder();
		switch (overload) {
			case 0:
				builder.OnCommand<string>(() => called = true);
				break;
			case 1:
				builder.OnCommand<string>(message => called = message == "message");
				break;
			default:
				builder.OnCommand<string>((orchestrator, message) => called = ReferenceEquals(orchestrator, _orchestrator) && message == "message");
				break;
		}
		var protocol = builder.Build();
		Assert.That(called, Is.False);

		protocol.Modes[0].CommandHandlers[typeof(string)].Execute(_orchestrator, "message");
		Assert.That(called, Is.True);
	}

	/// <summary>Runtime request callbacks are not invoked while constructing their registration.</summary>
	[TestCase(0)]
	[TestCase(1)]
	[TestCase(2)]
	public void RuntimeRequestOverloadsPreserveTypedDispatch(int overload) {
		var calls = 0;
		var received = 0;
		var builder = new ProtocolBuilder();
		switch (overload) {
			case 0:
				builder.OnRequestResponse<string, int>(() => {
					calls++;
					return 7;
				}, () => received = 7);
				break;
			case 1:
				builder.OnRequestResponse<string, int>(request => {
					calls++;
					return request.Length;
				}, (_, response) => received = response);
				break;
			default:
				builder.OnRequestResponse<string, int>((orchestrator, request) => {
					Assert.That(orchestrator, Is.SameAs(_orchestrator));
					calls++;
					return request.Length;
				}, (_, _, response) => received = response);
				break;
		}
		var protocol = builder.Build();
		Assert.That(calls, Is.Zero);
		Assert.That(received, Is.Zero);

		var response = protocol.Modes[0].RequestHandlers[typeof(string)].Execute(_orchestrator, "request");
		protocol.Modes[0].ResponseHandlers[typeof(string), typeof(int)].Execute(_orchestrator, "request", response);
		Assert.That(calls, Is.EqualTo(1));
		Assert.That(received, Is.EqualTo(7));
	}

	/// <summary>Every runtime request overload without a response callback registers the request handler alone and runs it only at dispatch.</summary>
	[TestCase(0)]
	[TestCase(1)]
	[TestCase(2)]
	public void RuntimeRequestOverloadsWithoutAResponseCallbackRegisterNoResponseHandler(int overload) {
		// Each overload registers a callback that counts its calls
		var calls = 0;
		var builder = new ProtocolBuilder();
		switch (overload) {
			case 0:
				builder.OnRequest<string, int>(() => {
					calls++;
					return 7;
				});
				break;
			case 1:
				builder.OnRequest<string, int>(request => {
					calls++;
					return request.Length;
				});
				break;
			default:
				builder.OnRequest<string, int>((orchestrator, request) => {
					Assert.That(orchestrator, Is.SameAs(_orchestrator));
					calls++;
					return request.Length;
				});
				break;
		}
		var protocol = builder.Build();
		Assert.That(calls, Is.Zero);
		Assert.That(protocol.Modes[0].ResponseHandlers.Keys, Is.Empty);

		// Dispatch runs the callback once and the handler names the response type
		Assert.That(protocol.Modes[0].RequestHandlers[typeof(string)].Execute(_orchestrator, "request"), Is.EqualTo(7));
		Assert.That(protocol.Modes[0].RequestHandlers[typeof(string)].ResponseType, Is.EqualTo(typeof(int)));
		Assert.That(calls, Is.EqualTo(1));
	}

	/// <summary>A request added without a response handler keeps the caller's handler and reports no response handler.</summary>
	[Test]
	public void RequestsWithoutAResponseHandlerRetainTheirRequestHandler() {
		// One request is added as a handler instance and one through the child builder
		var request = new ActionRequestHandler<int, long>((_, value) => value);
		var protocol = new ProtocolBuilder()
			.AddRequest(request, out var requestRegistration)
			.AddRequest<string>(exchange => exchange.HandleRequestWith(text => text.Length), out var exchangeRegistration)
			.Build();

		// Both registrations are the handlers the mode dispatches to
		Assert.That(requestRegistration, Is.SameAs(request));
		Assert.That(protocol.Modes[0].RequestHandlers[typeof(int)], Is.SameAs(request));
		Assert.That(protocol.Modes[0].RequestHandlers[typeof(string)], Is.SameAs(exchangeRegistration.RequestHandler));
		Assert.That(exchangeRegistration.ResponseHandler, Is.Null);
		Assert.That(protocol.Modes[0].ResponseHandlers.Keys, Is.Empty);
	}

	/// <summary>Replacement handshake composition remains immediate and preserves the last configured value.</summary>
	[Test]
	public void HandshakeCompositionReplacesRatherThanAppends() {
		var configured = 0;
		var handler = new BaseHandshakeHandler();
		var builder = new ProtocolBuilder()
			.WithHandshake(handshake => {
				configured++;
				handshake
					.UseTwoWay()
					.InitiatedBy(CommunicationRole.Client)
					.HandleWith(handler, typeof(string), typeof(int));
			})
			.WithHandshake(handshake => {
				configured++;
				handshake
					.UseTwoWay()
					.InitiatedBy(CommunicationRole.Server)
					.HandleWith(handler, typeof(string), typeof(int));
			});

		Assert.That(configured, Is.EqualTo(2));
		var protocol = builder.Build();
		Assert.That(protocol.Handshake.Type, Is.EqualTo(ProtocolHandshakeType.TwoWay));
		Assert.That(protocol.Handshake.Initiator, Is.EqualTo(CommunicationRole.Server));
		Assert.That(protocol.Handshake.Handler, Is.SameAs(handler));
	}

	/// <summary>The factory callback remains an immediate callback rather than a deferred child builder.</summary>
	[Test]
	public void SerializerFactoryCallbackRunsAtCompositionTime() {
		var calls = 0;
		var builder = new ProtocolBuilder();

		Assert.That(builder.AddSerializers(_ => calls++), Is.SameAs(builder));
		Assert.That(calls, Is.EqualTo(1));
		builder.Build();
		Assert.That(calls, Is.EqualTo(1));
	}

	/// <summary>Optional child references are the handlers actually used by the retained protocol.</summary>
	[Test]
	public void ChildReferenceOverloadsRetainRegisteredProductsAndExecuteOnlyAtDispatch() {
		var configured = 0;
		var calls = 0;
		var protocol = new ProtocolBuilder()
			.AddCommand<string>(command => {
				configured++;
				command.HandleWith(_ => calls++);
			}, out var command)
			.AddRequest<int>(request => {
				configured++;
				request
					.HandleRequestWith(value => (long)value + 1)
					.HandleResponseWith(_ => calls++);
			}, out var exchange)
			.Build();

		Assert.That(configured, Is.EqualTo(2));
		Assert.That(calls, Is.Zero);
		Assert.That(protocol.Modes[0].CommandHandlers[typeof(string)], Is.SameAs(command));
		Assert.That(protocol.Modes[0].RequestHandlers[typeof(int)], Is.SameAs(exchange.RequestHandler));
		Assert.That(protocol.Modes[0].ResponseHandlers[typeof(int), typeof(long)], Is.SameAs(exchange.ResponseHandler));
		command.Execute(_orchestrator, "message");
		var response = exchange.RequestHandler.Execute(_orchestrator, 4);
		exchange.ResponseHandler.Execute(_orchestrator, 4, response);
		Assert.That(calls, Is.EqualTo(2));
		Assert.That(response, Is.EqualTo(5L));
	}

	/// <summary>Existing-handler reference overloads keep caller-supplied handler identity intact.</summary>
	[Test]
	public void ExistingHandlerReferenceOverloadsDoNotCloneOrReplaceTheirProducts() {
		var command = new ActionCommandHandler<string>((_, _) => { });
		var request = new ActionRequestHandler<int, long>((_, value) => value);
		var response = new ActionResponseHandler<int, long>((_, _, _) => { });
		var protocol = new ProtocolBuilder()
			.AddCommand(command, out var commandRegistration)
			.AddRequestResponse(request, response, out var exchangeRegistration)
			.Build();

		Assert.That(commandRegistration, Is.SameAs(command));
		Assert.That(exchangeRegistration.RequestHandler, Is.SameAs(request));
		Assert.That(exchangeRegistration.ResponseHandler, Is.SameAs(response));
		Assert.That(protocol.Modes[0].CommandHandlers[typeof(string)], Is.SameAs(commandRegistration));
		Assert.That(protocol.Modes[0].RequestHandlers[typeof(int)], Is.SameAs(exchangeRegistration.RequestHandler));
	}

	private static ICommandHandler<string> CreateCommandHandler(bool useBaseClass, Action<ProtocolOrchestrator, string> action)
		=> useBaseClass ? new ActionCommandHandler<string>(action) : new DirectCommandHandler(action);

	private static IRequestHandler<string, int> CreateRequestHandler(bool useBaseClass, Func<ProtocolOrchestrator, string, int> action)
		=> useBaseClass ? new ActionRequestHandler<string, int>(action) : new DirectRequestHandler(action);

	private static IResponseHandler<string, int> CreateResponseHandler(bool useBaseClass, Action<ProtocolOrchestrator, string, int> action)
		=> useBaseClass ? new ActionResponseHandler<string, int>(action) : new DirectResponseHandler(action);

	private static IHandshakeHandler<string, int, long> CreateHandshakeHandler(bool useBaseClass)
		=> useBaseClass ? new BaseHandshakeHandler() : new DirectHandshakeHandler();

	private static IMessageGenerator<int> CreateGenerator(bool useBaseClass)
		=> useBaseClass ? new BaseGenerator() : new DirectGenerator();

	private sealed class DirectCommandHandler : ICommandHandler<string> {
		private readonly Action<ProtocolOrchestrator, string> _action;

		public DirectCommandHandler(Action<ProtocolOrchestrator, string> action) => _action = action;

		public Type MessageType => typeof(string);

		public void Execute(ProtocolOrchestrator orchestrator, string command) => _action(orchestrator, command);
	}

	private sealed class OverriddenCommandHandler : CommandHandlerBase<string> {
		public object UntypedCommand { get; private set; }

		public override Type MessageType => typeof(object);

		public override void Execute(ProtocolOrchestrator orchestrator, object command) => UntypedCommand = command;

		public override void Execute(ProtocolOrchestrator orchestrator, string command) => UntypedCommand = command;
	}

	private sealed class RemappedCommandHandler : CommandHandlerBase<string>, ICommandHandler<string> {
		public string Received { get; private set; }

		public override Type MessageType => typeof(string);

		public override void Execute(ProtocolOrchestrator orchestrator, string command) => Received = "class";

		void ICommandHandler<string>.Execute(ProtocolOrchestrator orchestrator, string command) => Received = "interface";
	}

	private sealed class RemappedRequestHandler : RequestHandlerBase<string, int>, IRequestHandler<string, int> {
		public override Type RequestType => typeof(string);

		public override Type ResponseType => typeof(int);

		public override int Execute(ProtocolOrchestrator orchestrator, string request) => request.Length;

		int IRequestHandler<string, int>.Execute(ProtocolOrchestrator orchestrator, string request) => -1;
	}

	private sealed class RemappedResponseHandler : ResponseHandlerBase<string, int>, IResponseHandler<string, int> {
		public string Received { get; private set; }

		public override Type RequestType => typeof(string);

		public override Type ResponseType => typeof(int);

		public override void Execute(ProtocolOrchestrator orchestrator, string request, int response) => Received = "class";

		void IResponseHandler<string, int>.Execute(ProtocolOrchestrator orchestrator, string request, int response) => Received = "interface";
	}

	private sealed class DirectRequestHandler : IRequestHandler<string, int> {
		private readonly Func<ProtocolOrchestrator, string, int> _action;

		public DirectRequestHandler(Func<ProtocolOrchestrator, string, int> action) => _action = action;

		public Type RequestType => typeof(string);

		public Type ResponseType => typeof(int);

		public int Execute(ProtocolOrchestrator orchestrator, string request) => _action(orchestrator, request);
	}

	private sealed class DirectResponseHandler : IResponseHandler<string, int> {
		private readonly Action<ProtocolOrchestrator, string, int> _action;

		public DirectResponseHandler(Action<ProtocolOrchestrator, string, int> action) => _action = action;

		public Type RequestType => typeof(string);

		public Type ResponseType => typeof(int);

		public void Execute(ProtocolOrchestrator orchestrator, string request, int response) => _action(orchestrator, request, response);
	}

	private sealed class DirectHandshakeHandler : IHandshakeHandler<string, int, long> {
		public string GenerateHandshake(ProtocolOrchestrator orchestrator) => "handshake";

		public HandshakeOutcome ReceiveHandshake(ProtocolOrchestrator orchestrator, string handshake, out int acknowledgement) {
			acknowledgement = handshake?.Length ?? 0;
			return HandshakeOutcome.Accepted;
		}

		public HandshakeOutcome VerifyHandshake(ProtocolOrchestrator orchestrator, string handshake, int acknowledgement, out long verifyAcknowledgement) {
			verifyAcknowledgement = acknowledgement + 1L;
			return HandshakeOutcome.TooBusy;
		}

		public bool AcknowledgeHandshake(ProtocolOrchestrator orchestrator, string handshake, int acknowledgement, long verifyAcknowledgement)
			=> handshake == "handshake" && acknowledgement == 9 && verifyAcknowledgement == 10L;
	}

	private class BaseHandshakeHandler : HandshakeHandlerBase<string, int, long> {
		public override HandshakeOutcome ReceiveHandshake(ProtocolOrchestrator orchestrator, string handshake, out int acknowledgement) {
			acknowledgement = handshake?.Length ?? 0;
			return HandshakeOutcome.Accepted;
		}

		public override HandshakeOutcome VerifyHandshake(ProtocolOrchestrator orchestrator, string handshake, int acknowledgement, out long verifyAcknowledgement) {
			verifyAcknowledgement = acknowledgement + 1L;
			return HandshakeOutcome.TooBusy;
		}

		public override bool AcknowledgeHandshake(ProtocolOrchestrator orchestrator, string handshake, int acknowledgement, long verifyAcknowledgement)
			=> handshake == "handshake" && acknowledgement == 9 && verifyAcknowledgement == 10L;

		protected override string GenerateHandshakeInternal(ProtocolOrchestrator orchestrator) => "handshake";
	}

	private sealed class RemappedHandshakeHandler : BaseHandshakeHandler, IHandshakeHandler<string, int, long> {
		string IHandshakeHandler<string, int, long>.GenerateHandshake(ProtocolOrchestrator orchestrator) => "remapped";

		HandshakeOutcome IHandshakeHandler<string, int, long>.ReceiveHandshake(ProtocolOrchestrator orchestrator, string handshake, out int acknowledgement) {
			acknowledgement = -1;
			return HandshakeOutcome.TooBusy;
		}

		HandshakeOutcome IHandshakeHandler<string, int, long>.VerifyHandshake(ProtocolOrchestrator orchestrator, string handshake, int acknowledgement, out long verifyAcknowledgement) {
			verifyAcknowledgement = -2L;
			return HandshakeOutcome.Accepted;
		}

		bool IHandshakeHandler<string, int, long>.AcknowledgeHandshake(ProtocolOrchestrator orchestrator, string handshake, int acknowledgement, long verifyAcknowledgement) => false;
	}

	private sealed class DirectGenerator : IMessageGenerator<int> {
		public int Execute(ProtocolOrchestrator orchestrator) => 17;
	}

	private sealed class BaseGenerator : MessageGeneratorBase<int> {
		protected override int ExecuteInternal(ProtocolOrchestrator orchestrator) => 17;
	}

	private sealed class TestChannel : ProtocolChannel {
		public override CommunicationRole LocalRole => CommunicationRole.Client;

		public override bool IsConnectionAlive() => false;

		protected override Task OpenInternalAsync() => Task.CompletedTask;

		protected override Task CloseInternalAsync() => Task.CompletedTask;

		protected override Task<byte[]> ReceiveBytesInternalAsync(CancellationToken cancellationToken) => Task.FromResult(Array.Empty<byte>());

		protected override Task<bool> TrySendBytesInternalAsync(ReadOnlyMemory<byte> bytes, CancellationToken cancellationToken) => Task.FromResult(false);
	}
}
