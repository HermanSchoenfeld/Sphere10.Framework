// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Sphere10.Framework.Communications.Tests;

/// <summary>Tests the envelope format, the builder's serializer factory and awaited requests over loopback UDP.</summary>
[TestFixture]
public class ProtocolRequestTests {

	/// <summary>An envelope reads back whole, in the size its serializer calculates.</summary>
	[Test]
	public void EnvelopeRoundTripsInItsCalculatedSize() {
		// The payload length travels as the four bytes the reader expects
		var serializer = new ProtocolMessageEnvelopeSerializer(SerializerFactory.Default.GetSerializer<object>());
		var envelope = new ProtocolMessageEnvelope { DispatchType = ProtocolDispatchType.Request, RequestID = 7, Message = "hello" };
		var bytes = serializer.SerializeBytesLE(envelope);
		var copy = serializer.DeserializeBytesLE(bytes);

		// The copy has every field, and the calculated size is the written size
		Assert.That(bytes.Length, Is.EqualTo(serializer.CalculateSize(SerializationContext.New, envelope)));
		Assert.That(copy.DispatchType, Is.EqualTo(ProtocolDispatchType.Request));
		Assert.That(copy.RequestID, Is.EqualTo(7));
		Assert.That(copy.Message, Is.EqualTo("hello"));
	}

	/// <summary>The builder registers serializers in the protocol's own factory and leaves its base factory alone.</summary>
	[Test]
	public void BuilderRegistersSerializersInTheProtocolFactory() {
		// A minimal base factory knows only object
		var baseFactory = new SerializerFactory();
		baseFactory.Register<object, PureObjectSerializer>();
		var builder = new ProtocolBuilder(baseFactory)
			.AddSerializers(factory => factory.Register(new GuidSerializer(), SerializerFactory.UserTypeCodeStart));
		var protocol = builder.Build();

		// Only the protocol's factory gained the registration
		Assert.That(protocol.Factory, Is.SameAs(builder.Factory));
		Assert.That(builder.BaseFactory.RegisteredTypes, Does.Not.Contain(typeof(Guid)));
		Assert.That(protocol.Factory.RegisteredTypes, Does.Contain(typeof(Guid)));
	}

	/// <summary>An awaited request returns the response the other end sends.</summary>
	[Test]
	public async Task SendRequestReturnsTheResponse() {
		// The server answers each text with its echo
		await using var pair = await OrchestratorPair.CreateAsync((_, text) => $"echo {text}");
		var response = await pair.Client.SendRequestAsync<string>("one", Timeout());
		var secondResponse = await pair.Client.SendRequestAsync<string>("two", Timeout());

		// Each request got its own response over the same channel
		Assert.That(response, Is.EqualTo("echo one"));
		Assert.That(secondResponse, Is.EqualTo("echo two"));
	}

	/// <summary>A request registered without a response handler returns its response to the sender that awaits it.</summary>
	[Test]
	public async Task RequestWithoutAResponseHandlerReturnsItsResponse() {
		// The exchange is registered by its request handler alone
		var protocol = new ProtocolBuilder()
			.AddRequest<string>(request => request.HandleRequestWith((_, text) => text.Length))
			.Build();
		await using var pair = await OrchestratorPair.CreateAsync(protocol, protocol);

		// The mode holds no response handler, and the awaited request still gets its answer
		Assert.That(protocol.Modes[0].ResponseHandlers.Keys, Is.Empty);
		Assert.That(await pair.Client.SendRequestAsync<int>("four", Timeout()), Is.EqualTo(4));
	}

	/// <summary>A response handler runs before the request that awaits the response returns.</summary>
	[Test]
	public async Task ResponseHandlerRunsBeforeTheAwaitedRequestReturns() {
		// The response handler records what it was given
		var handled = new Synchronized<string>(null);
		var protocol = new ProtocolBuilder()
			.OnRequestResponse<string, int>((_, text) => text.Length, (_, text, length) => handled.Value = $"{text}:{length}")
			.Build();
		await using var pair = await OrchestratorPair.CreateAsync(protocol, protocol);

		// The handler has run by the time the sender has its answer
		Assert.That(await pair.Client.SendRequestAsync<int>("four", Timeout()), Is.EqualTo(4));
		Assert.That(handled.Value, Is.EqualTo("four:4"));
	}

	/// <summary>Without a response handler, a response of another type than the exchange declares fails the request that awaits it.</summary>
	[Test]
	public async Task ResponseOfAnUndeclaredTypeFailsARequestWithoutAResponseHandler() {
		// The server answers text with text, while the client's protocol declares a number
		var serverProtocol = new ProtocolBuilder()
			.AddRequest<string>(request => request.HandleRequestWith((_, text) => $"echo {text}"))
			.Build();
		var clientProtocol = new ProtocolBuilder()
			.AddRequest<string>(request => request.HandleRequestWith((_, text) => text.Length))
			.Build();
		await using var pair = await OrchestratorPair.CreateAsync(serverProtocol, clientProtocol);
		Assert.That(async () => await pair.Client.SendRequestAsync<object>("four", Timeout()), Throws.TypeOf<ProtocolException>());
	}

