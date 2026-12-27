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

namespace Sphere10.Framework;

/// <summary>
/// A transactional set of binary items in one file, such as signatures or content hashes, which keeps only the hash of each item and the index of its latest record
/// in memory. Its items are the keys of a <see cref="BSOBDictionary"/> whose values are empty. It also implements the <see cref="ILookup{TKey, TElement}"/> of each
/// item's record index.
/// </summary>
/// <remarks>
/// The storage, transactions and purge are described on <see cref="BSOBDictionaryBase{TValue, TIndexEntry}"/>. The lookup is implemented explicitly, so LINQ over
/// the set names its item type, such as <c>ToArray&lt;byte[]&gt;()</c>.
/// </remarks>
public class BSOBHashSet : SetBase<byte[]>, IBSOBCollection {
	public event EventHandlerEx<object> Loading { add => InternalDictionary.Loading += value; remove => InternalDictionary.Loading -= value; }
	public event EventHandlerEx<object> Loaded { add => InternalDictionary.Loaded += value; remove => InternalDictionary.Loaded -= value; }
	public event EventHandlerEx Committing { add => InternalDictionary.Committing += value; remove => InternalDictionary.Committing -= value; }
	public event EventHandlerEx Committed { add => InternalDictionary.Committed += value; remove => InternalDictionary.Committed -= value; }
	public event EventHandlerEx RollingBack { add => InternalDictionary.RollingBack += value; remove => InternalDictionary.RollingBack -= value; }
	public event EventHandlerEx RolledBack { add => InternalDictionary.RolledBack += value; remove => InternalDictionary.RolledBack -= value; }

	internal readonly BSOBDictionary InternalDictionary;

	/// <summary>
	/// Opens the set stored in the file <paramref name="fileDescriptor"/> names, whose list holds <paramref name="pageSize"/> records per page, and reads its
	/// records when <paramref name="accessMode"/> asks for it.
	/// </summary>
	/// <param name="keyChecksum">
	/// Checksum of a key that picks its group in the in-memory lookup, a <see cref="SIPHASH_2_4"/> of the key's bytes under a random key of the set's own when null
	/// </param>
	public BSOBHashSet(
		Sphere10FrameworkFileDescriptor fileDescriptor,
		long pageSize = Sphere10FrameworkDefaults.BSOBPageSize,
		IItemChecksummer<byte[]> keyChecksum = null,
		FileAccessMode accessMode = FileAccessMode.Default
	) : base(ByteArrayEqualityComparer.Instance) {
		// The items are the keys of the dictionary
		InternalDictionary = new BSOBDictionary(fileDescriptor, pageSize, keyChecksum, accessMode);
	}

	/// <summary>The number of items.</summary>
	public override int Count => checked((int)InternalDictionary.Count);

	/// <summary>Whether the file was opened for reading only, so every change throws a <see cref="NotSupportedException"/>.</summary>
	public override bool IsReadOnly => InternalDictionary.IsReadOnly;

	/// <summary>Whether the records have yet to be read before the set is used.</summary>
	public bool RequiresLoad => InternalDictionary.RequiresLoad;

	/// <summary>An object whose lock the set shares, if any.</summary>
	public ICriticalObject ParentCriticalObject { get => InternalDictionary.ParentCriticalObject; set => InternalDictionary.ParentCriticalObject = value; }

	/// <summary>The object whose monitor the access scope enters.</summary>
	public object Lock => InternalDictionary.Lock;

	/// <summary>Whether the calling thread holds the access scope.</summary>
	public bool IsLocked => InternalDictionary.IsLocked;

	/// <summary>The index of the latest record of <paramref name="item"/>, which is none when the set does not hold the item.</summary>
	IEnumerable<long> ILookup<byte[], long>.this[byte[] item] => RecordIndexes[item];

	// The lookup of record indexes, which the dictionary of the items keeps
	private ILookup<byte[], long> RecordIndexes => InternalDictionary;

	/// <summary>Enters the set's access scope, which every member takes, so a caller can group several members.</summary>
	public AccessScope EnterAccessScope() => InternalDictionary.EnterAccessScope();

	/// <summary>Reads every record, so the lookup names the latest record of each item.</summary>
	public void Load() => InternalDictionary.Load();

	/// <summary>Runs <see cref="Load"/> on the thread pool, so it is never awaited inside the access scope, whose monitor the awaiting thread would hold.</summary>
	public Task LoadAsync(CancellationToken cancellationToken = default) => Task.Run(Load, cancellationToken);

	/// <summary>Appends a record of <paramref name="item"/> unless the set holds it.</summary>
	/// <returns>Whether the item was added.</returns>
	public override bool Add(byte[] item) {
		// The search and the record share one access scope
		Guard.ArgumentNotNull(item, nameof(item));
		using (EnterAccessScope()) {
			if (InternalDictionary.ContainsKey(item))
				return false;
			InternalDictionary.Add(item, []);
			return true;
		}
	}

	/// <summary>Whether the set holds <paramref name="item"/>.</summary>
	public override bool Contains(byte[] item) => InternalDictionary.ContainsKey(item);

	/// <summary>Appends a record without a value, which removes <paramref name="item"/>.</summary>
	/// <returns>Whether the set held the item.</returns>
	public override bool Remove(byte[] item) => InternalDictionary.Remove(item);

	/// <summary>Removes every record, so the file holds none once committed.</summary>
	public override void Clear() => InternalDictionary.Clear();

	/// <summary>Copies the items to <paramref name="array"/> from <paramref name="arrayIndex"/>, under one access scope.</summary>
	public override void CopyTo(byte[][] array, int arrayIndex) {
		// One scope covers the copy, so no change falls between two items
		Guard.ArgumentNotNull(array, nameof(array));
		using (EnterAccessScope())
			foreach (var item in this)
				array[arrayIndex++] = item;
	}

	/// <summary>Enumerates the items in the order of their latest records.</summary>
	public override IEnumerator<byte[]> GetEnumerator() => InternalDictionary.Keys.GetEnumerator();

	/// <summary>Enumerates each item with the index of its latest record, in the order of those records.</summary>
	IEnumerator<IGrouping<byte[], long>> IEnumerable<IGrouping<byte[], long>>.GetEnumerator() => RecordIndexes.GetEnumerator();

	/// <summary>Commits the set, then replaces its file with one holding only the latest record of each item, which drops the records of removed items.</summary>
	public void Purge() => InternalDictionary.Purge();

	/// <summary>Writes the records appended since the last commit into the file.</summary>
	public virtual void Commit() => InternalDictionary.Commit();

	/// <summary>Runs <see cref="Commit"/> on the thread pool, so it is never awaited inside the access scope, whose monitor the awaiting thread would hold.</summary>
	public Task CommitAsync() => Task.Run(Commit);

	/// <summary>Discards the records appended since the last commit, and reads the committed records again before the <see cref="RolledBack"/> handlers run.</summary>
	public virtual void Rollback() => InternalDictionary.Rollback();

	/// <summary>Runs <see cref="Rollback"/> on the thread pool, so it is never awaited inside the access scope, whose monitor the awaiting thread would hold.</summary>
	public Task RollbackAsync() => Task.Run(Rollback);

	/// <summary>Closes the file, which discards the records appended since the last commit.</summary>
	public virtual void Dispose() => InternalDictionary.Dispose();
}
