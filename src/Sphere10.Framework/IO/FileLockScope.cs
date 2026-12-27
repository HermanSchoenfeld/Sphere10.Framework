// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework;

/// <summary>
/// Holds a lock file open for this scope alone, so that scopes entered on the same file take turns, whether they are in this process,
/// in another process or in another container that shares the volume.
/// </summary>
/// <remarks>
/// Obtain this scope through <see cref="Tools.Scope.EnterFileLockScope"/>. The lock is the operating system's: an exclusive share on
/// Windows and an advisory <c>flock</c> on macOS and Linux, which .NET takes for <see cref="FileShare.None"/>. It is released when the
/// scope is disposed or the process ends, and the file itself stays, empty, for the next scope. Every party must enter a scope, because
/// an advisory lock does not stop a program that opens the file without one. A volume whose file system does not share locks between
/// machines, such as some network shares, gives no exclusion across them, and setting <c>DOTNET_SYSTEM_IO_DISABLEFILELOCKING</c> turns
/// the Unix lock off. Keep one concrete local instance, normally with <c>using</c>, and dispose it once.
/// </remarks>
public readonly struct FileLockScope : IScope {
	// How long a scope waits before it tries a held lock again
	private static readonly TimeSpan RetryInterval = TimeSpan.FromMilliseconds(15);

	private readonly FileStream _file;

	/// <summary>Waits until no other scope holds <paramref name="path"/>, for at most <paramref name="timeout"/>, creating the file when it is missing.</summary>
	/// <exception cref="TimeoutException">Another scope held the lock for longer than <paramref name="timeout"/>.</exception>
	/// <exception cref="DirectoryNotFoundException">The folder of <paramref name="path"/> does not exist.</exception>
	internal FileLockScope(string path, TimeSpan timeout) {
		// A held lock fails the open at once, so the open is tried again until the time is up. A missing folder or a refused
		// permission fails at once, because waiting would not change it
		Guard.ArgumentNotNullOrEmpty(path, nameof(path));
		Guard.Argument(timeout >= TimeSpan.Zero || timeout == Timeout.InfiniteTimeSpan, nameof(timeout), "The timeout must be zero or more, or infinite.");
		var stopwatch = Stopwatch.StartNew();
		while (true) {
			try {
				_file = new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
				return;
			} catch (IOException error) when (error is not (DirectoryNotFoundException or FileNotFoundException or PathTooLongException)) {
				if (timeout != Timeout.InfiniteTimeSpan && stopwatch.Elapsed >= timeout)
					throw new TimeoutException($"The lock file {path} was held by another process or scope for longer than {timeout}.", error);
				Thread.Sleep(RetryInterval);
			}
		}
	}

	/// <summary>The full path of the lock file.</summary>
	public string Path => _file.Name;

	/// <summary>Releases the lock by closing the file.</summary>
	public void Dispose() => _file?.Dispose();

	/// <summary>Releases the lock at once in the calling thread, as <see cref="Dispose"/> does, and returns a completed task.</summary>
	public ValueTask DisposeAsync() {
		Dispose();
		return ValueTask.CompletedTask;
	}
}
