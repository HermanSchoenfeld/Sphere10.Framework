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

namespace Sphere10.Framework.Communications;

/// <summary>A two-way channel of byte messages between this endpoint and one other, which a <see cref="ProtocolOrchestrator"/> runs a protocol over.</summary>
/// <remarks>
/// A channel counts the work that needs it open. <see cref="TryEnterUseScope"/> marks such work until its scope is disposed, and the channel marks
/// its own while the handlers of <see cref="ReceivedBytes"/> take a message. <see cref="TryRetire"/> retires a channel that nothing uses, after which
/// no use scope opens, so an owner that closes its idle channels retires each one first and closes it only if that succeeded. Then it never closes a
/// channel under work in progress. <see cref="CloseAsync"/> itself closes the channel whatever uses it.
/// </remarks>
public abstract class ProtocolChannel : IDisposable, IAsyncDisposable {
	public const int DefaultTimeoutMS = 5000;
	private const int DefaultMinMessageLength = 0;
	private const int DefaultMaxMessageLength = 65536;

	// Events
	public event EventHandlerEx Opening;
	public event EventHandlerEx Opened;
	public event EventHandlerEx Closing;
	public event EventHandlerEx Closed;
	public event EventHandlerEx<ReadOnlyMemory<byte>> ReceivedBytes;
	public event EventHandlerEx<Memory<byte>> SentBytes;

	// Fields
	protected CancellationTokenSource _cancelReceiveLoop;
	private Task _receiveLoop;
	private readonly Synchronized<int> _uses; // the open use scopes
	private bool _retired; // guarded by the write scope of _uses

	// Constructors
	protected ProtocolChannel() {
		_cancelReceiveLoop = new CancellationTokenSource();
		_receiveLoop = null; // set by StartReceiveLoop
		_uses = new Synchronized<int>(0);
		_retired = false;
		DefaultTimeout = TimeSpan.FromMilliseconds(DefaultTimeoutMS);
		State = ProtocolChannelState.Closed;
	}

	#region Properties

	public ProtocolChannelState State { get; private set; }

	public TimeSpan DefaultTimeout { get; set; }

	public abstract CommunicationRole LocalRole { get; }

	public virtual CommunicationRole Initiator => CommunicationRole.Client;

	/// <summary>Whether work that needs the channel open is in progress, which it is while a scope of <see cref="TryEnterUseScope"/> is open.</summary>
	public bool InUse => _uses.Value > 0;

	/// <summary>
	/// Whether the channel takes no more work, because <see cref="TryRetire"/> retired it, it began to close, or it closed when its connection was
	/// lost. Opening it again ends that.
	/// </summary>
	public bool Retired {
		get {
			// The flag changes under the scope that counts the uses
			using (_uses.EnterReadScope())
				return _retired;
		}
	}

	#endregion

	#region Methods

	public async Task OpenAsync() {
		if (!await TryOpenAsync())
			throw new ProtocolException("Protocol channel could not be opened (endpoint and/or handshake problem)");
	}

	public virtual async Task<bool> TryOpenAsync() {
		try {
			CheckState(ProtocolChannelState.Closed);
			using (_uses.EnterWriteScope())
				_retired = false;
			SetState(ProtocolChannelState.Opening);
			NotifyOpening();
			await OpenInternalAsync();
			StartReceiveLoop();
			SetState(ProtocolChannelState.Open);
			NotifyOpened();
			return true;
		} catch (Exception) {
			// TODO: add Logging
			return false;
		}
	}

	public virtual async Task CloseAsync() {
		CheckState(ProtocolChannelState.Open, ProtocolChannelState.Closing, ProtocolChannelState.Closed);
		if (State == ProtocolChannelState.Closed)
			return;
		if (State != ProtocolChannelState.Closing) {
			SetState(ProtocolChannelState.Closing);
			NotifyClosing();
		}
		// A closing channel takes no more work, whatever still uses it
		using (_uses.EnterWriteScope())
			_retired = true;
		await BeginCloseAsync(new CancellationTokenSource(DefaultTimeout).Token);
		await StopReceiveLoopAsync();
		await CloseInternalAsync();
		// Note: NotifyClosed() is called by receive loop termination
	}

