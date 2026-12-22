// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework;

/// <summary>
/// The storage of the BSOB dictionaries, which keep millions of small binary objects under binary keys in one file and little memory. Each change appends a record of
/// a key and its value to a <see cref="TransactionalDynamicStreamPagedList{TItem}"/>, which stores the records next to each other, and a
/// <see cref="CompactLookup{TKey, TValue}"/> in memory finds the latest record of a key by the key's hash.
/// </summary>
/// <remarks>
/// <para>
/// Replacing a value appends a record of the key, and removing a key appends a record without a value, so no record is rewritten. Loading reads every record, and
/// the latest record of a key wins. Changes persist once committed, and a rollback reads the committed records again.
/// </para>
/// <para>
/// A purge writes the latest record of each key it keeps to a sibling file, whose path adds <see cref="Sphere10FrameworkDefaults.BSOBPurgeFileExtension"/> to the
/// file's. It then creates an empty file whose path adds <see cref="Sphere10FrameworkDefaults.BSOBPurgeDoneFileExtension"/> to the sibling's, moves the sibling over
/// the file and deletes the empty file. Opening the dictionary finishes a purge that was marked done and deletes the sibling of one that was not.
/// </para>
/// <para>
/// Every member takes the dictionary's access scope, which a caller enters to group several members. An enumeration takes it for one record at a time and fails
/// once the dictionary changes. The <see cref="ILookup{TKey, TElement}"/> of record indexes is implemented explicitly, so LINQ over the dictionary names its item
/// type, such as <c>ToArray&lt;KeyValuePair&lt;byte[], byte[]&gt;&gt;()</c>.
/// </para>
/// </remarks>
/// <typeparam name="TValue">Type of value the dictionary maps keys to</typeparam>
/// <typeparam name="TIndexEntry">Type of entry the lookup keeps for a key, naming the key's latest record</typeparam>
public abstract class BSOBDictionaryBase<TValue, TIndexEntry> : DictionaryBase<byte[], TValue>, ILookup<byte[], long>, ITransactionalObject, ICriticalObject,
	ILoadable, IDisposable where TIndexEntry : struct {
	public event EventHandlerEx<object> Loading;
	public event EventHandlerEx<object> Loaded;
	public event EventHandlerEx Committing;
	public event EventHandlerEx Committed;
	public event EventHandlerEx RollingBack;
	public event EventHandlerEx RolledBack;

	private readonly Sphere10FrameworkFileDescriptor _fileDescriptor;
	private readonly long _pageSize;
	private readonly IItemChecksummer<byte[]> _keyChecksum;
	private readonly FileAccessMode _accessMode;
	private readonly IItemSerializer<KeyValuePair<byte[], byte[]>> _recordSerializer;
	private readonly CompactLookup<int, TIndexEntry> _index;
	private readonly CriticalObject _criticalObject;
	private TransactionalDynamicStreamPagedList<KeyValuePair<byte[], byte[]>> _records;

	/// <summary>
	/// Opens the dictionary stored in the file <paramref name="fileDescriptor"/> names, whose list holds <paramref name="pageSize"/> records per page, after
	/// finishing or discarding a purge that a crash interrupted.
	/// </summary>
	/// <remarks>
	/// The derived dictionary loads the records at the end of its constructor when <paramref name="accessMode"/> asks for it, since loading calls its members.
	/// </remarks>
	/// <param name="keyChecksum">Checksum of a key that picks its group in the lookup, the MurmurHash3 of the key's bytes when null</param>
	protected BSOBDictionaryBase(Sphere10FrameworkFileDescriptor fileDescriptor, long pageSize, IItemChecksummer<byte[]> keyChecksum, FileAccessMode accessMode) {
		// A record pairs a key with its value's bytes, and a record without a value removes its key
		Guard.ArgumentNotNull(fileDescriptor, nameof(fileDescriptor));
		Guard.ArgumentGT(pageSize, 0, nameof(pageSize));
		_fileDescriptor = fileDescriptor;
		_pageSize = pageSize;
		_keyChecksum = keyChecksum ?? new ActionChecksum<byte[]>(static key => key.GetMurMurHash3());
		_accessMode = accessMode;
		_recordSerializer = new KeyValuePairSerializer<byte[], byte[]>(ByteArraySerializer.Instance, ByteArraySerializer.Instance.AsNullableSerializer());
		_index = new CompactLookup<int, TIndexEntry>();
		_criticalObject = new CriticalObject();

		// The file opens once a purge that a crash interrupted is finished or discarded, which a dictionary opened for reading leaves to the next writer
		if (!accessMode.IsReadOnly())
			CompletePurge();
		_records = OpenRecords();
	}

	/// <summary>The number of keys.</summary>
	public override long Count {
		get {
			// The lookup keeps one entry for each key
			using (EnterAccessScope())
				return _index.ValueCount;
		}
	}

	/// <summary>Whether the file was opened for reading only, so every change throws a <see cref="NotSupportedException"/>.</summary>
	public override bool IsReadOnly => _accessMode.IsReadOnly();

	/// <summary>Whether the records have yet to be read before the dictionary is used.</summary>
	public bool RequiresLoad { get; private set; } = true;

	/// <summary>An object whose lock the dictionary shares, if any.</summary>
	public ICriticalObject ParentCriticalObject { get => _criticalObject.ParentCriticalObject; set => _criticalObject.ParentCriticalObject = value; }

	/// <summary>The object whose monitor the access scope enters.</summary>
	public object Lock => _criticalObject.Lock;

	/// <summary>Whether the calling thread holds the access scope.</summary>
	public bool IsLocked => _criticalObject.IsLocked;

	/// <summary>The number of keys, each of which the lookup of record indexes groups with the index of its latest record.</summary>
	int ILookup<byte[], long>.Count => (int)Count;

	/// <summary>The index of the latest record of <paramref name="key"/>, which is none when the dictionary does not hold the key.</summary>
	IEnumerable<long> ILookup<byte[], long>.this[byte[] key] {
		get {
			// The lookup entry of the key names its latest record
			Guard.ArgumentNotNull(key, nameof(key));
			using (EnterAccessScope()) {
				CheckLoaded();
				return TryFindRecord(key, GetHash(key), out var entry, out _) ? [GetRecordIndex(entry)] : [];
			}
		}
	}

	// The sibling file that a purge writes the kept records to
	private string PurgeFilePath => _fileDescriptor.Path + Sphere10FrameworkDefaults.BSOBPurgeFileExtension;

	// The empty file that marks the purge file complete
	private string PurgeDoneFilePath => PurgeFilePath + Sphere10FrameworkDefaults.BSOBPurgeDoneFileExtension;

	/// <summary>Enters the dictionary's access scope, which every member takes, so a caller can group several members.</summary>
	public AccessScope EnterAccessScope() => _criticalObject.EnterAccessScope();

	/// <summary>Reads every record, so the lookup names the latest record of each key.</summary>
	public void Load() {
		// A dictionary is loaded once, and a rollback reads the records again
		using (EnterAccessScope()) {
			if (!RequiresLoad)
				return;
			Loading?.Invoke(this);
			ReadIndex();
			RequiresLoad = false;
			Loaded?.Invoke(this);
		}
	}

	/// <summary>Not supported, since the access scope is a monitor that no wait may hold. Schedule <see cref="Load"/> instead.</summary>
	public Task LoadAsync(CancellationToken cancellationToken = default)
		=> throw new NotSupportedException($"Schedule {nameof(Load)}, since the access scope is a monitor that no wait may hold");

	/// <summary>Reads the value of <paramref name="key"/> from its latest record.</summary>
	public override bool TryGetValue(byte[] key, out TValue value) {
		// The latest record of the key holds its value
		Guard.ArgumentNotNull(key, nameof(key));
		using (EnterAccessScope()) {
			CheckLoaded();
			if (TryFindRecord(key, GetHash(key), out _, out var storedValue)) {
				value = FromStoredValue(storedValue);
				return true;
			}
			value = default;
			return false;
		}
	}

	/// <summary>Appends a record of <paramref name="key"/> and <paramref name="value"/>.</summary>
	/// <exception cref="ArgumentException">The dictionary already holds the key.</exception>
	public override void Add(byte[] key, TValue value) {
		// A key that is already there keeps its value
		Guard.ArgumentNotNull(key, nameof(key));
		var storedValue = ToStoredValue(value);
		using (EnterAccessScope()) {
			CheckWritable();
			CheckLoaded();
			var hash = GetHash(key);
			if (TryFindRecord(key, hash, out _, out _))
				throw new ArgumentException("An item with the same key has already been added", nameof(key));
			AppendRecord(key, hash, storedValue, null);
		}
	}

	/// <summary>Appends a record that replaces the value of <paramref name="key"/>.</summary>
	/// <exception cref="KeyNotFoundException">The dictionary does not hold the key.</exception>
	public override void Update(byte[] key, TValue value) {
		// The new record takes the lookup entry of the key's latest record
		Guard.ArgumentNotNull(key, nameof(key));
		var storedValue = ToStoredValue(value);
		using (EnterAccessScope()) {
			CheckWritable();
			CheckLoaded();
			var hash = GetHash(key);
			if (!TryFindRecord(key, hash, out var entry, out _))
				throw new KeyNotFoundException("The key was not found");
			AppendRecord(key, hash, storedValue, entry);
		}
	}

	/// <summary>Whether the dictionary holds <paramref name="key"/>.</summary>
	public override bool ContainsKey(byte[] key) {
		// The key of a record that the hash's entries name tells the key from keys of the same hash
		Guard.ArgumentNotNull(key, nameof(key));
		using (EnterAccessScope()) {
			CheckLoaded();
			return TryFindRecord(key, GetHash(key), out _, out _);
		}
	}

	/// <summary>Whether the dictionary maps the key of <paramref name="item"/> to the item's value.</summary>
	public override bool Contains(KeyValuePair<byte[], TValue> item) {
		// The latest record of the key holds the value compared
		Guard.ArgumentNotNull(item.Key, nameof(item));
		using (EnterAccessScope()) {
			CheckLoaded();
			return TryFindRecord(item.Key, GetHash(item.Key), out _, out var storedValue) && ValueEquals(FromStoredValue(storedValue), item.Value);
		}
	}

	/// <summary>Appends a record without a value, which removes <paramref name="key"/>.</summary>
	/// <returns>Whether the dictionary held the key.</returns>
	public override bool Remove(byte[] key) {
		// A key that is not there needs no record
		Guard.ArgumentNotNull(key, nameof(key));
		using (EnterAccessScope()) {
			CheckWritable();
			CheckLoaded();
			var hash = GetHash(key);
			if (!TryFindRecord(key, hash, out var entry, out _))
				return false;
			AppendRecord(key, hash, null, entry);
			return true;
		}
	}

	/// <summary>Appends a record without a value, which removes the key of <paramref name="item"/> when the dictionary maps it to the item's value.</summary>
	/// <returns>Whether the dictionary mapped the key to the value.</returns>
	public override bool Remove(KeyValuePair<byte[], TValue> item) {
		// The latest record of the key holds the value compared
		Guard.ArgumentNotNull(item.Key, nameof(item));
		using (EnterAccessScope()) {
			CheckWritable();
			CheckLoaded();
			var hash = GetHash(item.Key);
			if (!TryFindRecord(item.Key, hash, out var entry, out var storedValue) || !ValueEquals(FromStoredValue(storedValue), item.Value))
				return false;
			AppendRecord(item.Key, hash, null, entry);
			return true;
		}
	}

	/// <summary>Removes every record, so the file holds none once committed.</summary>
	public override void Clear() {
		// The list gives back its pages, and the lookup its entries
		using (EnterAccessScope()) {
			CheckWritable();
			CheckLoaded();
			_records.Clear();
			_index.Clear();
			UpdateVersion();
		}
	}

	/// <summary>Copies the keys and values to <paramref name="array"/> from <paramref name="arrayIndex"/>, under one access scope.</summary>
	public override void CopyTo(KeyValuePair<byte[], TValue>[] array, int arrayIndex) {
		// One scope covers the copy, so no change falls between two items
		Guard.ArgumentNotNull(array, nameof(array));
		using (EnterAccessScope())
			foreach (var item in this)
				array[arrayIndex++] = item;
	}

	/// <summary>Enumerates the keys and values in the order of their latest records.</summary>
	public override IEnumerator<KeyValuePair<byte[], TValue>> GetEnumerator()
		=> EnumerateLatestRecords()
			.Select(latest => new KeyValuePair<byte[], TValue>(latest.Record.Key, FromStoredValue(latest.Record.Value)))
			.GetEnumerator();

	/// <summary>Enumerates each key with the index of its latest record, in the order of those records.</summary>
	IEnumerator<IGrouping<byte[], long>> IEnumerable<IGrouping<byte[], long>>.GetEnumerator()
		=> EnumerateLatestRecords()
			.Select(latest => (IGrouping<byte[], long>)new Grouping<byte[], long>(latest.Record.Key, [latest.Index]))
			.GetEnumerator();

	/// <summary>Whether the dictionary holds <paramref name="key"/>.</summary>
	bool ILookup<byte[], long>.Contains(byte[] key) => ContainsKey(key);

	/// <summary>Writes the records appended since the last commit into the file.</summary>
	public virtual void Commit() {
		// The list's pages wait beside the file until the commit
		using (EnterAccessScope())
			_records.Commit();
	}

	/// <summary>Not supported, since the access scope is a monitor that no wait may hold. Schedule <see cref="Commit"/> instead.</summary>
	public Task CommitAsync() => throw new NotSupportedException($"Schedule {nameof(Commit)}, since the access scope is a monitor that no wait may hold");

	/// <summary>Discards the records appended since the last commit, and reads the committed records again before the <see cref="RolledBack"/> handlers run.</summary>
	public virtual void Rollback() {
		// The list reads its reverted pages, and the dictionary its records, as the rollback is relayed
		using (EnterAccessScope())
			_records.Rollback();
	}

	/// <summary>Not supported, since the access scope is a monitor that no wait may hold. Schedule <see cref="Rollback"/> instead.</summary>
	public Task RollbackAsync() => throw new NotSupportedException($"Schedule {nameof(Rollback)}, since the access scope is a monitor that no wait may hold");

	/// <summary>Closes the file, which discards the records appended since the last commit.</summary>
	public virtual void Dispose() {
		// The dictionary stops relaying the list's events first, since closing the file rolls back
		using (EnterAccessScope()) {
			UnsubscribeFromRecords(_records);
			_records.Dispose();
		}
	}

	/// <summary>
	/// Commits the dictionary, then replaces its file with one holding the latest record of each key whose lookup entry <paramref name="keep"/> accepts, which drops
	/// the replaced records and the records that removed keys.
	/// </summary>
	protected void Purge(Predicate<TIndexEntry> keep) {
		// The purge starts from the committed records, since it replaces the file
		Guard.ArgumentNotNull(keep, nameof(keep));
		using (EnterAccessScope()) {
			CheckWritable();
			CheckLoaded();
			_records.Commit();

			// The kept records go to the sibling file, which is marked done once it is on the disk, and a purge that fails before then leaves no sibling
			try {
				using var purgeStream = new FileStream(PurgeFilePath, FileMode.Create, FileAccess.ReadWrite, FileShare.None);
				var purgedRecords = new StreamPagedList<KeyValuePair<byte[], byte[]>>(
					StreamPagedListType.Dynamic,
					_recordSerializer,
					purgeStream,
					_pageSize,
					_fileDescriptor.Endianness
				);
				foreach (var latest in EnumerateLatestRecords())
					if (keep(latest.Entry))
						purgedRecords.Add(latest.Record);
				purgeStream.Flush(true);
			} catch {
				Tools.Exceptions.ExecuteIgnoringException(() => Tools.FileSystem.DeleteFile(PurgeFilePath));
				throw;
			}
			Tools.FileSystem.CreateBlankFile(PurgeDoneFilePath);

			// The dictionary closes its file, moves the sibling over it and reads the records of the file it opens, which is the old file if the move failed
			UnsubscribeFromRecords(_records);
			_records.Dispose();
			try {
				CompletePurge();
			} finally {
				_records = OpenRecords();
				ReadIndex();
				UpdateVersion();
			}
		}
	}

	/// <summary>The index of the record that <paramref name="indexEntry"/> names.</summary>
	protected abstract long GetRecordIndex(TIndexEntry indexEntry);

	/// <summary>The lookup entry naming the record at <paramref name="recordIndex"/>, whose value is stored as <paramref name="storedValue"/>.</summary>
	protected abstract TIndexEntry CreateIndexEntry(long recordIndex, byte[] storedValue);

	/// <summary>The bytes that a record stores for <paramref name="value"/>, which are never null, since a record without a value removes its key.</summary>
	protected abstract byte[] ToStoredValue(TValue value);

	/// <summary>The value that a record stores as <paramref name="storedValue"/>.</summary>
	protected abstract TValue FromStoredValue(byte[] storedValue);

	/// <summary>
	/// Whether two values are equal, as <see cref="Contains(KeyValuePair{byte[], TValue})"/> and <see cref="Remove(KeyValuePair{byte[], TValue})"/> compare them.
	/// </summary>
	protected abstract bool ValueEquals(TValue x, TValue y);

	// The checksum of a key, which picks the key's group in the lookup
	private int GetHash(byte[] key) => _keyChecksum.CalculateChecksum(key);

	// Finds the lookup entry of a key and the stored value of the record it names, reading the record that each entry of the key's hash names until one
	// holds the key
	private bool TryFindRecord(byte[] key, int hash, out TIndexEntry entry, out byte[] storedValue) {
		// Keys of the same hash share a group of the lookup, and their stored keys tell them apart
		foreach (var candidate in _index[hash]) {
			var record = _records.Read(GetRecordIndex(candidate));
			if (ByteArrayEqualityComparer.Instance.Equals(record.Key, key)) {
				entry = candidate;
				storedValue = record.Value;
				return true;
			}
		}

		// No record holds the key
		entry = default;
		storedValue = null;
		return false;
	}

	// Appends a record of a key, which takes the lookup entry of the key's previous record, if any. A record without a value only drops the entry
	private void AppendRecord(byte[] key, int hash, byte[] storedValue, TIndexEntry? previousEntry) {
		// The record is in the list before the lookup names it
		_records.Add(new KeyValuePair<byte[], byte[]>(key, storedValue));
		if (previousEntry is { } previous)
			_index.Remove(hash, previous);
		if (storedValue is not null)
			_index.Add(hash, CreateIndexEntry(_records.Count - 1, storedValue));
		UpdateVersion();
	}

	// Enumerates the latest record of each key with its index and lookup entry, in the order of the records. Each record is read under the access scope, and the
	// enumeration fails once the dictionary changes
	private IEnumerable<(KeyValuePair<byte[], byte[]> Record, long Index, TIndexEntry Entry)> EnumerateLatestRecords() {
		// The version is read under the scope that guards it
		int version;
		using (EnterAccessScope())
			version = Version;

		// A record is the latest of its key when the lookup names its index, and a record without a value never is
		for (var recordIndex = 0L; ; recordIndex++) {
			KeyValuePair<byte[], byte[]> record;
			TIndexEntry entry = default;
			using (EnterAccessScope()) {
				CheckLoaded();
				CheckVersion(version);
				if (recordIndex >= _records.Count)
					yield break;
				record = _records.Read(recordIndex);
				var isLatest = false;
				if (record.Value is not null)
					foreach (var candidate in _index[GetHash(record.Key)])
						if (GetRecordIndex(candidate) == recordIndex) {
							entry = candidate;
							isLatest = true;
							break;
						}
				if (!isLatest)
					continue;
			}
			yield return (record, recordIndex, entry);
		}
	}

	// Reads every record in order, so the latest record of a key replaces the lookup entry of an earlier one and a record without a value drops it
	private void ReadIndex() {
		// The list reads its pages first
		if (_records.RequiresLoad)
			_records.Load();
		_index.Clear();

		// An earlier record of a key is found by reading the records that the entries of its hash name
		var recordIndex = 0L;
		foreach (var record in _records) {
			var hash = GetHash(record.Key);
			if (TryFindRecord(record.Key, hash, out var entry, out _))
				_index.Remove(hash, entry);
			if (record.Value is not null)
				_index.Add(hash, CreateIndexEntry(recordIndex, record.Value));
			recordIndex++;
		}
	}

	// Moves a purge file that was marked done over the dictionary's file, or deletes one that was not, so the file holds every record or only the purged ones
	private void CompletePurge() {
		// A mark without a purge file is left when the move happened before the mark was deleted
		if (File.Exists(PurgeDoneFilePath)) {
			if (File.Exists(PurgeFilePath))
				Tools.FileSystem.MoveFile(PurgeFilePath, _fileDescriptor.Path, overwrite: true);
			Tools.FileSystem.DeleteFile(PurgeDoneFilePath);
		} else if (File.Exists(PurgeFilePath))
			Tools.FileSystem.DeleteFile(PurgeFilePath);
	}

	// Opens the list of records over the dictionary's file, relaying its transaction events as the dictionary's
	private TransactionalDynamicStreamPagedList<KeyValuePair<byte[], byte[]>> OpenRecords() {
		// The list loads its pages at once when the access mode asks for it
		var records = new TransactionalDynamicStreamPagedList<KeyValuePair<byte[], byte[]>>(_fileDescriptor, _recordSerializer, _pageSize, _accessMode);
		records.Committing += RelayCommitting;
		records.Committed += RelayCommitted;
		records.RollingBack += RelayRollingBack;
		records.RolledBack += RelayRolledBack;
		return records;
	}

	// Stops relaying the transaction events of a list of records that is about to close
	private void UnsubscribeFromRecords(TransactionalDynamicStreamPagedList<KeyValuePair<byte[], byte[]>> records) {
		// Closing the list's file rolls back, which the dictionary must not follow
		records.Committing -= RelayCommitting;
		records.Committed -= RelayCommitted;
		records.RollingBack -= RelayRollingBack;
		records.RolledBack -= RelayRolledBack;
	}

	// Raises the dictionary's event for the list's
	private void RelayCommitting() => Committing?.Invoke();

	// Raises the dictionary's event for the list's
	private void RelayCommitted() => Committed?.Invoke();

	// Raises the dictionary's event for the list's
	private void RelayRollingBack() => RollingBack?.Invoke();

	// Reads the records of the reverted file again before the handlers of the dictionary's event run
	private void RelayRolledBack() {
		// A dictionary that was never loaded has nothing to read again
		if (!RequiresLoad) {
			ReadIndex();
			UpdateVersion();
		}
		RolledBack?.Invoke();
	}

	// Refuses a change to a dictionary opened for reading only
	private void CheckWritable() {
		// The file refuses writes too, but the dictionary refuses before it changes anything
		if (IsReadOnly)
			throw new NotSupportedException("The dictionary is read-only");
	}

	// Refuses to use a dictionary whose records have not been read
	private void CheckLoaded() {
		// Loading reads the records into the lookup
		if (RequiresLoad)
			throw new InvalidOperationException("The dictionary has not been loaded");
	}
}
