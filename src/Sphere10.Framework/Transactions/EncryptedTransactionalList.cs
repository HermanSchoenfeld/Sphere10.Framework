// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;

namespace Sphere10.Framework;

/// <summary>A <see cref="TransactionalList{T}"/> whose file and uncommitted pages hold only ciphertext.</summary>
/// <remarks>
/// The items are encrypted in XTS mode by an <see cref="EncryptedTransactionalStream"/> beneath the list's clustered streams. The file's plain header
/// names its key, so a wrong key fails when the file loads. Nothing is authenticated: a changed byte reads as
/// garbage rather than failing.
/// </remarks>
/// <typeparam name="T">The type of item.</typeparam>
public class EncryptedTransactionalList<T> : TransactionalList<T> {

	/// <summary>Opens or creates an encrypted list file.</summary>
	/// <param name="fileDescriptor">The file, its pages and its clustered layout.</param>
	/// <param name="key">The key the file is encrypted with.</param>
	/// <param name="serializer">Writes and reads items. The default serializer of the type when omitted.</param>
	/// <param name="comparer">Compares items.</param>
	/// <param name="itemChecksummer">Checksums items for the optional checksum index.</param>
	/// <param name="reservedStreams">The clustered streams the list reserves.</param>
	/// <param name="optionalItemChecksumIndexName">The name of the checksum index, or null for none.</param>
	/// <param name="accessMode">How the file is opened. A list on a file opened for reading refuses every change.</param>
	/// <exception cref="System.Security.Cryptography.CryptographicException">
	/// The collection loads here, as <see cref="FileAccessMode.AutoLoad"/> in <paramref name="accessMode"/> has it do, and the key does not
	/// open the file. The file is closed again.
	/// </exception>
	public EncryptedTransactionalList(
		Sphere10FrameworkFileDescriptor fileDescriptor,
		StreamEncryptionKey key,
		IItemSerializer<T> serializer = null,
		IEqualityComparer<T> comparer = null,
		IItemChecksummer<T> itemChecksummer = null,
		long reservedStreams = 0,
		string optionalItemChecksumIndexName = null,
		FileAccessMode accessMode = FileAccessMode.Default
	) : this(new EncryptedTransactionalStream(fileDescriptor, key, accessMode), fileDescriptor, serializer, comparer, itemChecksummer, reservedStreams,
		optionalItemChecksumIndexName, accessMode) {
	}

	private EncryptedTransactionalList(
		EncryptedTransactionalStream stream,
		Sphere10FrameworkFileDescriptor fileDescriptor,
		IItemSerializer<T> serializer,
		IEqualityComparer<T> comparer,
		IItemChecksummer<T> itemChecksummer,
		long reservedStreams,
		string optionalItemChecksumIndexName,
		FileAccessMode accessMode
	) : base(
		stream.CreateOrClose(() => StreamMappedFactory.CreateList(
			new ClusteredStreams(stream, fileDescriptor.ClusterSize, fileDescriptor.ContainerPolicy, reservedStreams, fileDescriptor.Endianness) { OwnsStream = true },
			serializer,
			comparer,
			itemChecksummer,
			optionalItemChecksumIndexName,
			false
		)),
		stream
	) {
		// The file closes with the list, and a file opened for reading refuses every change. The list loads only once it owns the file,
		// so that a failed load closes the file too
		OwnsList = true;
		InternalCollection.ObjectStream.OwnsStreams = true;
		((StreamMappedList<T>)InternalCollection).ReadOnly = accessMode.IsReadOnly();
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