	/// <summary>Without a response handler, the response to a request that nobody awaits is reported as an error.</summary>
	[Test]
	public async Task UnawaitedResponseWithoutAHandlerIsAnError() {
		// The request is sent without awaiting its response
		var protocol = new ProtocolBuilder()
			.AddRequest<string>(request => request.HandleRequestWith((_, text) => text.Length))
			.Build();
		await using var pair = await OrchestratorPair.CreateAsync(protocol, protocol);
		var errors = new SynchronizedList<Exception>();
		pair.Client.MessageError += (_, _, error) => errors.Add(error);
		pair.Client.SendMessage(ProtocolDispatchType.Request, "four");

		// Nobody takes the response
		Assert.That(() => errors.Count, Is.EqualTo(1).After(5000, 10));
		Assert.That(errors[0], Is.TypeOf<ProtocolException>());
		Assert.That(errors[0].Message, Does.Contain("Response handler"));
	}

	/// <summary>The builder checks that the response of a request without a response handler has a serializer.</summary>
	[Test]
	public void BuilderChecksTheResponseTypeOfARequestWithoutAResponseHandler() {
		// A minimal factory knows object and Guid, and not the time the request is answered with
		var baseFactory = new SerializerFactory();
		baseFactory.Register<object, PureObjectSerializer>();
		var builder = new ProtocolBuilder(baseFactory)
			.AddSerializers(factory => factory.Register(new GuidSerializer(), SerializerFactory.UserTypeCodeStart))
			.AddRequest<Guid>(request => request.HandleRequestWith((_, _) => DateTime.UnixEpoch));
		Assert.That(() => builder.Build(), Throws.TypeOf<ProtocolBuilderException>().With.Message.Contains("DateTime"));
	}

	/// <summary>A response of another type than the one awaited fails the request.</summary>
	[Test]
	public async Task SendRequestOfAnotherResponseTypeFails() {
		// A text answer does not satisfy a request awaiting a number
		await using var pair = await OrchestratorPair.CreateAsync((_, text) => $"echo {text}");
		Assert.That(async () => await pair.Client.SendRequestAsync<int>("one", Timeout()), Throws.TypeOf<ProtocolException>());
	}

	/// <summary>A response that the sender's filter refuses leaves the request waiting for the response the filter accepts.</summary>
	[Test]
	public async Task RefusedResponseLeavesTheRequestWaiting() {
		// Before its real answer the server sends a forged response for the client's first request, whose ID is 1
		await using var pair = await OrchestratorPair.CreateAsync((orchestrator, text) => {
			orchestrator.SendMessage(new ProtocolMessageEnvelope { DispatchType = ProtocolDispatchType.Response, RequestID = 1, Message = "forged" });
			return $"echo {text}";
		});
		var errors = new SynchronizedList<Exception>();
		pair.Client.MessageError += (_, _, error) => errors.Add(error);

		// The forged response was refused and the real one ended the wait
		Assert.That(await pair.Client.SendRequestAsync<string>("one", x => x.StartsWith("echo"), Timeout()), Is.EqualTo("echo one"));
		Assert.That(() => errors.Count, Is.EqualTo(1).After(5000, 10));
		Assert.That(errors[0], Is.TypeOf<ProtocolException>());
	}

	/// <summary>A request that gets no answer ends when its token is cancelled, and its late answer is dropped as an error.</summary>
	[Test]
	public async Task UnansweredRequestEndsWithItsToken() {
		// The server holds its answers, which name their requests, until the test releases them
		var release = new TaskCompletionSource();
		await using var pair = await OrchestratorPair.CreateAsync((_, text) => {
			release.Task.Wait();
			return $"late {text}";
		});
		var errors = new SynchronizedList<Exception>();
		pair.Client.MessageError += (_, _, error) => errors.Add(error);
		using var shortWait = new CancellationTokenSource(TimeSpan.FromMilliseconds(300));
		Assert.That(async () => await pair.Client.SendRequestAsync<string>("one", shortWait.Token), Throws.InstanceOf<OperationCanceledException>());

		// The late answer to the first request is dropped as one error, and the next request gets its own answer
		release.SetResult();
		Assert.That(await pair.Client.SendRequestAsync<string>("two", Timeout()), Is.EqualTo("late two"));
		Assert.That(() => errors.Count, Is.EqualTo(1).After(5000, 10));
		await Task.Delay(200);
		Assert.That(errors.Count, Is.EqualTo(1));
		Assert.That(errors[0], Is.TypeOf<ProtocolException>());
		Assert.That(errors[0].Message, Does.Contain("No unfulfilled Request with ID 1"));
	}

