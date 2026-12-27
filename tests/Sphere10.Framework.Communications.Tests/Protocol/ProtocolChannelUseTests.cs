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

namespace Sphere10.Framework.Communications.Tests;

/// <summary>
/// Tests how a channel counts the work that uses it and how it is retired, and that an orchestrator keeps its channel in use for as long as it has
/// work on it, which for a received request is until the response has left.
/// </summary>
[TestFixture]
public class ProtocolChannelUseTests {
	private const int WaitMS = 10000;
	private const int PollMS = 10;

	/// <summary>A channel is in use until every use scope has been disposed.</summary>
	[Test]
	public async Task ChannelIsInUseWhileAUseScopeIsOpen() {
		// Two scopes are entered on an open channel
		var channel = new TestChannel();
		await channel.OpenAsync();
		Assert.That(channel.InUse, Is.False);
		Assert.That(channel.TryEnterUseScope(out var first), Is.True);
		Assert.That(channel.TryEnterUseScope(out var second), Is.True);

		// The channel is in use until both have been disposed, and a scope that is disposed twice ends one use
		Assert.That(channel.InUse, Is.True);
		first.Dispose();
		first.Dispose();
		Assert.That(channel.InUse, Is.True);
		second.Dispose();
		Assert.That(channel.InUse, Is.False);
	}

	/// <summary>A channel in use is not retired, an unused one is retired once, and a retired channel opens no use scope.</summary>
	[Test]
	public async Task RetirementFailsWhileInUseAndIsFinal() {
		// A use keeps the channel from being retired
		var channel = new TestChannel();
		await channel.OpenAsync();
		Assert.That(channel.TryEnterUseScope(out var use), Is.True);
		Assert.That(channel.TryRetire(), Is.False);
		Assert.That(channel.Retired, Is.False);

		// Once the use has ended the channel is retired, by the first caller alone, and stays open for that caller to close
		use.Dispose();
		Assert.That(channel.TryRetire(), Is.True);
		Assert.That(channel.TryRetire(), Is.False);
		Assert.That(channel.Retired, Is.True);
		Assert.That(channel.State, Is.EqualTo(ProtocolChannelState.Open));

		// A retired channel gives no use scope
		Assert.That(channel.TryEnterUseScope(out var refused), Is.False);
		Assert.That(refused, Is.Null);
		Assert.That(channel.InUse, Is.False);
	}

	/// <summary>Closing retires a channel whatever uses it, and opening it again ends the retirement.</summary>
	[Test]
	public async Task ClosingRetiresAChannelAndOpeningItAgainEndsTheRetirement() {
		// A channel in use is closed
		var channel = new TestChannel();
		await channel.OpenAsync();
		Assert.That(channel.TryEnterUseScope(out var use), Is.True);
		await channel.CloseAsync();

		// The closed channel is retired, and its last use still ends
		Assert.That(channel.Retired, Is.True);
		Assert.That(channel.TryEnterUseScope(out _), Is.False);
		use.Dispose();
		Assert.That(channel.InUse, Is.False);

		// The channel that is opened again takes work
		await channel.OpenAsync();
		Assert.That(channel.Retired, Is.False);
		Assert.That(channel.TryEnterUseScope(out var later), Is.True);
		later.Dispose();
	}

	/// <summary>A channel that closes by itself, because its receive loop found the connection lost, is retired like one that was closed.</summary>
	[Test]
	public async Task ChannelWhoseConnectionIsLostIsRetired() {
		// The channel's own loop receives until the connection is lost
		var channel = new LoopChannel();
		var closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
		channel.Closed += () => closed.TrySetResult();
		await channel.OpenAsync();
		Assert.That(channel.Retired, Is.False);

		// The loop closes the channel, which nobody asked to close, and the channel then takes no work
		channel.LoseConnection();
		await closed.Task.WaitAsync(TimeSpan.FromMilliseconds(WaitMS));
		Assert.That(channel.State, Is.EqualTo(ProtocolChannelState.Closed));
		Assert.That(channel.Retired, Is.True);
		Assert.That(channel.TryEnterUseScope(out _), Is.False);
		Assert.That(channel.TryRetire(), Is.False);
	}

