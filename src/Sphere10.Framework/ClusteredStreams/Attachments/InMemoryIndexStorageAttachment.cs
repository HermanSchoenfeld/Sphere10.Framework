// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace Sphere10.Framework;

public class InMemoryIndexStorageAttachment<TData> : PagedListStorageAttachmentBase<TData>, ILookup<TData, long> {

	private readonly Dictionary<TData, IExtendedCollection<long>> _groups;
	private readonly ExtendedLookup<TData, long> _lookup;

	public InMemoryIndexStorageAttachment(ClusteredStreams streams, string attachmentID, IItemSerializer<TData> datumSerializer, IEqualityComparer<TData> datumComparer)
		: base(streams, attachmentID, datumSerializer) {
		Guard.ArgumentNotNull(datumComparer, nameof(datumComparer));
		// The lookup works over groups that this attachment owns, so that it can drop the group of a value that lost its last slot
		_groups = new Dictionary<TData, IExtendedCollection<long>>(datumComparer);
		_lookup = new ExtendedLookup<TData, long>(_groups, _ => new ExtendedList<long>());
	}

	public int Count => _lookup.Count;

	protected override void AttachInternal() {
		base.AttachInternal();
		HydrateStore();
	}

	public TData Read(long index) {
		CheckAttached();
		return PagedList.Read(index);
	}

	public byte[] ReadBytes(long index) {
		CheckAttached();
		PagedList.ReadItemBytes(index, 0, null, out var bytes);
		return bytes;
	}

	public void Add(long index, TData data) {
		CheckAttached();
		Guard.Argument(index == PagedList.Count, nameof(index), "Index mismatches with expected index in store");
		PagedList.Add(data);
		_lookup.Add(data, index);
	}

	public void Update(long index, TData data) {
		CheckAttached();
		RemoveSlot(PagedList.Read(index), index);
		PagedList.Update(index, data);
		_lookup.Add(data, index);
	}
	public void Insert(long index, TData data) {
		CheckAttached();
		PagedList.Insert(index, data);
		HydrateStore(); // rebuild entire memory index since indices have shifted
	}

	public void Remove(long index) {
		CheckAttached();
		PagedList.RemoveAt(index);
		HydrateStore(); // rebuild entire memory index since indices have shifted
	}

	public void Reap(long index) {
		CheckAttached();
		RemoveSlot(PagedList.Read(index), index);
		// Reap doesn't delete item, only tombstones it
	}


	public void Clear() {
		CheckAttached();
		_lookup.Clear();
		PagedList.Clear();
	}

	public bool Contains(TData key) => _lookup.Contains(key);

	public IEnumerator<IGrouping<TData, long>> GetEnumerator() => _lookup.GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

	public IEnumerable<long> this[TData key] => _lookup[key];

	// Removes a slot from the group of a value, and the group once it is empty, so that a value without slots is gone as it is from
	// the stored index. A slot that is not listed under the value creates no group
	private void RemoveSlot(TData value, long index) {
		if (_groups.TryGetValue(value, out var slots) && slots.Remove(index) && slots.Count == 0)
			_groups.Remove(value);
	}

	private void HydrateStore() {
		// Loads the storage and fill out the lookup with the stored projections
		_lookup.Clear();
		using var _ = Streams.EnterAccessScope();
		var reserved = Streams.Header.ReservedStreams;
		for (var i = 0L; i < PagedList.Count; i++) {
			// reaped objects are ignored
			if (Streams.FastReadStreamDescriptorTraits(i + reserved).HasFlag(ClusteredStreamTraits.Reaped))
				continue;
			var value = PagedList.Read(i);
			_lookup.Add(value, i);
		}
	}
}

