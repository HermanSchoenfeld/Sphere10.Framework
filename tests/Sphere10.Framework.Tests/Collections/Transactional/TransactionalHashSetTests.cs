// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;

namespace Sphere10.Framework.Tests;

[TestFixture]
[Category("StorageIntegration")]
public class TransactionalHashSetTests : SetTestsBase {
	private const int DefaultClusterDataSize = 32;

	/// <summary>Verifies that a disposed set has closed the file it opened, so that the file can be opened again with what was committed.</summary>
	[Test]
	public void DisposeClosesTheFile([Values] bool suppliedHasher) {
		// Commit one item and leave another uncommitted
		var folder = Tools.FileSystem.GetTempEmptyDirectory(true);
		using var cleanup = Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectory(folder));
		var path = Path.Combine(folder, "app.db");
		using (var set = OpenSet()) {
			set.Add("one");
			set.Commit();
			set.Add("two");
		}

		// Nothing else may hold the file for this to open
		using (File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) {
		}

		// The uncommitted item was rolled back
		using var reopened = OpenSet();
		Assert.That(reopened, Is.EquivalentTo(new[] { "one" }));

		TransactionalHashSet<string> OpenSet() {
			var descriptor = Sphere10FrameworkFileDescriptor.From(path, folder);
			var serializer = ItemSerializer<string>.Default;
			return suppliedHasher
				? new TransactionalHashSet<string>(descriptor, serializer, new ItemDigestor<string>(CHF.SHA2_256, serializer))
				: new TransactionalHashSet<string>(descriptor, serializer);
		}
	}

	protected override IDisposable CreateSet<TValue>(IEqualityComparer<TValue> comparer, out ISet<TValue> set) {

		var file = Tools.FileSystem.GenerateTempFilename();
		var dir = Tools.FileSystem.GetTempEmptyDirectory(true);
		
		var disposable1 = Tools.Scope.ExecuteOnDispose(() => Tools.Lambda.ActionIgnoringExceptions(() => File.Delete(file)));
		var disposable2 = Tools.Scope.ExecuteOnDispose(() => Tools.Lambda.ActionIgnoringExceptions(() => Tools.FileSystem.DeleteDirectory(dir)));

		var serializer = ItemSerializer<TValue>.Default;
		var hashset = new TransactionalHashSet<TValue>(Sphere10FrameworkFileDescriptor.From(file, dir), serializer, comparer: comparer);
		if (hashset.RequiresLoad)
			hashset.Load();
		set = hashset;
		return new Disposables(disposable1, disposable2, hashset);

	}
}


