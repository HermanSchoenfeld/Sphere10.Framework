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
using NUnit.Framework;

namespace Sphere10.Framework.Communications.Tests;

/// <summary>Tests how an orchestrator's outgoing queue sends through a channel whose sends complete later.</summary>
[TestFixture]
[NonParallelizable] // The count of busy thread-pool threads belongs to the whole process
public class ProtocolOrchestratorSendTests {
	private const int WaitMS = 10000;
	private const int PollMS = 10;

	/// <summary>Sends that have not completed hold no thread-pool thread, one orchestrator after another.</summary>
	[Test]
	public async Task PendingSendsHoldNoThreadPoolThread() {
		// Each orchestrator has its own channel, and no send completes until the test lets it
		var orchestratorCount = Math.Clamp(Environment.ProcessorCount, 2, 8);
		var release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
		var started = new Synchronized<int>(0);
		var sent = new Synchronized<int>(0);
		var orchestrators = new List<ProtocolOrchestrator>();
		for (var index = 0; index < orchestratorCount; index++) {
			var orchestrator = new ProtocolOrchestrator(new PendingSendChannel(started, release.Task), new Protocol());
			orchestrator.SentMessage += _ => Increment(sent);
			await orchestrator.StartAsync();
			orchestrators.Add(orchestrator);
		}

		// Every orchestrator sends one message, and every send is left pending
		var busyBefore = BusyThreadPoolThreads();
		try {
			foreach (var orchestrator in orchestrators)
				orchestrator.SendMessage(CreateEnvelope(0));
			Assert.That(() => started.Value, Is.EqualTo(orchestratorCount).After(WaitMS, PollMS), "Every orchestrator starts its send");

			// The pool is then as free as it was before the sends
			Assert.That(() => BusyThreadPoolThreads(), Is.LessThanOrEqualTo(busyBefore).After(WaitMS, PollMS),
				$"{orchestratorCount} pending sends hold thread-pool threads ({busyBefore} were busy before them)");
		} finally {
			release.SetResult(true);
		}

		// Each message counts as sent once its send has completed
		Assert.That(() => sent.Value, Is.EqualTo(orchestratorCount).After(WaitMS, PollMS));
	}

	/// <summary>Messages leave one at a time and in the order they were queued when every send completes later.</summary>
	[Test]
	public async Task MessagesLeaveOneAtATimeInOrderWhenSendsCompleteLater() {
		// Each send takes a different time, the first the longest
		const int messageCount = 50;
		var channel = new SlowSendChannel(index => TimeSpan.FromMilliseconds((messageCount - index) % 5));
		var orchestrator = new ProtocolOrchestrator(channel, new Protocol());
		var sent = new Synchronized<int>(0);
		orchestrator.SentMessage += _ => Increment(sent);
		await orchestrator.StartAsync();
		for (var index = 0; index < messageCount; index++)
			orchestrator.SendMessage(CreateEnvelope(index));
		Assert.That(() => sent.Value, Is.EqualTo(messageCount).After(WaitMS, PollMS));

		// No send began before the one ahead of it had completed
		Assert.That(channel.MostSendsAtOnce, Is.EqualTo(1));
		Assert.That(channel.SendCount, Is.EqualTo(messageCount));
		Assert.That(channel.SendsInOrder, Is.True);
	}

	/// <summary>A send that fails later ends the wait of the request it carried, and the queue goes on to the next message.</summary>
	[Test]
	public async Task SendThatFailsLaterEndsItsAwaitedRequestAndTheQueueContinues() {
		// The first send reports failure after a pause, the second succeeds
		var channel = new SlowSendChannel(_ => TimeSpan.FromMilliseconds(20)) { FailFirstSend = true };
		var orchestrator = new ProtocolOrchestrator(channel, new Protocol());
		var sent = new Synchronized<int>(0);
		orchestrator.SentMessage += _ => Increment(sent);
		await orchestrator.StartAsync();
		var request = orchestrator.SendRequestAsync<int>("one", CancellationToken.None);
		orchestrator.SendMessage(ProtocolDispatchType.Command, "two");

		// The request ends as one that a channel which is not open kept from being sent, well before the time allowed for it
		Assert.That(async () => await request.WaitAsync(TimeSpan.FromMilliseconds(WaitMS)), Throws.InstanceOf<TaskCanceledException>());
		Assert.That(() => sent.Value, Is.EqualTo(1).After(WaitMS, PollMS));
		Assert.That(channel.SendCount, Is.EqualTo(2));
	}

