// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.IO;
using System.Threading;
using System.IO.Pipes;
using System.Threading.Tasks;

namespace Sphere10.Framework.Communications;

public abstract class AnonymousPipe : ProtocolChannel, IDisposable {
	public event EventHandlerEx<string> ReceivedString;
	public event EventHandlerEx<string> SentString;

	private PipeStream _readStream;
	private PipeStream _writeStream;
	private StreamReader _reader;
	private StreamWriter _writer;


	public override CommunicationRole Initiator => CommunicationRole.Server;

	/// <summary>
	/// Starts a child process and passes in the read/writer pipe handles.
	/// </summary>
	/// <param name="processPath">Path to the child process</param>
	/// <param name="arguments">Arguments to pass into the child process</param>
	/// <param name="argInjectorFunc">A callback which will inject the read and write pipe handle into the <paramref name="arguments"/>. The first argument of <paramref name="argInjectorFunc"/> is the entire arguments string (empty if none), the second argument is the server read pipe handle, the third argument is the server write pipe handle, the return value is the final argument string to pass into the process with read/write pipe handles injected.</param>
	/// <param name="mediator">Handles bad messages.</param>
	/// <returns>A channel used to send messages backwards and forwards</returns>
	/// <remarks>If <paramref name="argInjectorFunc"/> is null the read pipe handle and write pipe handle are passed consequtively.</remarks>
	public static AnonymousPipe ToChildProcess(string processPath, string arguments = "", Func<string, string, string, string> argInjectorFunc = null)
		=> new AnonymousServerPipe(processPath, arguments, argInjectorFunc);

	public static AnonymousPipe FromChildProcess(AnonymousPipeEndpoint serverEndpoint)
		=> new AnonymousClientPipe(serverEndpoint);

	public AnonymousPipeEndpoint Endpoint { get; protected set; }

	public async Task<bool> TrySendStringAsync(string @string, CancellationToken cancellationToken) {
		Guard.ArgumentNotNull(@string, nameof(@string));
		if (!State.IsIn(ProtocolChannelState.Opening, ProtocolChannelState.Open) || !IsConnectionAlive()) {
			return false;
		}
		try {
			if (OperatingSystem.IsWindows())
				await Task.Run(_writeStream.WaitForPipeDrain, cancellationToken); // ensure last message was read before new sent
			await _writer.WriteLineAsync(@string.AsMemory(), cancellationToken);
			NotifySentString(@string);
			return true;
		} catch {
			// do nothing
		}
		return false;
	}
	public override async ValueTask DisposeAsync() {
		await base.DisposeAsync();
		await DisposePipeResourcesAsync();
	}

	public override bool IsConnectionAlive() => _readStream is { IsConnected: true } && _writeStream is { IsConnected: true };

	public async Task<bool> TryWaitForStringAsync(string value, CancellationToken cancellationToken) {
		var taskCompletionSource = new TaskCompletionSource<bool>();
		cancellationToken.Register(() => { taskCompletionSource.TrySetResult(false); });

		void MonitorSync(string @string) {
			if (@string == value)
				taskCompletionSource.TrySetResult(true);
			this.ReceivedString -= MonitorSync;
		}

		this.ReceivedString += MonitorSync;

		return await taskCompletionSource.Task;
	}

	protected override async Task OpenInternalAsync() {
		(Endpoint, _readStream, _writeStream) = await OpenPipeInternalAsync();
		_writer = new StreamWriter(_writeStream, leaveOpen: true) { AutoFlush = true };
		_reader = new StreamReader(_readStream, leaveOpen: true);
	}

	protected abstract Task<(AnonymousPipeEndpoint endpoint, PipeStream readStream, PipeStream writeStream)> OpenPipeInternalAsync();

	protected override Task CloseInternalAsync() => DisposePipeResourcesAsync();

	protected override Task<bool> TrySendBytesInternalAsync(ReadOnlyMemory<byte> bytes, CancellationToken cancellationToken)
		=> TrySendStringAsync(Convert.ToBase64String(bytes.Span), cancellationToken);

	protected override async Task<byte[]> ReceiveBytesInternalAsync(CancellationToken cancellationToken) {
		var str = await ReceiveStringAsync(cancellationToken);
		if (string.IsNullOrEmpty(str))
			return Array.Empty<byte>();
		// Lines sent by TrySendStringAsync are plain text, already raised through ReceivedString, and carry no message bytes
		var buffer = new byte[str.Length * 3 / 4];
		if (!Convert.TryFromBase64String(str, buffer, out var bytesWritten))
			return Array.Empty<byte>();
		return buffer.AsSpan(0, bytesWritten).ToArray();
	}

	protected virtual void OnReceivedString(string @string) {
	}

	protected virtual void OnSentString(string @string) {
	}

	private async Task<string> ReceiveStringAsync(CancellationToken cancellationToken) {
		var @string = await _reader.ReadLineAsync().WithCancellationToken(cancellationToken).IgnoringCancellationException();
		if (!string.IsNullOrEmpty(@string))
			NotifyReceivedString(@string);
		return @string;
	}

	private async Task DisposePipeResourcesAsync() {
		// The wrappers leave both pipes open; this owner awaits each pipe's asynchronous disposal once.
		if (_writer is not null) {
			await _writer.DisposeAsync();
			_writer = null;
		}
		if (_reader is not null) {
			await Task.Run(_reader.Dispose);
			_reader = null;
		}
		if (_readStream is not null) {
			await _readStream.DisposeAsync();
			_readStream = null;
		}
		if (_writeStream is not null) {
			await _writeStream.DisposeAsync();
			_writeStream = null;
		}
	}

	private void NotifyReceivedString(string str) {
		OnReceivedString(str);
		ReceivedString?.Invoke(str);
	}

	private void NotifySentString(string str) {
		OnSentString(str);
		SentString?.Invoke(str);
	}

}

