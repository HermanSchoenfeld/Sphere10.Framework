// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Linq;

namespace Sphere10.Framework.Communications;

/// <summary>Composes a retained protocol definition without executing its runtime message handlers.</summary>
public class ProtocolBuilder {

	private readonly Protocol _protocol;

	public ProtocolBuilder() : this(SerializerFactory.Default) { }

	/// <summary>Creates a builder whose protocol starts with its own copy of the registrations of <paramref name="baseFactory"/>.</summary>
	public ProtocolBuilder(SerializerFactory baseFactory) {
		Guard.ArgumentNotNull(baseFactory, nameof(baseFactory));
		BaseFactory = baseFactory;
		_protocol = new Protocol { Factory = new SerializerFactory(baseFactory) };
		ActiveMode = 0;
	}

	public int ActiveMode { get; private set; }

	/// <summary>The factory whose registrations the protocol's own factory copied when the builder was created. It is never changed.</summary>
	public SerializerFactory BaseFactory { get; }

	/// <summary>The protocol's own serializer factory, which <see cref="AddSerializers"/> and <see cref="AutoBuildSerializers"/> register into.</summary>
	public SerializerFactory Factory => _protocol.Factory;

	public ProtocolBuilder SetMode(int mode) {
		Guard.Argument(mode != 0, nameof(mode), "Handshake (mode 0) cannot be edited directly, use Handshake property.");
		Guard.ArgumentInRange(mode, 1, _protocol.Modes.Length, nameof(mode));
		if (mode == _protocol.Modes.Length) 
			_protocol.AddMode();
		ActiveMode = mode;
		return this;
	}

	/// <summary>Immediately configures and replaces the protocol's handshake definition.</summary>
	public ProtocolBuilder WithHandshake(Action<ProtocolHandshakeBuilder> handshakeBuild) {
		var handshakeBuilder = new ProtocolHandshakeBuilder(this);
		handshakeBuild(handshakeBuilder);
		_protocol.Handshake = handshakeBuilder.Build();
		return this;
	}

	/// <summary>Immediately configures and registers one request handler, with its response handler when the child builder configures one.</summary>
	public ProtocolBuilder AddRequest<TRequest>(Action<ProtocolRequestBuilder<TRequest>> requestBuild) => AddRequest(requestBuild, out _);

	/// <summary>
	/// Adds one configured request and returns its exact registered handlers. The response handler is null when the child builder configured none,
	/// which leaves each response to the sender that awaits it.
	/// </summary>
	public ProtocolBuilder AddRequest<TRequest>(Action<ProtocolRequestBuilder<TRequest>> requestBuild,
		out (IRequestHandler RequestHandler, IResponseHandler ResponseHandler) registration) {
		var requestBuilder = new ProtocolRequestBuilder<TRequest>();
		requestBuild(requestBuilder);
		registration = requestBuilder.Build();
		return registration.ResponseHandler is null
			? AddRequest(registration.RequestHandler)
			: AddRequestResponse(registration.RequestHandler, registration.ResponseHandler);
	}

	/// <summary>Registers a runtime request callback that does not require the request, and leaves its response to the sender that awaits it.</summary>
	public ProtocolBuilder OnRequest<TRequest, TResponse>(Func<TResponse> requestHandler)
		=> OnRequest<TRequest, TResponse>((_, _) => requestHandler());

	/// <summary>Registers a runtime request callback over its typed request, and leaves its response to the sender that awaits it.</summary>
	public ProtocolBuilder OnRequest<TRequest, TResponse>(Func<TRequest, TResponse> requestHandler)
		=> OnRequest<TRequest, TResponse>((_, request) => requestHandler(request));

	/// <summary>Registers a runtime request callback with its executing orchestrator, and leaves its response to the sender that awaits it.</summary>
	public ProtocolBuilder OnRequest<TRequest, TResponse>(Func<ProtocolOrchestrator, TRequest, TResponse> requestHandler)
		=> AddRequest(new ActionRequestHandler<TRequest, TResponse>(requestHandler));

	public ProtocolBuilder AddRequest(IRequestHandler requestHandler) => AddRequest(requestHandler, out _);

	/// <summary>
	/// Adds an existing request handler without a response handler and returns that same registered product. The exchange's response type is the
	/// handler's <see cref="IRequestHandler.ResponseType"/>, and each response goes to the sender that awaits it with
	/// <see cref="ProtocolOrchestrator.SendRequestAsync{TResponse}(object, System.Threading.CancellationToken)"/>.
	/// </summary>
	public ProtocolBuilder AddRequest(IRequestHandler requestHandler, out IRequestHandler registration) {
		// The request handler alone declares the exchange
		Guard.ArgumentNotNull(requestHandler, nameof(requestHandler));
		_protocol.Modes[ActiveMode].RequestHandlers.Add(requestHandler.RequestType, requestHandler);
		registration = requestHandler;
		return this;
	}

	/// <summary>Registers runtime request and response callbacks that do not require message arguments.</summary>
	public ProtocolBuilder OnRequestResponse<TRequest, TResponse>(Func<TResponse> requestHandler, Action responseHandler)
		=> OnRequestResponse<TRequest, TResponse>((_, _) => requestHandler(), (_, _, _) => responseHandler());

