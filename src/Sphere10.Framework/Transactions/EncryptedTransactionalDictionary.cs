// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;

namespace Sphere10.Framework;

/// <summary>A <see cref="TransactionalDictionary{TKey, TValue}"/> whose file and uncommitted pages hold only ciphertext.</summary>
/// <remarks>
/// Keys and values are both encrypted in XTS mode, by an <see cref="EncryptedTransactionalStream"/> beneath the dictionary's clustered streams. The
/// file's plain header names its key, so a wrong key fails when the file loads. Nothing is authenticated: a changed
/// byte reads as garbage rather than failing.
/// </remarks>
/// <typeparam name="TKey">The type of key.</typeparam>
/// <typeparam name="TValue">The type of value.</typeparam>
public class EncryptedTransactionalDictionary<TKey, TValue> : TransactionalDictionary<TKey, TValue> {

	/// <summary>Opens or creates an encrypted dictionary file.</summary>
	/// <param name="fileDescriptor">The file, its pages and its clustered layout.</param>
	/// <param name="key">The key the file is encrypted with.</param>
	/// <param name="keySerializer">Writes and reads keys. The default serializer of the type when omitted.</param>
	/// <param name="valueSerializer">Writes and reads values, including null for a reference type. The default serializer of the type when omitted.</param>
	/// <param name="keyChecksum">Checksums keys, which keys of variable length need.</param>
	/// <param name="keyComparer">Compares keys.</param>
	/// <param name="valueComparer">Compares values.</param>
	/// <param name="reservedStreamCount">The clustered streams the dictionary reserves for its indexes.</param>
	/// <param name="recyclableIndexIndexName">The name of the index of recyclable records.</param>
	/// <param name="keyIndexName">The name of the key index.</param>
	/// <param name="accessMode">How the file is opened.</param>
	/// <param name="implementation">Whether keys are stored by constant length or with a checksum.</param>
	/// <exception cref="System.Security.Cryptography.CryptographicException">
	/// The collection loads here, as <see cref="FileAccessMode.AutoLoad"/> in <paramref name="accessMode"/> has it do, and the key does not
	/// open the file. The file is closed again.
	/// </exception>
	public EncryptedTransactionalDictionary(
		Sphere10FrameworkFileDescriptor fileDescriptor,
		StreamEncryptionKey key,
		IItemSerializer<TKey> keySerializer = null,
		IItemSerializer<TValue> valueSerializer = null,
		IItemChecksummer<TKey> keyChecksum = null,
		IEqualityComparer<TKey> keyComparer = null,
		IEqualityComparer<TValue> valueComparer = null,
		int reservedStreamCount = 2,
		string recyclableIndexIndexName = Sphere10FrameworkDefaults.DefaultReyclableIndexIndexName,
		string keyIndexName = null,
		FileAccessMode accessMode = FileAccessMode.Default,
		StreamMappedDictionaryImplementation implementation = StreamMappedDictionaryImplementation.Auto
	) : this(
		new EncryptedTransactionalStream(fileDescriptor, key, accessMode),
		fileDescriptor,
		keySerializer,
		valueSerializer,
		keyChecksum,
		keyComparer,
		valueComparer,
		reservedStreamCount,
		recyclableIndexIndexName,
		keyIndexName,
		accessMode,
		implementation
	) {
	}

	private EncryptedTransactionalDictionary(
		EncryptedTransactionalStream stream,
		Sphere10FrameworkFileDescriptor fileDescriptor,
		IItemSerializer<TKey> keySerializer,
		IItemSerializer<TValue> valueSerializer,
		IItemChecksummer<TKey> keyChecksum,
		IEqualityComparer<TKey> keyComparer,
		IEqualityComparer<TValue> valueComparer,
		int reservedStreamCount,
		string recyclableIndexIndexName,
		string keyIndexName,
		FileAccessMode accessMode,
		StreamMappedDictionaryImplementation implementation
	) : base(
		stream.CreateOrClose(() => StreamMappedFactory.CreateDictionary(
			stream,
			keySerializer,
			valueSerializer,
			keyChecksum,
			keyComparer,
			valueComparer,
			fileDescriptor.ClusterSize,
			fileDescriptor.ContainerPolicy,
			reservedStreamCount,
			recyclableIndexIndexName,
			keyIndexName,
			fileDescriptor.Endianness,
			accessMode.IsReadOnly(),
			false,
			implementation
		)),
		stream
	) {
		// The file closes with the dictionary, which loads only once it owns the file, so that a failed load closes the file too
		OwnsDictionary = true;
		InternalDictionary.ObjectStream.Streams.OwnsStream = true;
		if (accessMode.HasFlag(FileAccessMode.AutoLoad) && RequiresLoad) {
			try {
				Load();
			} catch {
				Tools.Exceptions.ExecuteIgnoringException(Dispose);
				throw;
			}
		}
	}

}