	/// <summary>A channel is in use from the moment it receives a message until the handlers of the message have returned.</summary>
	[Test]
	public async Task ChannelIsInUseWhileItsHandlersTakeAMessage() {
		// A handler that the test holds up
		var channel = new TestChannel();
		var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
		var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
		channel.ReceivedBytes += _ => {
			entered.TrySetResult();
			release.Task.Wait();
		};
		await channel.OpenAsync();

		// The channel is in use as soon as the message has arrived, and cannot be retired while the handler has it
		channel.Receive([1, 2, 3]);
		Assert.That(channel.InUse, Is.True);
		await entered.Task.WaitAsync(TimeSpan.FromMilliseconds(WaitMS));
		Assert.That(channel.TryRetire(), Is.False);

		// Once the handler has returned, nothing uses the channel
		release.SetResult();
		Assert.That(() => channel.InUse, Is.False.After(WaitMS, PollMS));
		Assert.That(channel.TryRetire(), Is.True);
	}

	/// <summary>A received request keeps the channel in use while its handler runs and until its response has left.</summary>
	[Test]
	public async Task ReceivedRequestKeepsTheChannelInUseUntilItsResponseHasLeft() {
		// The test holds up the request's handler, and then the send of its response
		var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
		var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
		var protocol = new ProtocolBuilder()
			.AddRequest<string>(request => request.HandleRequestWith((_, text) => {
				entered.TrySetResult();
				release.Task.Wait();
				return text.Length;
			}))
			.Build();
		var channel = new TestChannel();
		channel.HoldSends();
		var orchestrator = new ProtocolOrchestrator(channel, protocol);
		await orchestrator.StartAsync();

		// While the handler runs the channel is in use and cannot be retired
		channel.Receive(Serialize(protocol, ProtocolDispatchType.Request, "one"));
		await entered.Task.WaitAsync(TimeSpan.FromMilliseconds(WaitMS));
		Assert.That(channel.InUse, Is.True);
		Assert.That(channel.TryRetire(), Is.False);

		// The handler has returned and the response is on its way out, which still uses the channel
		release.SetResult();
		Assert.That(() => channel.SendsStarted, Is.EqualTo(1).After(WaitMS, PollMS));
		Assert.That(channel.InUse, Is.True);
		Assert.That(channel.TryRetire(), Is.False);

		// Once the response has left, nothing uses the channel
		channel.ReleaseSends();
		Assert.That(() => channel.InUse, Is.False.After(WaitMS, PollMS));
		Assert.That(channel.TryRetire(), Is.True);
	}

	/// <summary>A request whose handler fails sends no response and leaves the channel unused.</summary>
	[Test]
	public async Task RequestWhoseHandlerFailsLeavesTheChannelUnused() {
		// The handler throws once it has run
		var handled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
		var protocol = new ProtocolBuilder()
			.AddRequest<string>(request => request.HandleRequestWith<int>((_, _) => {
				handled.TrySetResult();
				throw new InvalidOperationException("The handler failed");
			}))
			.Build();
		var channel = new TestChannel();
		var orchestrator = new ProtocolOrchestrator(channel, protocol);
		await orchestrator.StartAsync();

		// The failed request ends its use of the channel without a send
		channel.Receive(Serialize(protocol, ProtocolDispatchType.Request, "one"));
		await handled.Task.WaitAsync(TimeSpan.FromMilliseconds(WaitMS));
		Assert.That(() => channel.InUse, Is.False.After(WaitMS, PollMS));
		Assert.That(channel.SendsStarted, Is.Zero);
	}