	public virtual Task<bool> TrySendBytesAsync(byte[] bytes) => TrySendBytesAsync(bytes, DefaultTimeout);

	public virtual Task<bool> TrySendBytesAsync(byte[] bytes, TimeSpan timeout)
		=> TrySendBytesAsync(bytes, new CancellationTokenSource(timeout).Token);

	public async Task<bool> TrySendBytesAsync(byte[] bytes, CancellationToken cancellationToken) {
		if (!IsConnectionAlive())
			return false;

		if (!await TrySendBytesInternalAsync(bytes, cancellationToken))
			return false;
		NotifySentBytes(bytes);
		return true;
	}

	/// <summary>
	/// Marks work that needs the channel open, from this call until the returned scope is disposed. While any such scope is open the channel is
	/// <see cref="InUse"/> and <see cref="TryRetire"/> fails.
	/// </summary>
	/// <param name="scope">The scope to dispose when the work has ended, or null when the channel is retired.</param>
	/// <returns>False when the channel is retired, in which case the work belongs on another channel.</returns>
	public bool TryEnterUseScope(out IDisposable scope) {
		// The use is counted under the scope that retires the channel, so a channel is never retired under a use that has begun
		using (_uses.EnterWriteScope()) {
			if (_retired) {
				scope = null;
				return false;
			}
			_uses.Value++;
		}
		scope = new ActionDisposable(() => {
			// The scope ends its use once, however often it is disposed
			using (_uses.EnterWriteScope())
				_uses.Value--;
		});
		return true;
	}

	/// <summary>
	/// Retires the channel if nothing uses it, after which <see cref="TryEnterUseScope"/> fails. The channel stays open, and the caller closes it.
	/// </summary>
	/// <returns>False when the channel is in use, or was retired before.</returns>
	public bool TryRetire() {
		// Only the first retirement of an unused channel succeeds, so one caller closes it
		using (_uses.EnterWriteScope()) {
			if (_retired || _uses.Value > 0)
				return false;
			_retired = true;
			return true;
		}
	}

	public virtual Task<bool> TryWaitCloseAsync(TimeSpan timeout)
		=> TryWaitCloseAsync(new CancellationTokenSource(timeout).Token);

	public virtual Task<bool> TryWaitCloseAsync(CancellationToken token) {
		var tcs = new TaskCompletionSource<bool>();
		token.Register(() => tcs.SetResult(false));
		this.Closed += () => tcs.SetResult(true);
		return tcs.Task;
	}

	public void Dispose() => Task.ExecuteSyncOverAsync(() => DisposeAsync().AsTask());

	public virtual async ValueTask DisposeAsync() {
		if (State == ProtocolChannelState.Open)
			await CloseAsync();
	}

	// Template-Pattern abstract methods
	protected abstract Task OpenInternalAsync();

	protected virtual async Task BeginCloseAsync(CancellationToken cancellationToken) {
	}

	protected abstract Task CloseInternalAsync();

	protected virtual void StartReceiveLoop() => _receiveLoop = Task.Run(() => ReceiveLoopAsync(_cancelReceiveLoop.Token));

	/// <summary>Stops the receive loop, then marks the channel closed and raises <see cref="Closed"/> if the loop did not.</summary>
	/// <remarks>A channel whose owner feeds it received bytes, such as a UDP server channel, never starts a loop and is closed here.</remarks>
	protected virtual async Task StopReceiveLoopAsync() {
		const int forceCancelReceiveLoopMS = 150;
		_cancelReceiveLoop.CancelAfter(forceCancelReceiveLoopMS);
		try {
			// Receive loop SHOULD immediately react to channel State being Closed.
			// But if it does not, then after some time (forceCancelReceiveLoopMS), it is forced closed.
			if (_receiveLoop is not null)
				await _receiveLoop;
			if (State != ProtocolChannelState.Closed) {
				SetState(ProtocolChannelState.Closed);
				NotifyClosed();
			}
		} catch (TaskCanceledException) {
		}
	}

