// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework.Communications;


public class ProtocolRequestBuilder<TRequest>  {

	private IRequestHandler _requestHandler;
	private IResponseHandler _responseHandler;
	

	public ProtocolRequestBuilder<TRequest> HandleRequestWith<TResponse>(Func<TResponse> handler)
		=> HandleRequestWith(_ => handler());

	public ResponseBuilder<TRequest, TResponse> HandleRequestWith<TResponse>(Func<TRequest, TResponse> handler)
		=> HandleRequestWith((_, request) => handler(request));

	public ResponseBuilder<TRequest, TResponse> HandleRequestWith<TResponse>(Func<ProtocolOrchestrator, TRequest, TResponse> handler) 
		=> HandleRequestWith(new ActionRequestHandler<TRequest, TResponse>(handler));

	public ResponseBuilder<TRequest, TResponse> HandleRequestWith<TResponse>(IRequestHandler<TRequest, TResponse>  handler) {
		HandleRequestWith((IRequestHandler)handler);
		return new ResponseBuilder<TRequest, TResponse>(this);
	}

	public ProtocolRequestBuilder<TRequest> HandleRequestWith(IRequestHandler requestHandler) {
		Guard.ArgumentNotNull(requestHandler, nameof(requestHandler));
		Guard.Argument(requestHandler.RequestType == typeof(TRequest), nameof(requestHandler), "Request type mismatch");
		_requestHandler = requestHandler;
		return this;
	}

	public ProtocolRequestBuilder<TRequest> HandleWith(IResponseHandler handler) {
		Guard.ArgumentNotNull(handler, nameof(handler));
		Guard.Argument(handler.RequestType == typeof(TRequest), nameof(handler), "Request type mismatch");
		_responseHandler = handler;
		return this;
	}

	/// <summary>
	/// Returns the configured handlers. The response handler is null when none was configured, which leaves each response to the sender that awaits
	/// it with <see cref="ProtocolOrchestrator.SendRequestAsync{TResponse}(object, System.Threading.CancellationToken)"/>.
	/// </summary>
	public (IRequestHandler, IResponseHandler) Build() {
		// A request handler is required, and a response handler must be for the same exchange
		Guard.Ensure(_requestHandler is not null, "Request handler not set");
		if (_responseHandler is not null) {
			Guard.Ensure(_requestHandler.RequestType == _responseHandler.RequestType, "Request type mismatch on handlers");
			Guard.Ensure(_requestHandler.ResponseType == _responseHandler.ResponseType, "Response type mismatch on handlers");
		}
		return (_requestHandler, _responseHandler);
	}


	public class ResponseBuilder<TResponseRequest, TResponse> : ProtocolRequestBuilder<TResponseRequest>  {

		private ProtocolRequestBuilder<TResponseRequest> _requestBuilder;

		public ResponseBuilder(ProtocolRequestBuilder<TResponseRequest> requestBuilder) {
			_requestBuilder = requestBuilder;
		}

		public ProtocolRequestBuilder<TResponseRequest> HandleResponseWith(Action<TResponse> handler)
			=> HandleResponseWith((_, response) => handler(response));

		public ProtocolRequestBuilder<TResponseRequest> HandleResponseWith(Action<TResponseRequest, TResponse> handler)
			=> HandleResponseWith((_, request, response) => handler(request, response));

		public ProtocolRequestBuilder<TResponseRequest> HandleResponseWith(Action<ProtocolOrchestrator, TResponseRequest, TResponse> handler)
			=> HandleResponseWith(new ActionResponseHandler<TResponseRequest, TResponse>(handler));

		public ProtocolRequestBuilder<TResponseRequest> HandleResponseWith(IResponseHandler<TResponseRequest, TResponse> handler)
			=> _requestBuilder.HandleWith(handler);

	}

}

