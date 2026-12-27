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
using System.Security.Cryptography;
using System.Text;
using NUnit.Framework;

namespace Sphere10.Framework.Tests.ObjectSpaces;

/// <summary>What <see cref="ObjectSpaceBuilder.WithEncryption"/> stores, and which keys open it. The test traits run the rest of the suite encrypted.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
[Category("StorageIntegration")]
public class EncryptedObjectSpaceTests {

	/// <summary>The uncommitted pages and committed file of an encrypted space hold only ciphertext, where a plain space's hold the names it saved.</summary>
	[Test]
	public void FileAndPagesHoldOnlyCiphertext([Values] bool encrypted) {
		// Accounts with a recognisable name reach the pages, which a small memory budget writes out before the commit
		var folder = Tools.FileSystem.GetTempEmptyDirectory(true);
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		var path = Path.Combine(folder, "app.db");
		var marker = Encoding.UTF8.GetBytes("PLAINTEXT-MARKER");
		bool foundInPages;
		using (var space = (FileObjectSpace)CreateBuilder(path, encrypted ? TestsHelper.EncryptionKey : null).WithPageSize(256).WithMaxMemory(512).Build()) {
			for (var i = 0; i < 20; i++) {
				var account = TestsHelper.CreateAccount(new Random(i));
				account.Name = $"PLAINTEXT-MARKER {i}";
				space.Save(account);
			}
			space.Flush();
			foundInPages = PageFiles(folder, path).Any(ContainsMarker);
			space.Commit();
		}

		// The committed file shows the names only when it is plain
		Assert.That(foundInPages || ContainsMarker(path), Is.EqualTo(!encrypted));

		// A file shows the names when it holds the marker's bytes
		bool ContainsMarker(string file) => File.ReadAllBytes(file).AsSpan().IndexOf(marker) >= 0;
	}

	/// <summary>An encrypted space reopens with its key and holds what was committed, and not what was rolled back.</summary>
	[Test]
	public void ReopensWithItsKey([Values] bool password) {
		// One account is committed and a second rolled back
		var folder = Tools.FileSystem.GetTempEmptyDirectory(true);
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		var path = Path.Combine(folder, "app.db");
		var key = password ? StreamEncryptionKey.FromPassword(1, "correct horse", 1000) : StreamEncryptionKey.Generate(1);
		var committed = TestsHelper.CreateAccount(new Random(1));
		using (var space = (FileObjectSpace)CreateBuilder(path, key).Build()) {
			space.Save(committed);
			space.Commit();
			space.Save(TestsHelper.CreateAccount(new Random(2)));
			space.Rollback();
		}

		// The same key reads back the committed account alone
		using var reopened = CreateBuilder(path, key).Build();
		Assert.That(reopened.Count<Account>(), Is.EqualTo(1));
		Assert.That(reopened.Get<Account>(0), Is.EqualTo(committed).Using(TestsHelper.CreateAccountComparer()));
	}

	/// <summary>Another key fails while the space is built and leaves the file closed, so the right key still opens it.</summary>
	[Test]
	public void AWrongKeyFailsAndClosesTheFile() {
		// An encrypted space with one account
		var folder = Tools.FileSystem.GetTempEmptyDirectory(true);
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		var path = Path.Combine(folder, "app.db");
		using (var space = (FileObjectSpace)CreateBuilder(path, TestsHelper.EncryptionKey).Build()) {
			space.Save(TestsHelper.CreateAccount());
			space.Commit();
		}

		// Another key of the same number fails, and the file opens exclusively afterwards
		Assert.That(() => CreateBuilder(path, StreamEncryptionKey.Generate(1)).Build(), Throws.TypeOf<CryptographicException>());
		using (File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) {
		}

		// The right key still reads the account
		using var reopened = CreateBuilder(path, TestsHelper.EncryptionKey).Build();
		Assert.That(reopened.Count<Account>(), Is.EqualTo(1));
	}