	protected virtual async Task ReceiveLoopAsync(CancellationToken cancellationToken) {
		// await _startReceiveLoop.Task.ConfigureAwait(false);
		CheckState(ProtocolChannelState.Opening, ProtocolChannelState.Open);
		while (State.IsIn(ProtocolChannelState.Opening, ProtocolChannelState.Open) && IsConnectionAlive() && !cancellationToken.IsCancellationRequested) {
			var bytes = await ReceiveBytesInternalAsync(cancellationToken).IgnoringCancellationException();
			if (bytes?.Length > 0)
				NotifyReceivedBytes(bytes);
		}
		// Connection is Closed only when receive loop finishes
		Guard.Ensure(State != ProtocolChannelState.Closed, "Protocol channel was already closed");
		SetState(ProtocolChannelState.Closed);
		NotifyClosed();
	}

	protected abstract Task<byte[]> ReceiveBytesInternalAsync(CancellationToken cancellationToken);

	protected abstract Task<bool> TrySendBytesInternalAsync(ReadOnlyMemory<byte> bytes, CancellationToken cancellationToken);

	public abstract bool IsConnectionAlive();

	#endregion

	#region Event handler methods

	protected virtual void OnOpening() {
	}

	protected virtual void OnOpened() {
	}

	protected virtual void OnClosing() {
	}

	protected virtual void OnClosed() {
	}

	protected virtual void OnReceivedBytes(ReadOnlySpan<byte> bytes) {
	}

	protected virtual void OnSentBytes(ReadOnlySpan<byte> bytes) {
	}

	#endregion

	#region Notify methods

	protected void NotifyOpening() {
		OnOpening();
		// TODO: add a ShouldRaiseAsync property
		Tools.Threads.RaiseAsync(Opening);
	}

	protected void NotifyOpened() {
		OnOpened();
		Tools.Threads.RaiseAsync(Opened);
	}

	protected void NotifyClosing() {
		OnClosing();
		Tools.Threads.RaiseAsync(Closing);
	}

	protected void NotifyClosed() {
		// Closed is raised even when the hook throws, so whoever waits for the channel to close, such as its orchestrator, still learns of it
		try {
			OnClosed();
		} finally {
			Tools.Threads.RaiseAsync(Closed);
		}
	}

	/// <summary>
	/// Raises <see cref="ReceivedBytes"/> on a worker, as the other events are raised. The channel is in use until the handlers have returned, so the
	/// work that a handler begins with the message, under a use scope of its own, starts before the channel can be retired.
	/// </summary>
	protected void NotifyReceivedBytes(byte[] bytes) {
		// A retired channel is closing, so its last messages are raised without a use
		OnReceivedBytes(bytes);
		var handlers = ReceivedBytes;
		var use = TryEnterUseScope(out var scope) ? scope : null;
		Task.Factory.StartNew(() => {
			using (use)
				handlers?.Invoke(bytes);
		});
	}

	protected void NotifySentBytes(byte[] bytes) {
		OnSentBytes(bytes);
		Tools.Threads.RaiseAsync(SentBytes, bytes);
	}

	#endregion

	#region Aux

	private void CheckState(params ProtocolChannelState[] expectedStates) {
		if (!State.IsIn(expectedStates))
			throw new InvalidOperationException($"Channel state was not in {expectedStates.ToDelimittedString(", ")}");
	}

	private void SetState(ProtocolChannelState state) {
		// A closed channel takes no work, whether it was closed or its receive loop found the connection lost
		if (state == ProtocolChannelState.Closed) {
			using (_uses.EnterWriteScope())
				_retired = true;
		}
		State = state;
	}

	#endregion

}