	/// <summary>A response that the channel fails to send leaves the channel unused.</summary>
	[Test]
	public async Task ResponseThatFailsToLeaveLeavesTheChannelUnused() {
		// Every send of the channel reports failure
		var protocol = new ProtocolBuilder()
			.AddRequest<string>(request => request.HandleRequestWith((_, text) => text.Length))
			.Build();
		var channel = new TestChannel { SendsSucceed = false };
		var orchestrator = new ProtocolOrchestrator(channel, protocol);
		await orchestrator.StartAsync();

		// The response is tried once, and its failure ends the request's use of the channel
		channel.Receive(Serialize(protocol, ProtocolDispatchType.Request, "one"));
		Assert.That(() => channel.SendsStarted, Is.EqualTo(1).After(WaitMS, PollMS));
		Assert.That(() => channel.InUse, Is.False.After(WaitMS, PollMS));
	}

	/// <summary>A message that the orchestrator cannot read, or has no handler for, leaves the channel unused.</summary>
	[Test]
	public async Task MessagesThatAreNotHandledLeaveTheChannelUnused() {
		// The protocol answers no request and takes no command
		var protocol = new ProtocolBuilder().Build();
		var channel = new TestChannel();
		var orchestrator = new ProtocolOrchestrator(channel, protocol);
		var errors = new Synchronized<int>(0);
		orchestrator.MessageError += (_, _, _) => {
			using (errors.EnterWriteScope())
				errors.Value++;
		};
		await orchestrator.StartAsync();

		// Bytes that are no envelope are dropped
		channel.Receive([1, 2, 3]);
		Assert.That(() => channel.InUse, Is.False.After(WaitMS, PollMS));

		// A request, a command and a response that nothing handles are each reported, and end their use of the channel
		channel.Receive(Serialize(protocol, ProtocolDispatchType.Request, "one"));
		channel.Receive(Serialize(protocol, ProtocolDispatchType.Command, "two"));
		channel.Receive(Serialize(protocol, ProtocolDispatchType.Response, "three"));
		Assert.That(() => errors.Value, Is.EqualTo(3).After(WaitMS, PollMS));
		Assert.That(() => channel.InUse, Is.False.After(WaitMS, PollMS));
		Assert.That(channel.SendsStarted, Is.Zero);
	}

	/// <summary>A request that awaits its response keeps the channel in use until its wait ends.</summary>
	[Test]
	public async Task AwaitedRequestKeepsTheChannelInUseUntilItsWaitEnds() {
		// The request leaves, and no response comes
		var protocol = new ProtocolBuilder()
			.AddRequest<string>(request => request.HandleRequestWith((_, text) => text.Length))
			.Build();
		var channel = new TestChannel();
		var orchestrator = new ProtocolOrchestrator(channel, protocol);
		await orchestrator.StartAsync();
		using var cancellation = new CancellationTokenSource();
		var request = orchestrator.SendRequestAsync<int>("one", cancellation.Token);
		Assert.That(() => channel.SendsStarted, Is.EqualTo(1).After(WaitMS, PollMS));

		// The waiting request uses the channel
		Assert.That(channel.InUse, Is.True);
		Assert.That(channel.TryRetire(), Is.False);

		// Once the caller has given the request up, nothing uses the channel
		cancellation.Cancel();
		Assert.That(async () => await request, Throws.InstanceOf<OperationCanceledException>());
		Assert.That(() => channel.InUse, Is.False.After(WaitMS, PollMS));
	}

	// One message of the protocol in its envelope, as a channel receives it
	private static byte[] Serialize(Protocol protocol, ProtocolDispatchType dispatchType, object message)
		=> new ProtocolMessageEnvelopeSerializer(protocol.Factory.GetSerializer<object>())
			.SerializeBytesLE(new ProtocolMessageEnvelope { DispatchType = dispatchType, RequestID = 1, Message = message });

