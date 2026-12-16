// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Windows;

/// <summary>Owns one isolated helper, bounded redirected transport and asynchronous termination. It does not interpret result protocols or operation outcomes.</summary>
/// <remarks>One lock guards the disposal task and what the error drain and the cleanup publish, which any thread may read.</remarks>
public sealed class WindowsProcessWorkerSession : IAsyncDisposable {
	private readonly Process _process;
	private readonly WindowsProcessWorkerSessionOptions _options;
	private readonly char[] _outputBuffer = new char[4096];
	private readonly CancellationTokenSource _errorLifetime = new();
	private readonly SynchronizedObject _lock = new();
	private int _outputOffset;
	private int _outputCount;
	private Task _errors;
	private Task _disposal;
	private bool _started;
	private string _standardError = string.Empty;
	private bool _errorTruncated;
	private Exception[] _cleanupErrors = Array.Empty<Exception>();

	private WindowsProcessWorkerSession(ProcessStartInfo startInfo, WindowsProcessWorkerSessionOptions options) {
		_options = options;
		startInfo.UseShellExecute = false;
		startInfo.CreateNoWindow = true;
		startInfo.RedirectStandardOutput = true;
		startInfo.RedirectStandardError = true;
		startInfo.RedirectStandardInput = options.RedirectStandardInput;
		startInfo.StandardOutputEncoding = Encoding.UTF8;
		startInfo.StandardErrorEncoding = Encoding.UTF8;
		_process = new Process { StartInfo = startInfo };
	}

	public ProcessIdentity Identity { get; private set; }
	public Task<int> Exit { get; private set; }

	/// <summary>The standard error the worker has written so far, up to the options' character budget.</summary>
	public string StandardError {
		get {
			using (_lock.EnterReadScope())
				return _standardError;
		}
	}

	/// <summary>Whether the worker wrote more standard error than the budget kept.</summary>
	public bool ErrorTruncated {
		get {
			using (_lock.EnterReadScope())
				return _errorTruncated;
		}
	}

	public bool TerminationConfirmed => Exit?.IsCompletedSuccessfully == true;

	/// <summary>A copy of what failed during disposal. It is empty until disposal has finished.</summary>
	public Exception[] CleanupErrors {
		get {
			// The published array is never changed, so it is copied outside the lock
			Exception[] errors;
			using (_lock.EnterReadScope())
				errors = _cleanupErrors;
			return (Exception[])errors.Clone();
		}
	}

	/// <summary>Transfers the fresh start descriptor to an owned worker. Starting and reading native process identity occur on a worker.</summary>
	public static async Task<WindowsProcessWorkerSession> StartAsync(ProcessStartInfo startInfo, WindowsProcessWorkerSessionOptions options = null, CancellationToken cancellationToken = default) {
		Guard.ArgumentNotNull(startInfo, nameof(startInfo));
		options ??= new WindowsProcessWorkerSessionOptions();
		options.Validate();
		var session = new WindowsProcessWorkerSession(startInfo, options);
		var accepted = false;
		await using var reject = Tools.Scope.ExecuteOnDisposeAsync(async () => {
			if (!accepted)
				await session.DisposeAsync().ConfigureAwait(false);
		});
		await Task.Run(() => session.StartCore(cancellationToken.ThrowIfCancellationRequested), cancellationToken).ConfigureAwait(false);
		cancellationToken.ThrowIfCancellationRequested();
		accepted = true;
		return session;
	}

	/// <summary>Reads one UTF-8 protocol line within the caller's character and cancellation budgets. One reader at a time owns stdout.</summary>
	public async Task<string> ReadLineAsync(int maximumCharacters = 128 * 1024, CancellationToken cancellationToken = default) {
		Guard.ArgumentInRange(maximumCharacters, 1, 1024 * 1024, nameof(maximumCharacters));
		var text = new StringBuilder(Math.Min(maximumCharacters, 4096));
		while (true) {
			cancellationToken.ThrowIfCancellationRequested();
			if (_outputOffset == _outputCount) {
				_outputCount = await _process.StandardOutput.ReadAsync(_outputBuffer.AsMemory(), cancellationToken).ConfigureAwait(false);
				_outputOffset = 0;
				if (_outputCount == 0)
					return text.Length == 0 ? null : text.ToString();
			}
			var newline = Array.IndexOf(_outputBuffer, '\n', _outputOffset, _outputCount - _outputOffset);
			var end = newline < 0 ? _outputCount : newline;
			var length = end - _outputOffset;
			Guard.Ensure(length <= maximumCharacters - text.Length, "The isolated worker returned an oversized protocol line.");
			text.Append(_outputBuffer, _outputOffset, length);
			_outputOffset = end + (newline < 0 ? 0 : 1);
			if (newline < 0)
				continue;
			if (text.Length > 0 && text[^1] == '\r')
				text.Length--;
			return text.ToString();
		}
	}

