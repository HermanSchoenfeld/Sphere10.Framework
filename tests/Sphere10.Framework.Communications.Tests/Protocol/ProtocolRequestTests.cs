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
		await using var pair = await OrchestratorPair.Create((_, text) => $"echo {text}");
		var response = await pair.Client.SendRequest<string>("one", Timeout());
		var secondResponse = await pair.Client.SendRequest<string>("two", Timeout());

		// Each request got its own response over the same channel
		Assert.That(response, Is.EqualTo("echo one"));
		Assert.That(secondResponse, Is.EqualTo("echo two"));
	}

	/// <summary>A response of another type than the one awaited fails the request.</summary>
	[Test]
	public async Task SendRequestOfAnotherResponseTypeFails() {
		// A text answer does not satisfy a request awaiting a number
		await using var pair = await OrchestratorPair.Create((_, text) => $"echo {text}");
		Assert.That(async () => await pair.Client.SendRequest<int>("one", Timeout()), Throws.TypeOf<ProtocolException>());
	}

	/// <summary>A response that the sender's filter refuses leaves the request waiting for the response the filter accepts.</summary>
	[Test]
	public async Task RefusedResponseLeavesTheRequestWaiting() {
		// Before its real answer the server sends a forged response for the client's first request, whose ID is 1
		await using var pair = await OrchestratorPair.Create((orchestrator, text) => {
			orchestrator.SendMessage(new ProtocolMessageEnvelope { DispatchType = ProtocolDispatchType.Response, RequestID = 1, Message = "forged" });
			return $"echo {text}";
		});
		var errors = new SynchronizedList<Exception>();
		pair.Client.MessageError += (_, _, error) => errors.Add(error);

		// The forged response was refused and the real one ended the wait
		Assert.That(await pair.Client.SendRequest<string>("one", x => x.StartsWith("echo"), Timeout()), Is.EqualTo("echo one"));
		Assert.That(() => errors.Count, Is.EqualTo(1).After(5000, 10));
		Assert.That(errors[0], Is.TypeOf<ProtocolException>());
	}

	/// <summary>A request that gets no answer ends when its token is cancelled.</summary>
	[Test]
	public async Task UnansweredRequestEndsWithItsToken() {
		// The server holds its answer until the test releases it
		var release = new TaskCompletionSource();
		await using var pair = await OrchestratorPair.Create((_, _) => {
			release.Task.Wait();
			return "late";
		});
		using var shortWait = new CancellationTokenSource(TimeSpan.FromMilliseconds(300));
		Assert.That(async () => await pair.Client.SendRequest<string>("one", shortWait.Token), Throws.InstanceOf<OperationCanceledException>());

		// A late answer is dropped without disturbing the next request
		release.SetResult();
		Assert.That(await pair.Client.SendRequest<string>("two", Timeout()), Is.EqualTo("late"));
	}

	/// <summary>Finishing an orchestrator cancels the requests it awaits.</summary>
	[Test]
	public async Task FinishCancelsAwaitedRequests() {
		// The server holds its answer, so only Finish can end the wait
		var release = new TaskCompletionSource();
		await using var pair = await OrchestratorPair.Create((_, _) => {
			release.Task.Wait();
			return "late";
		});
		var request = pair.Client.SendRequest<string>("one", Timeout());
		await pair.Client.Finish();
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

		/// <summary>
		/// Starts an answering server and a client channel to it, sharing a protocol whose requests and responses are text. The answer is given the
		/// server's orchestrator and the request.
		/// </summary>
		public static async Task<OrchestratorPair> Create(Func<ProtocolOrchestrator, string, string> answer) {
			// The answering server starts an orchestrator for every channel a datagram opens
			var protocol = new ProtocolBuilder()
				.AddRequest<string>(request => request.HandleRequestWith(answer).HandleResponseWith((_, _, _) => { }))
				.Build();
			var server = new UDPServer(new IPEndPoint(IPAddress.Loopback, 0));
			server.ChannelCreated += channel => Assert.That(new ProtocolOrchestrator(channel, protocol).Start(CancellationToken.None).IsCompletedSuccessfully);
			_ = server.Run();

			// The client's channel to the server carries the client's orchestrator
			var clientServer = new UDPServer(new IPEndPoint(IPAddress.Loopback, 0));
			_ = clientServer.Run();
			var channel = await clientServer.GetChannel(server.LocalEndpoint);
			var client = new ProtocolOrchestrator(channel, protocol);
			await client.Start(CancellationToken.None);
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
