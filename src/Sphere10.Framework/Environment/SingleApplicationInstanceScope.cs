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

namespace Sphere10.Framework;

/// <summary>
/// Used to prevent
/// </summary>
/// <example>
///		[1] Quits application if application is already running
///        static void Main(string[] args) {
///				using (new SingleApplicationScope()) {
///					...
///				}
///			}
///			
///		[2] Throws exception instead of quits
///        static void Main(string[] args) {
///			 try {
///					using (new SingleApplicationScope(throwInsteadOfQuit: true)) {
///						...
///					}
///				} catch (ApplicationAlreadyRunningException e) {
///					.. notify user
///				}
///			}
/// </example>
public struct SingleApplicationInstanceScope : IScope {
	public Mutex _mutex;

	public SingleApplicationInstanceScope()
		: this(false, -1) {
	}

	public SingleApplicationInstanceScope(bool throwInsteadOfQuit = false, int exitCode = -1) {
		bool singleInstance;
		_mutex = new Mutex(false, "Local\\" + Tools.Runtime.GetEntryAssembly().FullName, out singleInstance);
		if (!singleInstance) {
			if (throwInsteadOfQuit) {
				throw new ApplicationAlreadyRunningException();
			}
			Environment.Exit(exitCode);
		}
	}

	public void Dispose() => _mutex?.Dispose();

	/// <summary>Disposes at once in the calling thread, as <see cref="Dispose"/> does, and returns a completed task.</summary>
	public ValueTask DisposeAsync() {
		Dispose();
		return ValueTask.CompletedTask;
	}

}