	/// <summary>Writes and flushes one bounded request line. The caller serializes writers and owns the operation timeout.</summary>
	public async Task WriteLineAsync(string line, int maximumCharacters = 128 * 1024, CancellationToken cancellationToken = default) {
		Guard.ArgumentNotNull(line, nameof(line));
		Guard.ArgumentInRange(maximumCharacters, 1, 1024 * 1024, nameof(maximumCharacters));
		Guard.Argument(line.Length <= maximumCharacters && !line.Contains('\r') && !line.Contains('\n'), nameof(line), "Supply one bounded protocol line.");
		Guard.Ensure(_options.RedirectStandardInput, "This worker was not configured to accept requests.");
		await _process.StandardInput.WriteLineAsync(line.AsMemory(), cancellationToken).ConfigureAwait(false);
		await _process.StandardInput.FlushAsync(cancellationToken).ConfigureAwait(false);
	}

	/// <summary>Runs cleanup once, with independent bounded budgets even when the operation was canceled.</summary>
	public ValueTask DisposeAsync() {
		using var scope = _lock.EnterWriteScope();
		return new ValueTask(_disposal ??= Task.Run(DisposeCoreAsync));
	}

	private void StartCore(Action checkpoint) {
		Debug.AssertNotMainThread();
		checkpoint();
		Guard.Ensure(_process.Start(), "Unable to start the isolated Windows inspection worker.");
		_started = true;
		// Install exit observation before identity/error metadata can fail, so rejected startup still drains the held native process.
		Exit = ObserveExitAsync();
		_errors = DrainErrorsAsync();
		checkpoint();
		Identity = new ProcessIdentity(_process.Id, _process.StartTime.ToUniversalTime());
	}

	private async Task<int> ObserveExitAsync() {
		await _process.WaitForExitAsync().ConfigureAwait(false);
		return _process.ExitCode;
	}

	private async Task DrainErrorsAsync() {
		var buffer = new char[4096];
		var text = new StringBuilder(Math.Min(_options.MaximumErrorCharacters, 4096));
		while (true) {
			var count = await _process.StandardError.ReadAsync(buffer.AsMemory(), _errorLifetime.Token).ConfigureAwait(false);
			if (count == 0)
				return;
			var retain = Math.Min(count, _options.MaximumErrorCharacters - text.Length);
			text.Append(buffer, 0, retain);
			var standardError = text.ToString();
			using (_lock.EnterWriteScope()) {
				_standardError = standardError;
				if (retain < count)
					_errorTruncated = true;
			}
		}
	}

	private async Task DisposeCoreAsync() {
		Debug.AssertNotMainThread();
		using var releaseProcess = _process;
		using var releaseCancellation = _errorLifetime;
		var errors = new List<Exception>();
		if (_started) {
			Tools.Exceptions.ExecuteCapturingException(() => {
				if (!TerminationConfirmed && !_process.HasExited)
					_process.Kill(_options.KillDescendants);
			}, out var stopError);
			var termination = Exit == null ? null : await Tools.Exceptions.ExecuteCapturingExceptionAsync(() => Exit.WaitAsync(_options.TerminationTimeout)).ConfigureAwait(false);
			if (stopError != null && !TerminationConfirmed)
				errors.Add(stopError);
			if (termination != null)
				errors.Add(termination);
		}
		if (_errors != null) {
			var drain = await Tools.Exceptions.ExecuteCapturingExceptionAsync(() => _errors.WaitAsync(_options.ErrorDrainTimeout)).ConfigureAwait(false);
			if (drain != null) {
				errors.Add(drain);
				_errorLifetime.Cancel();
				_ = Tools.Exceptions.ExecuteCapturingExceptionAsync(() => _errors);
			}
		}
		if (Exit != null && !Exit.IsCompleted)
			_ = Tools.Exceptions.ExecuteCapturingExceptionAsync(() => Exit);
		var cleanupErrors = errors.ToArray();
		using (_lock.EnterWriteScope())
			_cleanupErrors = cleanupErrors;
	}
}
