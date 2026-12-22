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

/// <summary>Enters a critical object's lock when created and leaves it when disposed.</summary>
/// <remarks>Keep one concrete owner, normally a using local. Dispose that owner once.
/// Monitor acquisitions must be released on the acquiring thread.</remarks>
public readonly struct AccessScope : IScope {
	private readonly object _lock;
	private readonly CriticalObject _owner;

	/// <summary>Enters the lock of <paramref name="owner"/> and runs its open hook.</summary>
	/// <remarks>
	/// The scope keeps the lock it entered, so a parent that the hook assigns does not change the lock that disposal leaves. If the hook
	/// throws, the constructor leaves that lock before the exception propagates.
	/// </remarks>
	internal AccessScope(CriticalObject owner) {
		// Enter the lock captured here, and leave it again if the open hook fails
		Guard.ArgumentNotNull(owner, nameof(owner));
		_lock = owner.Lock;
		_owner = owner;
		Monitor.Enter(_lock);
		try {
			owner.NotifyAccessScopeOpened();
		} catch {
			Monitor.Exit(_lock);
			throw;
		}
	}

	public void Dispose() {
		Monitor.Exit(_lock);
		_owner.NotifyAccessScopeClosed();
	}

	public ValueTask DisposeAsync() => ValueTask.FromException(new NotSupportedException("Thread-affine lock scopes require synchronous disposal."));
}