	/// <summary>
	/// A channel without a transport. The test hands it the messages it receives, and its sends count themselves, wait while the test holds them up
	/// and report what the test chose.
	/// </summary>
	private sealed class TestChannel : ProtocolChannel {
		private readonly Synchronized<int> _sendsStarted = new(0);
		private readonly Synchronized<TaskCompletionSource> _sendGate = new(null);

		/// <summary>What every send reports, which is success unless the test says otherwise.</summary>
		public bool SendsSucceed { get; init; } = true;

		/// <summary>The sends that have begun, including those the test holds up.</summary>
		public int SendsStarted => _sendsStarted.Value;

		/// <summary>The channel stands for the end that answers.</summary>
		public override CommunicationRole LocalRole => CommunicationRole.Server;

		/// <summary>An open channel can send, as it has no connection to lose.</summary>
		public override bool IsConnectionAlive() => State == ProtocolChannelState.Open;

		/// <summary>Raises <paramref name="bytes"/> as a message the channel received.</summary>
		public void Receive(byte[] bytes) => NotifyReceivedBytes(bytes);

		/// <summary>Makes every send from now on wait for <see cref="ReleaseSends"/>.</summary>
		public void HoldSends() => _sendGate.Value = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

		/// <summary>Lets the sends that wait, and every later one, complete.</summary>
		public void ReleaseSends() => _sendGate.Value?.TrySetResult();

		/// <summary>Nothing to open.</summary>
		protected override Task OpenInternalAsync() => Task.CompletedTask;

		/// <summary>Nothing to close.</summary>
		protected override Task CloseInternalAsync() => Task.CompletedTask;

		/// <summary>Starts no loop, for the test hands the channel its messages.</summary>
		protected override void StartReceiveLoop() {
		}

		/// <summary>Never called, since the channel runs no receive loop.</summary>
		protected override Task<byte[]> ReceiveBytesInternalAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

		/// <summary>Counts the send, waits while the test holds sends up, then reports <see cref="SendsSucceed"/>.</summary>
		protected override async Task<bool> TrySendBytesInternalAsync(ReadOnlyMemory<byte> bytes, CancellationToken cancellationToken) {
			// The send counts when it begins, and waits while the test holds it up
			using (_sendsStarted.EnterWriteScope())
				_sendsStarted.Value++;
			var gate = _sendGate.Value;
			if (gate is not null)
				await gate.Task;
			return SendsSucceed;
		}
	}

	/// <summary>A channel that runs the receive loop of its base, receives nothing, and loses its connection when the test says so.</summary>
	private sealed class LoopChannel : ProtocolChannel {
		private readonly TaskCompletionSource _connectionLost = new(TaskCreationOptions.RunContinuationsAsynchronously);

		/// <summary>The channel stands for the end that answers.</summary>
		public override CommunicationRole LocalRole => CommunicationRole.Server;

		/// <summary>The connection lives until the test ends it.</summary>
		public override bool IsConnectionAlive() => !_connectionLost.Task.IsCompleted;

		/// <summary>Ends the connection, which the receive loop then finds.</summary>
		public void LoseConnection() => _connectionLost.TrySetResult();

		/// <summary>Nothing to open.</summary>
		protected override Task OpenInternalAsync() => Task.CompletedTask;

		/// <summary>Nothing to close.</summary>
		protected override Task CloseInternalAsync() => Task.CompletedTask;

		/// <summary>Receives nothing, and returns once the connection is lost.</summary>
		protected override async Task<byte[]> ReceiveBytesInternalAsync(CancellationToken cancellationToken) {
			// No bytes are returned, so the loop goes on to check the connection
			await _connectionLost.Task.WaitAsync(cancellationToken);
			return null;
		}

		/// <summary>Sends nothing, as the tests of this channel send no message.</summary>
		protected override Task<bool> TrySendBytesInternalAsync(ReadOnlyMemory<byte> bytes, CancellationToken cancellationToken) => Task.FromResult(true);
	}
}
