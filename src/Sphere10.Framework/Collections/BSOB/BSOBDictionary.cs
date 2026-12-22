// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;

namespace Sphere10.Framework;

/// <summary>
/// A transactional dictionary of binary keys and values in one file, which keeps only the hash of each key and the index of its latest record in memory, so it
/// suits millions of small objects such as signatures looked up by their hash. It also implements the <see cref="System.Linq.ILookup{TKey, TElement}"/> of each
/// key's record index.
/// </summary>
/// <remarks>The storage, transactions and purge are described on <see cref="BSOBDictionaryBase{TValue, TIndexEntry}"/>.</remarks>
public class BSOBDictionary : BSOBDictionaryBase<byte[], long> {

	/// <summary>
	/// Opens the dictionary stored in the file <paramref name="fileDescriptor"/> names, whose list holds <paramref name="pageSize"/> records per page, and reads
	/// its records when <paramref name="accessMode"/> asks for it.
	/// </summary>
	/// <param name="keyChecksum">Checksum of a key that picks its group in the in-memory lookup, the MurmurHash3 of the key's bytes when null</param>
	public BSOBDictionary(
		Sphere10FrameworkFileDescriptor fileDescriptor,
		long pageSize = Sphere10FrameworkDefaults.BSOBPageSize,
		IItemChecksummer<byte[]> keyChecksum = null,
		FileAccessMode accessMode = FileAccessMode.Default
	) : base(fileDescriptor, pageSize, keyChecksum, accessMode) {
		// The records are read once the dictionary is complete
		if (accessMode.HasFlag(FileAccessMode.AutoLoad))
			Load();
	}

	/// <summary>Commits the dictionary, then replaces its file with one holding only the latest record of each key, which drops replaced and removed records.</summary>
	public void Purge() => Purge(static _ => true);

	/// <summary>The index entry is the record's index.</summary>
	protected override long GetRecordIndex(long indexEntry) => indexEntry;

	/// <summary>The index entry is the record's index.</summary>
	protected override long CreateIndexEntry(long recordIndex, byte[] storedValue) => recordIndex;

	/// <summary>A record stores the value itself, which must not be null, since a record without a value removes its key.</summary>
	protected override byte[] ToStoredValue(byte[] value) {
		// A null value would read back as a removal
		Guard.ArgumentNotNull(value, nameof(value));
		return value;
	}

	/// <summary>A record stores the value itself.</summary>
	protected override byte[] FromStoredValue(byte[] storedValue) => storedValue;

	/// <summary>Values are equal when their bytes are.</summary>
	protected override bool ValueEquals(byte[] x, byte[] y) => ByteArrayEqualityComparer.Instance.Equals(x, y);
}

/// <summary>
/// A transactional dictionary of binary keys and values in one file, whose every value carries a trait, such as the <see cref="DateTime"/> it was written at. Memory
/// keeps the hash of each key with the trait and index of its latest record, so <see cref="Purge(TTrait)"/> drops the keys whose trait comes before a given one
/// without reading their values.
/// </summary>
/// <remarks>
/// A record stores the trait's bytes, which have a constant size, before the value's. The storage, transactions and purge are described on
/// <see cref="BSOBDictionaryBase{TValue, TIndexEntry}"/>.
/// </remarks>
/// <typeparam name="TTrait">Type of trait every value carries, which purges compare</typeparam>
public class BSOBDictionary<TTrait> : BSOBDictionaryBase<(TTrait Trait, byte[] Value), (TTrait Trait, long Index)> where TTrait : IComparable<TTrait> {
	private readonly IItemSerializer<TTrait> _traitSerializer;
	private readonly int _traitSize;
	private readonly Endianness _endianness;

	/// <summary>
	/// Opens the dictionary stored in the file <paramref name="fileDescriptor"/> names, whose list holds <paramref name="pageSize"/> records per page, and reads
	/// its records when <paramref name="accessMode"/> asks for it.
	/// </summary>
	/// <param name="traitSerializer">Serializer of constant size for the traits, the default serializer of <typeparamref name="TTrait"/> when null</param>
	/// <param name="keyChecksum">Checksum of a key that picks its group in the in-memory lookup, the MurmurHash3 of the key's bytes when null</param>
	public BSOBDictionary(
		Sphere10FrameworkFileDescriptor fileDescriptor,
		IItemSerializer<TTrait> traitSerializer = null,
		long pageSize = Sphere10FrameworkDefaults.BSOBPageSize,
		IItemChecksummer<byte[]> keyChecksum = null,
		FileAccessMode accessMode = FileAccessMode.Default
	) : base(fileDescriptor, pageSize, keyChecksum, accessMode) {
		// A trait is read from the front of a stored value, so a serializer of variable size is refused, which closes the file the base opened
		_traitSerializer = traitSerializer ?? ItemSerializer<TTrait>.Default;
		if (!_traitSerializer.IsConstantSize) {
			base.Dispose();
			throw new ArgumentException("A trait is read from the front of a stored value, so its serializer has a constant size", nameof(traitSerializer));
		}
		_traitSize = checked((int)_traitSerializer.ConstantSize);
		_endianness = fileDescriptor.Endianness;

		// The records are read once the dictionary is complete
		if (accessMode.HasFlag(FileAccessMode.AutoLoad))
			Load();
	}

	/// <summary>Commits the dictionary, then replaces its file with one holding only the latest record of each key, which drops replaced and removed records.</summary>
	public void Purge() => Purge(static _ => true);

	/// <summary>
	/// Commits the dictionary, then replaces its file with one holding the latest record of each key whose trait is not before <paramref name="before"/>, which also
	/// drops replaced and removed records.
	/// </summary>
	public void Purge(TTrait before) => Purge(entry => entry.Trait.CompareTo(before) >= 0);

	/// <summary>The index entry holds the record's index beside its trait.</summary>
	protected override long GetRecordIndex((TTrait Trait, long Index) indexEntry) => indexEntry.Index;

	/// <summary>The index entry holds the trait at the front of the stored value beside the record's index.</summary>
	protected override (TTrait Trait, long Index) CreateIndexEntry(long recordIndex, byte[] storedValue)
		=> (_traitSerializer.DeserializeBytes(storedValue.AsSpan(0, _traitSize), _endianness), recordIndex);

	/// <summary>A record stores the trait's bytes before the value's, and the value must not be null.</summary>
	protected override byte[] ToStoredValue((TTrait Trait, byte[] Value) value) {
		// A null value has no bytes to store
		Guard.ArgumentNotNull(value.Value, nameof(value));
		return Tools.Array.Concat<byte>(_traitSerializer.SerializeToBytes(value.Trait, _endianness), value.Value);
	}

	/// <summary>The trait is read from the front of the stored value, and the value from the rest.</summary>
	protected override (TTrait Trait, byte[] Value) FromStoredValue(byte[] storedValue)
		=> (_traitSerializer.DeserializeBytes(storedValue.AsSpan(0, _traitSize), _endianness), storedValue[_traitSize..]);

	/// <summary>Values are equal when their traits and bytes are.</summary>
	protected override bool ValueEquals((TTrait Trait, byte[] Value) x, (TTrait Trait, byte[] Value) y)
		=> EqualityComparer<TTrait>.Default.Equals(x.Trait, y.Trait) && ByteArrayEqualityComparer.Instance.Equals(x.Value, y.Value);
}