	/// <summary>
	/// Without AutoLoad an encrypted space reads nothing until it loads, as a plain space does. A new file gets its header at the load, and
	/// another key builds a space whose load fails and whose disposal closes the file.
	/// </summary>
	[Test]
	public void WithoutAutoLoadTheFileIsReadWhenTheSpaceLoads() {
		// A new file holds nothing until its space loads and commits an account
		var folder = Tools.FileSystem.GetTempEmptyDirectory(true);
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		var path = Path.Combine(folder, "app.db");
		using (var space = (FileObjectSpace)CreateBuilder(path, TestsHelper.EncryptionKey, false).Build()) {
			Assert.That(space.RequiresLoad, Is.True);
			Assert.That(File.Exists(path) ? new FileInfo(path).Length : 0, Is.Zero);
			space.Load();
			space.Save(TestsHelper.CreateAccount());
			space.Commit();
		}

		// Another key builds a space, and only its load fails
		using (var space = CreateBuilder(path, StreamEncryptionKey.Generate(1), false).Build())
			Assert.That(() => space.Load(), Throws.TypeOf<CryptographicException>());

		// Disposal closed the file, and the right key reads the account once its space loads
		using (File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) {
		}
		using var reopened = CreateBuilder(path, TestsHelper.EncryptionKey, false).Build();
		reopened.Load();
		Assert.That(reopened.Count<Account>(), Is.EqualTo(1));
	}

	/// <summary>A plain space does not open with a key, and an encrypted space does not open without one, and both files stay closed.</summary>
	[Test]
	public void PlainAndEncryptedFilesDoNotOpenAsEachOther([Values] bool encrypted) {
		// A space of one kind with one account
		var folder = Tools.FileSystem.GetTempEmptyDirectory(true);
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		var path = Path.Combine(folder, "app.db");
		using (var space = (FileObjectSpace)CreateBuilder(path, encrypted ? TestsHelper.EncryptionKey : null).Build()) {
			space.Save(TestsHelper.CreateAccount());
			space.Commit();
		}

		// The other kind refuses it and closes the file
		Assert.That(() => CreateBuilder(path, encrypted ? null : TestsHelper.EncryptionKey).Build(), Throws.Exception);
		using (File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) {
		}
	}

	/// <summary>A memory space has no file to encrypt, so a key with memory storage is refused rather than ignored.</summary>
	[Test]
	public void AMemorySpaceRefusesAKey()
		=> Assert.That(() => new ObjectSpaceBuilder().UseMemoryStream().WithEncryption(TestsHelper.EncryptionKey).AddDimension<Account>().Done().Build(),
			Throws.TypeOf<NotSupportedException>());

	/// <summary>The files of the space's folder other than its committed file, which hold its uncommitted pages and markers.</summary>
	private static IEnumerable<string> PageFiles(string folder, string path)
		=> Directory.GetFiles(folder).Concat(Directory.GetDirectories(folder).SelectMany(Directory.GetFiles)).Where(file => file != path);

	/// <summary>
	/// A builder of a file space with the dimensions of <see cref="TestsHelper.CreateObjectSpace"/>, encrypted when a key is given, which
	/// loads the space as it builds it unless <paramref name="autoLoad"/> is false.
	/// </summary>
	private static ObjectSpaceBuilder CreateBuilder(string path, StreamEncryptionKey key, bool autoLoad = true) {
		// The pages go beside the file, so the test can scan them
		var builder = new ObjectSpaceBuilder().UseFile(path).KeepUncommittedPagesAt(Path.GetDirectoryName(path));
		if (autoLoad)
			builder.AutoLoad();
		builder
			.AddDimension<Account>(true)
				.WithUniqueIndexOn(x => x.Name)
				.WithUniqueIndexOn(x => x.UniqueNumber)
				.WithChangeTrackingVia(x => x.Dirty)
				.UsingEqualityComparer(TestsHelper.CreateAccountComparer())
				.Done()
			.AddDimension<Identity>(true)
				.WithUniqueIndexOn(x => x.Key)
				.WithChangeTrackingVia(x => x.Dirty)
				.UsingEqualityComparer(TestsHelper.CreateIdentityComparer())
				.Done();
		if (key is not null)
			builder.WithEncryption(key);
		return builder;
	}
}