	/// <summary>
	/// A request that the channel's closing keeps from being sent is cancelled, as <see cref="ProtocolOrchestrator.FinishAsync"/> cancels the requests it
	/// awaits.
	/// </summary>
	[Test]
	public async Task RequestSentAsTheChannelClosesIsCancelled() {
		// The client sends a request once its channel has closed and before its orchestrator has finished, while the client's server forgets the channel
		await using var pair = await OrchestratorPair.CreateAsync((_, text) => text);
		Task<string> request = null;
		pair.ClientServer.ChannelDestroyed += _ => {
			request = pair.Client.SendRequestAsync<string>("one", CancellationToken.None);
			request.ContinueWith(_ => { }).Wait(TimeSpan.FromSeconds(5));
		};
		await pair.Client.FinishAsync();

		// The request ended cancelled rather than failed
		Assert.That(request, Is.Not.Null);
		Assert.That(async () => await request, Throws.InstanceOf<OperationCanceledException>());
	}

	/// <summary>Finishing an orchestrator cancels the requests it awaits.</summary>
	[Test]
	public async Task FinishCancelsAwaitedRequests() {
		// The server holds its answer, so only FinishAsync can end the wait
		var release = new TaskCompletionSource();
		await using var pair = await OrchestratorPair.CreateAsync((_, _) => {
			release.Task.Wait();
			return "late";
		});
		var request = pair.Client.SendRequestAsync<string>("one", Timeout());
		await pair.Client.FinishAsync();
		Assert.That(async () => await request, Throws.InstanceOf<OperationCanceledException>());
		release.SetResult();
	}

	// A token that ends the test's wait after five seconds
	private static CancellationToken Timeout() => new CancellationTokenSource(TimeSpan.FromSeconds(5)).Token;

	/// <summary>Two UDP servers on loopback, the second asking the first through one client orchestrator.</summary>
	private sealed class OrchestratorPair : IAsyncDisposable {
		private readonly UDPServer _server;
		private readonly UDPServer _clientServer;

		/// <summary>Holds the running servers and the client's orchestrator.</summary>
		private OrchestratorPair(UDPServer server, UDPServer clientServer, ProtocolOrchestrator client) {
			// The pair owns both servers
			_server = server;
			_clientServer = clientServer;
			Client = client;
		}

		/// <summary>The orchestrator that sends requests to the answering server.</summary>
		public ProtocolOrchestrator Client { get; }

		/// <summary>The server that holds the client's channel.</summary>
		public UDPServer ClientServer => _clientServer;

		/// <summary>
		/// Starts an answering server and a client channel to it, sharing a protocol whose requests and responses are text. The answer is given the
		/// server's orchestrator and the request.
		/// </summary>
		public static Task<OrchestratorPair> CreateAsync(Func<ProtocolOrchestrator, string, string> answer) {
			// Both ends share the protocol
			var protocol = new ProtocolBuilder()
				.AddRequest<string>(request => request.HandleRequestWith(answer).HandleResponseWith((_, _, _) => { }))
				.Build();
			return CreateAsync(protocol, protocol);
		}

		/// <summary>
		/// Starts an answering server that runs <paramref name="serverProtocol"/> and a client channel to it that runs <paramref name="clientProtocol"/>.
		/// </summary>
		public static async Task<OrchestratorPair> CreateAsync(Protocol serverProtocol, Protocol clientProtocol) {
			// The answering server starts an orchestrator for every channel a datagram opens
			var server = new UDPServer(new IPEndPoint(IPAddress.Loopback, 0));
			server.ChannelCreated += channel => Assert.That(new ProtocolOrchestrator(channel, serverProtocol).StartAsync(CancellationToken.None).IsCompletedSuccessfully);
			_ = server.RunAsync();

			// The client's channel to the server carries the client's orchestrator
			var clientServer = new UDPServer(new IPEndPoint(IPAddress.Loopback, 0));
			_ = clientServer.RunAsync();
			var channel = await clientServer.GetChannelAsync(server.LocalEndpoint);
			var client = new ProtocolOrchestrator(channel, clientProtocol);
			await client.StartAsync(CancellationToken.None);
			return new OrchestratorPair(server, clientServer, client);
		}

		/// <summary>Stops both servers.</summary>
		public async ValueTask DisposeAsync() {
			// The client stops first, so the server receives nothing more
			await _clientServer.DisposeAsync();
			await _server.DisposeAsync();
		}
	}
}
