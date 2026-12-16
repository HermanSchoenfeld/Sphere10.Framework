// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Threading;

namespace Sphere10.Framework;

/// <summary>
/// A set whose every member takes the set's read or write scope, and whose enumerator holds a read scope until it is disposed.
/// </summary>
/// <remarks>
/// Each member is atomic on its own. A sequence of calls that must see one state, such as a membership check followed by an add, takes an outer
/// <see cref="EnterWriteScope"/>. A set operation whose argument is this set enumerates it under the same lock, which the recursive default allows.
/// </remarks>
public class SynchronizedSet<TItem, TSet> : SetDecorator<TItem, TSet>, ISynchronizedObject where TSet : ISet<TItem> {

	private readonly SynchronizedObject _lock;

	public SynchronizedSet(TSet internalSet)
		: base(internalSet) {
		_lock = new SynchronizedObject();
	}

	public ISynchronizedObject ParentSyncObject {
		get => _lock.ParentSyncObject;
		set => _lock.ParentSyncObject = value;
	}

	public ReaderWriterLockSlim ThreadLock => _lock.ThreadLock;

	public ReadScope EnterReadScope() => _lock.EnterReadScope();

	public WriteScope EnterWriteScope() => _lock.EnterWriteScope();

	public override IEnumerator<TItem> GetEnumerator() {
		var readScope = EnterReadScope();
		try {
			return
				InternalSet
					.GetEnumerator()
					.DisposeWith(readScope);
		} catch {
			readScope.Dispose();
			throw;
		}
	}

	public override bool Add(TItem item) {
		using (EnterWriteScope())
			return InternalSet.Add(item);
	}

	public override void ExceptWith(IEnumerable<TItem> other) {
		using (EnterWriteScope())
			InternalSet.ExceptWith(other);
	}

	public override void IntersectWith(IEnumerable<TItem> other) {
		using (EnterWriteScope())
			InternalSet.IntersectWith(other);
	}

	public override bool IsProperSubsetOf(IEnumerable<TItem> other) {
		using (EnterReadScope())
			return InternalSet.IsProperSubsetOf(other);
	}

	public override bool IsProperSupersetOf(IEnumerable<TItem> other) {
		using (EnterReadScope())
			return InternalSet.IsProperSupersetOf(other);
	}

	public override bool IsSubsetOf(IEnumerable<TItem> other) {
		using (EnterReadScope())
			return InternalSet.IsSubsetOf(other);
	}

	public override bool IsSupersetOf(IEnumerable<TItem> other) {
		using (EnterReadScope())
			return InternalSet.IsSupersetOf(other);
	}

	public override bool Overlaps(IEnumerable<TItem> other) {
		using (EnterReadScope())
			return InternalSet.Overlaps(other);
	}

	public override bool SetEquals(IEnumerable<TItem> other) {
		using (EnterReadScope())
			return InternalSet.SetEquals(other);
	}

	public override void SymmetricExceptWith(IEnumerable<TItem> other) {
		using (EnterWriteScope())
			InternalSet.SymmetricExceptWith(other);
	}

	public override void UnionWith(IEnumerable<TItem> other) {
		using (EnterWriteScope())
			InternalSet.UnionWith(other);
	}

	public override void Clear() {
		using (EnterWriteScope())
			InternalSet.Clear();
	}

	public override bool Contains(TItem item) {
		using (EnterReadScope())
			return InternalSet.Contains(item);
	}

	public override void CopyTo(TItem[] array, int arrayIndex) {
		using (EnterReadScope())
			InternalSet.CopyTo(array, arrayIndex);
	}

	public override bool Remove(TItem item) {
		using (EnterWriteScope())
			return InternalSet.Remove(item);
	}

	public override int Count {
		get {
			using (EnterReadScope())
				return InternalSet.Count;
		}
	}

	public override bool IsReadOnly {
		get {
			using (EnterReadScope())
				return InternalSet.IsReadOnly;
		}
	}
}


public sealed class SynchronizedSet<TItem> : SynchronizedSet<TItem, ISet<TItem>> {

	public SynchronizedSet()
		: this(EqualityComparer<TItem>.Default) {
	}

	public SynchronizedSet(IEqualityComparer<TItem> equalityComparer)
		: this(new HashSet<TItem>(equalityComparer)) {
	}

	public SynchronizedSet(ISet<TItem> internalSet)
		: base(internalSet) {
	}
}

