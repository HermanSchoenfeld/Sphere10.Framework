// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;

namespace Sphere10.Framework;

/// <summary>A <see cref="TransactionalHashSet{TItem}"/> whose file and uncommitted pages hold only ciphertext.</summary>
/// <remarks>
/// The set is an <see cref="EncryptedTransactionalDictionary{TKey, TValue}"/> from item digests to items, so the digests are encrypted
/// with the items. The file's plain header names its key, so a wrong key fails when the file loads.
/// </remarks>
/// <typeparam name="TItem">The type of item.</typeparam>
public class EncryptedTransactionalHashSet<TItem> : TransactionalHashSet<TItem> {

	/// <summary>Opens or creates an encrypted set file whose items are hashed by a named function.</summary>
	/// <param name="fileDescriptor">The file, its pages and its clustered layout.</param>
	/// <param name="key">The key the file is encrypted with.</param>
	/// <param name="serializer">Writes and reads items.</param>
	/// <param name="chf">The function items are hashed with.</param>
	/// <param name="keyChecksum">Checksums item digests.</param>
	/// <param name="comparer">Compares items.</param>
	/// <param name="reservedStreamCount">The clustered streams the set reserves for its indexes.</param>
	/// <param name="recyclableIndexIndexName">The name of the index of recyclable records.</param>
	/// <param name="keyChecksumIndexName">The name of the digest index.</param>
	/// <param name="accessMode">How the file is opened.</param>
	/// <exception cref="System.Security.Cryptography.CryptographicException">
	/// The collection loads here, as <see cref="FileAccessMode.AutoLoad"/> in <paramref name="accessMode"/> has it do, and the key does not
	/// open the file. The file is closed again.
	/// </exception>
	public EncryptedTransactionalHashSet(
		Sphere10FrameworkFileDescriptor fileDescriptor,
		StreamEncryptionKey key,
		IItemSerializer<TItem> serializer,
		CHF chf = CHF.SHA2_256,
		IItemChecksummer<byte[]> keyChecksum = null,
		IEqualityComparer<TItem> comparer = null,
		int reservedStreamCount = 2,
		string recyclableIndexIndexName = Sphere10FrameworkDefaults.DefaultReyclableIndexIndexName,
		string keyChecksumIndexName = Sphere10FrameworkDefaults.DefaultKeyChecksumIndexName,
		FileAccessMode accessMode = FileAccessMode.Default
	) : this(
		fileDescriptor,
		key,
		serializer,
		new ItemDigestor<TItem>(chf, serializer),
		keyChecksum,
		comparer,
		reservedStreamCount,
		recyclableIndexIndexName,
		keyChecksumIndexName,
		accessMode
	) {
	}

	/// <summary>Opens or creates an encrypted set file whose items are hashed by a supplied hasher.</summary>
	/// <param name="fileDescriptor">The file, its pages and its clustered layout.</param>
	/// <param name="key">The key the file is encrypted with.</param>
	/// <param name="serializer">Writes and reads items.</param>
	/// <param name="hasher">Hashes items.</param>
	/// <param name="keyChecksum">Checksums item digests.</param>
	/// <param name="comparer">Compares items.</param>
	/// <param name="reservedStreamCount">The clustered streams the set reserves for its indexes.</param>
	/// <param name="recyclableIndexIndexName">The name of the index of recyclable records.</param>
	/// <param name="keyChecksumIndexName">The name of the digest index.</param>
	/// <param name="accessMode">How the file is opened.</param>
	/// <exception cref="System.Security.Cryptography.CryptographicException">
	/// The collection loads here, as <see cref="FileAccessMode.AutoLoad"/> in <paramref name="accessMode"/> has it do, and the key does not
	/// open the file. The file is closed again.
	/// </exception>
	public EncryptedTransactionalHashSet(
		Sphere10FrameworkFileDescriptor fileDescriptor,
		StreamEncryptionKey key,
		IItemSerializer<TItem> serializer,
		IItemHasher<TItem> hasher,
		IItemChecksummer<byte[]> keyChecksum = null,
		IEqualityComparer<TItem> comparer = null,
		int reservedStreamCount = 2,
		string recyclableIndexIndexName = Sphere10FrameworkDefaults.DefaultReyclableIndexIndexName,
		string keyChecksumIndexName = Sphere10FrameworkDefaults.DefaultKeyChecksumIndexName,
		FileAccessMode accessMode = FileAccessMode.Default
	) : base(
		new EncryptedTransactionalDictionary<byte[], TItem>(
			fileDescriptor,
			key,
			new ConstantSizeByteArraySerializer(hasher.DigestLength),
			serializer,
			keyChecksum ?? new HashChecksummer(),
			ByteArrayEqualityComparer.Instance,
			comparer,
			reservedStreamCount,
			recyclableIndexIndexName,
			keyChecksumIndexName,
			accessMode,
			StreamMappedDictionaryImplementation.ConstantLengthKeyBased
		),
		comparer,
		hasher
	) {
	}

}
