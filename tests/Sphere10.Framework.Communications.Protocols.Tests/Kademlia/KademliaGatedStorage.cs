// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Net;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Communications.Protocols.Tests;

/// <summary>
/// A storage in memory whose snapshots a test can hold up, so the test catches a node at work inside its storage and counts how often the node reads
/// it. Its scopes are those of the memory storage it wraps, so the node's write scopes exclude each other as they do there.
/// </summary>
internal sealed class KademliaGatedStorage : IKademliaStorage {
	private readonly KademliaMemoryStorage _storage = new();
	private readonly Synchronized<TaskCompletionSource> _gate = new(null);
	private readonly TaskCompletionSource _entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
	private readonly Synchronized<int> _snapshots = new(0);

	/// <summary>Completes when a snapshot has met the gate that <see cref="Hold"/> closed.</summary>
	public Task Entered => _entered.Task;

	/// <summary>The snapshots taken so far, including one the gate holds up.</summary>
	public int Snapshots => _snapshots.Value;

	/// <inheritdoc />
	public int Count => _storage.Count;

	/// <inheritdoc />
	public KademliaStorageUsage Usage => _storage.Usage;

	/// <inheritdoc />
	public ReaderWriterLockSlim ThreadLock => _storage.ThreadLock;

	/// <inheritdoc />
	public ISynchronizedObject ParentSyncObject {
		get => _storage.ParentSyncObject;
		set => _storage.ParentSyncObject = value;
	}

	/// <summary>Makes every snapshot from now on wait for <see cref="Release"/>.</summary>
	public void Hold() => _gate.Value = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

	/// <summary>Lets the snapshots that wait, and every later one, go on.</summary>
	public void Release() => _gate.Value?.TrySetResult();

	/// <inheritdoc />
	public ReadScope EnterReadScope() => _storage.EnterReadScope();

	/// <inheritdoc />
	public WriteScope EnterWriteScope() => _storage.EnterWriteScope();

	/// <inheritdoc />
	public KademliaStorageUsage GetUsage(IPAddress source) => _storage.GetUsage(source);

	/// <inheritdoc />
	public bool TryGet(KademliaID key, out KademliaStoredValue value) => _storage.TryGet(key, out value);

	/// <inheritdoc />
	public void Set(KademliaStoredValue value) => _storage.Set(value);

	/// <inheritdoc />
	public bool Remove(KademliaID key) => _storage.Remove(key);

	/// <inheritdoc />
	public KademliaStoredValue[] GetAll() {
		// A snapshot counts when it begins, and waits on the calling thread while the gate is closed
		using (_snapshots.EnterWriteScope())
			_snapshots.Value++;
		var gate = _gate.Value;
		if (gate is not null) {
			_entered.TrySetResult();
			gate.Task.Wait();
		}
		return _storage.GetAll();
	}
}
