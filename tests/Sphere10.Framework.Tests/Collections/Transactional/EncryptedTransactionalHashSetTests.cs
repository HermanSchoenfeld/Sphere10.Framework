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

/// <summary>Runs the set suite over an <see cref="EncryptedTransactionalHashSet{TItem}"/>, and checks that it reopens with its key.</summary>
[TestFixture]
[Category("StorageIntegration")]
public class EncryptedTransactionalHashSetTests : SetTestsBase {

	/// <summary>A set reopens with what was committed, whether its items are hashed by a named function or a supplied hasher.</summary>
	[Test]
	public void ReopensWithWhatWasCommitted([Values] bool suppliedHasher) {
		// One item is committed and another left uncommitted
		var folder = Tools.FileSystem.GetTempEmptyDirectory(true);
		using var cleanup = Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectory(folder));
		var path = Path.Combine(folder, "app.db");
		var key = StreamEncryptionKey.Generate(1);
		using (var set = OpenSet()) {
			set.Add("one");
			set.Commit();
			set.Add("two");
		}

		// Nothing else holds the file, and the uncommitted item was rolled back
		using (File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) {
		}
		using var reopened = OpenSet();
		Assert.That(reopened, Is.EquivalentTo(new[] { "one" }));

		// Each opening reads the file with the same key
		EncryptedTransactionalHashSet<string> OpenSet() {
			var descriptor = Sphere10FrameworkFileDescriptor.From(path, folder);
			var serializer = ItemSerializer<string>.Default;
			return suppliedHasher
				? new EncryptedTransactionalHashSet<string>(descriptor, key, serializer, new ItemDigestor<string>(CHF.SHA2_256, serializer))
				: new EncryptedTransactionalHashSet<string>(descriptor, key, serializer);
		}
	}

	/// <inheritdoc />
	protected override IDisposable CreateSet<TValue>(IEqualityComparer<TValue> comparer, out ISet<TValue> set) {
		// Each set has its own file, pages folder and key
		var file = Tools.FileSystem.GenerateTempFilename();
		var folder = Tools.FileSystem.GetTempEmptyDirectory(true);
		var fileCleanup = Tools.Scope.ExecuteOnDispose(() => Tools.Lambda.ActionIgnoringExceptions(() => File.Delete(file)));
		var folderCleanup = Tools.Scope.ExecuteOnDispose(() => Tools.Lambda.ActionIgnoringExceptions(() => Tools.FileSystem.DeleteDirectory(folder)));
		var hashSet = new EncryptedTransactionalHashSet<TValue>(
			Sphere10FrameworkFileDescriptor.From(file, folder),
			StreamEncryptionKey.Generate(1),
			ItemSerializer<TValue>.Default,
			comparer: comparer
		);
		if (hashSet.RequiresLoad)
			hashSet.Load();
		set = hashSet;
		return new Disposables(fileCleanup, folderCleanup, hashSet);
	}
}