	private static ProtocolMessageEnvelope CreateEnvelope(int requestID) => new() {
		DispatchType = ProtocolDispatchType.Command,
		RequestID = requestID,
		Message = requestID
	};

	private static void Increment(Synchronized<int> counter) {
		using (counter.EnterWriteScope())
			counter.Value++;
	}

	// The worker threads of the pool that are running work now
	private static int BusyThreadPoolThreads() {
		ThreadPool.GetMaxThreads(out var maxWorkers, out _);
		ThreadPool.GetAvailableThreads(out var availableWorkers, out _);
		return maxWorkers - availableWorkers;
	}

	/// <summary>A channel that never opens and stands in for a transport, as the queue tests' channel does.</summary>
	private abstract class StubChannel : ProtocolChannel {
		public override CommunicationRole LocalRole => CommunicationRole.Client;

		public override Task<bool> TryOpenAsync() => Task.FromResult(true);

		public override bool IsConnectionAlive() => true;

		protected override Task OpenInternalAsync() => Task.CompletedTask;

		protected override Task CloseInternalAsync() => Task.CompletedTask;

		protected override Task<byte[]> ReceiveBytesInternalAsync(CancellationToken cancellationToken) => Task.FromResult(Array.Empty<byte>());
	}

	/// <summary>A channel whose sends count themselves as started and complete only with the task it was given.</summary>
	private sealed class PendingSendChannel : StubChannel {
		private readonly Synchronized<int> _started;
		private readonly Task<bool> _release;

		public PendingSendChannel(Synchronized<int> started, Task<bool> release) {
			_started = started;
			_release = release;
		}

		protected override Task<bool> TrySendBytesInternalAsync(ReadOnlyMemory<byte> bytes, CancellationToken cancellationToken) {
			Increment(_started);
			return _release;
		}
	}

	/// <summary>A channel whose sends each complete after a pause, and which records how they overlap and in what order they came.</summary>
	private sealed class SlowSendChannel : StubChannel {
		private readonly Func<int, TimeSpan> _pause;
		private readonly SynchronizedObject _lock = new();
		private readonly ProtocolMessageEnvelopeSerializer _serializer = new(new Protocol().Factory.GetSerializer<object>());
		private int _sendsNow;
		private int _mostSendsAtOnce;
		private int _sendCount;
		private bool _sendsInOrder = true;

		public SlowSendChannel(Func<int, TimeSpan> pause) {
			_pause = pause;
		}

		public bool FailFirstSend { get; init; }

		public int MostSendsAtOnce {
			get {
				using (_lock.EnterReadScope())
					return _mostSendsAtOnce;
			}
		}

		public int SendCount {
			get {
				using (_lock.EnterReadScope())
					return _sendCount;
			}
		}

		public bool SendsInOrder {
			get {
				using (_lock.EnterReadScope())
					return _sendsInOrder;
			}
		}

		protected override async Task<bool> TrySendBytesInternalAsync(ReadOnlyMemory<byte> bytes, CancellationToken cancellationToken) {
			// A send notes its place in the sequence and how many sends are under way with it
			int index;
			using (_lock.EnterWriteScope()) {
				index = _sendCount++;
				_mostSendsAtOnce = Math.Max(_mostSendsAtOnce, ++_sendsNow);
				if (_serializer.DeserializeBytesLE(bytes.Span).Message is int sequence && sequence != index)
					_sendsInOrder = false;
			}

			// It completes on another thread, after its pause
			await Task.Delay(_pause(index), cancellationToken).ConfigureAwait(false);
			await Task.Yield();
			using (_lock.EnterWriteScope())
				_sendsNow--;
			return !(FailFirstSend && index == 0);
		}
	}
}