	/// <summary>Registers runtime request and response callbacks over their typed messages.</summary>
	public ProtocolBuilder OnRequestResponse<TRequest, TResponse>(Func<TRequest, TResponse> requestHandler, Action<TRequest, TResponse> responseHandler)
		=> OnRequestResponse<TRequest, TResponse>((_, request) => requestHandler(request), (_, request, response) => responseHandler(request, response));

	/// <summary>Registers runtime request and response callbacks with their executing orchestrator.</summary>
	public ProtocolBuilder OnRequestResponse<TRequest, TResponse>(Func<ProtocolOrchestrator, TRequest, TResponse> requestHandler, Action<ProtocolOrchestrator, TRequest, TResponse> responseHandler) {
		return AddRequestResponse(
			new ActionRequestHandler<TRequest, TResponse>(requestHandler), 
			new ActionResponseHandler<TRequest, TResponse>(responseHandler)
		);
	}

	public ProtocolBuilder AddRequestResponse(IRequestHandler requestHandler, IResponseHandler responseHandler)
		=> AddRequestResponse(requestHandler, responseHandler, out _);

	/// <summary>Adds existing compatible exchange handlers and retains their registration identity.</summary>
	public ProtocolBuilder AddRequestResponse(IRequestHandler requestHandler, IResponseHandler responseHandler,
		out (IRequestHandler RequestHandler, IResponseHandler ResponseHandler) registration) {
		Guard.ArgumentNotNull(requestHandler, nameof(requestHandler));
		Guard.ArgumentNotNull(responseHandler, nameof(responseHandler));
		Guard.Ensure(requestHandler.RequestType == responseHandler.RequestType, "Request type mismatch on handlers");
		Guard.Ensure(requestHandler.ResponseType == responseHandler.ResponseType, "Response type mismatch on handlers");
		_protocol.Modes[ActiveMode].RequestHandlers.Add(requestHandler.RequestType, requestHandler);
		_protocol.Modes[ActiveMode].ResponseHandlers.Add(responseHandler.RequestType, responseHandler.ResponseType, responseHandler);
		registration = (requestHandler, responseHandler);
		return this;
	}

	/// <summary>Immediately configures and registers one command handler through its child builder.</summary>
	public ProtocolBuilder AddCommand<TMessage>(Action<ProtocolCommandBuilder<TMessage>> commandBuild) => AddCommand(commandBuild, out _);

	/// <summary>Adds one configured command and returns its exact registered handler.</summary>
	public ProtocolBuilder AddCommand<TMessage>(Action<ProtocolCommandBuilder<TMessage>> commandBuild, out ICommandHandler registration) {
		var commandBuilder = new ProtocolCommandBuilder<TMessage>();
		commandBuild(commandBuilder);
		registration = commandBuilder.Build();
		return AddCommand(registration);
	}

	/// <summary>Registers a runtime command callback that does not require the message.</summary>
	public ProtocolBuilder OnCommand<TMessage>(Action commandHandler) => OnCommand<TMessage>(_ => commandHandler());

	/// <summary>Registers a runtime command callback over its typed message.</summary>
	public ProtocolBuilder OnCommand<TMessage>(Action<TMessage> commandHandler) => OnCommand<TMessage>((_, m) => commandHandler(m));

	/// <summary>Registers a runtime command callback with its executing orchestrator.</summary>
	public ProtocolBuilder OnCommand<TMessage>(Action<ProtocolOrchestrator, TMessage> commandHandler) => AddCommand(new ActionCommandHandler<TMessage>(commandHandler));

	public ProtocolBuilder AddCommand(ICommandHandler commandHandler) => AddCommand(commandHandler, out _);

	/// <summary>Adds an existing command handler and returns that same registered product.</summary>
	public ProtocolBuilder AddCommand(ICommandHandler commandHandler, out ICommandHandler registration) {
		Guard.ArgumentNotNull(commandHandler, nameof(commandHandler));
		_protocol.Modes[ActiveMode].CommandHandlers.Add(commandHandler.MessageType, commandHandler);
		registration = commandHandler;
		return this;
	}

	/// <summary>Immediately applies the supplied serializer-factory configuration callback to the protocol's own <see cref="Factory"/>.</summary>
	public ProtocolBuilder AddSerializers(Action<SerializerFactory> serializerFactoryConfig) {
		// The callback configures the factory the built protocol uses
		serializerFactoryConfig(Factory);
		return this;
	}

	/// <summary>Registers an automatically built serializer in the protocol's own <see cref="Factory"/> for every mode message type that has none.</summary>
	public ProtocolBuilder AutoBuildSerializers() {
		// Every message type a mode uses gets a built serializer unless the factory already has one
		foreach(var type in _protocol.Modes.SelectMany(x => x.GetAllUsedMessageTypes()))
			if (!Factory.ContainsSerializer(type))
				Factory.RegisterAutoBuild(type);
		return this;
	}

	public Protocol Build() {
		// Convention: Handshake uses Mode 0 serializers (App)
		var result = _protocol.Validate();
		if (result.IsFailure)
			throw new ProtocolBuilderException(result.ErrorMessages.ToDelimittedString(Environment.NewLine));
		return _protocol;
	}

}

