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
using NUnit.Framework;

namespace Sphere10.Framework.Tests;

/// <summary>Runs the transactional dictionary suite over an <see cref="EncryptedTransactionalDictionary{TKey, TValue}"/>.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
[Category("StorageIntegration")]
public sealed class EncryptedTransactionalDictionaryTests : TransactionalDictionaryTestsBase {
	// The key of every dictionary that a reopen test opens, so that each opening of its file reads it
	private static readonly StreamEncryptionKey _reopenKey = StreamEncryptionKey.Generate(1);

	/// <inheritdoc />
	protected override IDisposable Create<TKey, TValue>(
		IItemSerializer<TKey> keySerializer,
		IItemSerializer<TValue> valueSerializer,
		IEqualityComparer<TKey> keyComparer,
		IEqualityComparer<TValue> valueComparer,
		ClusteredStreamsPolicy policy,
		out ITransactionalDictionary<TKey, TValue> clustered,
		out string file
	) {
		// Each dictionary has its own file, pages folder and key
		file = Tools.FileSystem.GenerateTempFilename();
		var folder = Tools.FileSystem.GetTempEmptyDirectory(true);
		var path = file;
		var fileCleanup = Tools.Scope.ExecuteOnDispose(() => Tools.Lambda.ActionIgnoringExceptions(() => File.Delete(path)));
		var folderCleanup = Tools.Scope.ExecuteOnDispose(() => Tools.Lambda.ActionIgnoringExceptions(() => Tools.FileSystem.DeleteDirectory(folder)));
		clustered = new EncryptedTransactionalDictionary<TKey, TValue>(
			Sphere10FrameworkFileDescriptor.From(file, folder, containerPolicy: policy),
			StreamEncryptionKey.Generate(1),
			keySerializer,
			valueSerializer,
			new ItemDigestor<TKey>(CHF.Blake2b_128, keySerializer, Endianness.LittleEndian),
			keyComparer,
			valueComparer,
			implementation: StreamMappedDictionaryImplementation.KeyValueListBased,
			accessMode: FileAccessMode.OpenOrCreate
		);
		return new Disposables(fileCleanup, folderCleanup, clustered);
	}

	/// <inheritdoc />
	protected override TransactionalDictionary<int, int> Open(string file, string folder, ClusteredStreamsPolicy policy)
		=> new EncryptedTransactionalDictionary<int, int>(
			Sphere10FrameworkFileDescriptor.From(file, folder, containerPolicy: policy),
			_reopenKey,
			new PrimitiveSerializer<int>(),
			new PrimitiveSerializer<int>(),
			new ItemDigestor<int>(CHF.Blake2b_128, new PrimitiveSerializer<int>(), Endianness.LittleEndian),
			EqualityComparer<int>.Default,
			EqualityComparer<int>.Default,
			implementation: StreamMappedDictionaryImplementation.KeyValueListBased
		);

}
