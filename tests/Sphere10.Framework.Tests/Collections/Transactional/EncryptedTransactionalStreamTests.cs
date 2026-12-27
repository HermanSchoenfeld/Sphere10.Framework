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
using System.Threading.Tasks;
using NUnit.Framework;

namespace Sphere10.Framework.Tests;

/// <summary>Tests what an <see cref="EncryptedTransactionalStream"/> writes to its file and pages, and how it reopens.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
[Category("StorageIntegration")]
public class EncryptedTransactionalStreamTests {

	/// <summary>The uncommitted pages and committed file of an encrypted dictionary hold only ciphertext, where a plain one's hold the values.</summary>
	[Test]
	public void FileAndPagesHoldOnlyCiphertext([Values] bool encrypted) {
		// Small pages spill a hundred values to the pages folder before the commit
		var folder = Tools.FileSystem.GetTempEmptyDirectory(true);
		using var cleanup = Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectory(folder));
		var path = Path.Combine(folder, "data.db");
		var descriptor = Sphere10FrameworkFileDescriptor.From(path, folder, pageSize: 256, maxMemory: 512);
		var marker = Encoding.UTF8.GetBytes("plain marker");
		bool foundInPages;
		using (var dictionary = encrypted
			? new EncryptedTransactionalDictionary<int, string>(descriptor, StreamEncryptionKey.Generate(1))
			: new TransactionalDictionary<int, string>(descriptor)) {
			for (var i = 0; i < 100; i++)
				dictionary[i] = $"plain marker {i}";
			foundInPages = Directory.GetFiles(folder).Concat(Directory.GetDirectories(folder).SelectMany(Directory.GetFiles))
				.Any(file => file != path && ContainsMarker(file));
			dictionary.Commit();
			Assert.That(dictionary[42], Is.EqualTo("plain marker 42"));
		}

		// Only the plain dictionary's files show the values
		Assert.That(foundInPages || ContainsMarker(path), Is.EqualTo(!encrypted));

		// A file shows the values when it holds the marker's bytes
		bool ContainsMarker(string file) => File.ReadAllBytes(file).AsSpan().IndexOf(marker) >= 0;
	}

	/// <summary>
	/// Files under one key each draw their own random initialization vector and salt, from which each derives its own cipher key, so no two
	/// files share an XTS tweak under one cipher key and equal contents are stored differently.
	/// </summary>
	[Test]
	public void FilesUnderOneKeyHaveTheirOwnVectorAndSalt() {
		// Two dictionaries under one key, each in a folder of its own, commit the same value
		var folder = Tools.FileSystem.GetTempEmptyDirectory(true);
		using var cleanup = Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectory(folder));
		var key = StreamEncryptionKey.Generate(1);
		var paths = new[] { "first", "second" }.Select(name => Path.Combine(Directory.CreateDirectory(Path.Combine(folder, name)).FullName, "data.db")).ToArray();
		foreach (var path in paths) {
			using var dictionary = new EncryptedTransactionalDictionary<int, string>(Sphere10FrameworkFileDescriptor.From(path, Path.GetDirectoryName(path)), key);
			dictionary[1] = "one";
			dictionary.Commit();
		}

		// Their headers' initialization vectors and salts differ, and so do the ciphertexts after the headers
		var first = File.ReadAllBytes(paths[0]);
		var second = File.ReadAllBytes(paths[1]);
		Assert.That(first[16..32], Is.Not.EqualTo(second[16..32]), "Initialization vector");
		Assert.That(first[32..64], Is.Not.EqualTo(second[32..64]), "Salt");
		Assert.That(first[EncryptedStorageStream.HeaderLength..], Is.Not.EqualTo(second[EncryptedStorageStream.HeaderLength..]));
	}

	/// <summary>A wrong key fails when the file is opened, and the file is closed again.</summary>
	[Test]
	public void AWrongKeyFailsAndClosesTheFile() {
		// A value is committed under one key and the file opened with another
		var folder = Tools.FileSystem.GetTempEmptyDirectory(true);
		using var cleanup = Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectory(folder));
		var path = Path.Combine(folder, "data.db");
		var descriptor = Sphere10FrameworkFileDescriptor.From(path, folder);
		using (var dictionary = new EncryptedTransactionalDictionary<int, string>(descriptor, StreamEncryptionKey.Generate(1))) {
			dictionary[1] = "one";
			dictionary.Commit();
		}
		Assert.That(() => new EncryptedTransactionalDictionary<int, string>(descriptor, StreamEncryptionKey.Generate(1)), Throws.TypeOf<CryptographicException>());

		// Nothing holds the file
		using (File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) {
		}
	}

	/// <summary>A dictionary that cannot be built over the file, here one with keys of any length and no checksum, closes the file again.</summary>
	[Test]
	public void ADictionaryThatCannotBeBuiltClosesTheFile() {
		var folder = Tools.FileSystem.GetTempEmptyDirectory(true);
		using var cleanup = Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectory(folder));
		var path = Path.Combine(folder, "data.db");
		Assert.That(() => new EncryptedTransactionalDictionary<string, string>(Sphere10FrameworkFileDescriptor.From(path, folder), StreamEncryptionKey.Generate(1)),
			Throws.InvalidOperationException);
		using (File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) {
		}
	}

	/// <summary>
	/// Without AutoLoad the stream reads nothing until a loader, such as the clustered container above it, loads it. A new file holds no header
	/// before then, the bytes are refused, and another key fails at the load, after which disposal closes the file.
	/// </summary>
	[Test]
	public async Task WithoutAutoLoadTheHeaderIsReadWhenTheStreamLoads() {
		// A new file holds nothing until its stream loads and commits some bytes
		var folder = Tools.FileSystem.GetTempEmptyDirectory(true);
		using var cleanup = Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectory(folder));
		var path = Path.Combine(folder, "data.db");
		var descriptor = Sphere10FrameworkFileDescriptor.From(path, folder);
		var key = StreamEncryptionKey.Generate(1);
		var bytes = new Random(7).NextBytes(300);
		using (var stream = new EncryptedTransactionalStream(descriptor, key, FileAccessMode.OpenOrCreate)) {
			Assert.That(stream, Is.InstanceOf<ILoadable>().With.Property(nameof(ILoadable.RequiresLoad)).True);
			Assert.That(() => stream.Length, Throws.InvalidOperationException);
			Assert.That(File.Exists(path) ? new FileInfo(path).Length : 0, Is.Zero);
			((ILoadable)stream).Load();
			stream.Write(bytes);
			stream.Commit();
		}

		// Another key fails only at the load, and disposal closes the file
		using (var stream = new EncryptedTransactionalStream(descriptor, StreamEncryptionKey.Generate(1), FileAccessMode.OpenOrCreate))
			Assert.That(() => ((ILoadable)stream).Load(), Throws.TypeOf<CryptographicException>());
		using (File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) {
		}

		// The right key reads the bytes back once loaded, here asynchronously
		using var reopened = new EncryptedTransactionalStream(descriptor, key, FileAccessMode.OpenOrCreate);
		await ((ILoadable)reopened).LoadAsync();
		Assert.That(reopened.ToArray(), Is.EqualTo(bytes));
	}

	/// <summary>
	/// A collection whose file opens with its key but holds no collection fails to load and closes the file again, whether it loads as a
	/// dictionary or as a list.
	/// </summary>
	[Test]
	public void ACollectionThatFailsToLoadClosesTheFile([Values] bool dictionary) {
		// The file holds random bytes behind a valid header
		var folder = Tools.FileSystem.GetTempEmptyDirectory(true);
		using var cleanup = Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectory(folder));
		var path = Path.Combine(folder, "data.db");
		var descriptor = Sphere10FrameworkFileDescriptor.From(path, folder);
		var key = StreamEncryptionKey.Generate(1);
		using (var stream = new EncryptedTransactionalStream(descriptor, key)) {
			stream.Write(new Random(31).NextBytes(5000));
			stream.Commit();
		}

		// Loading it fails, and nothing holds the file afterwards
		Assert.That(() => dictionary
			? (IDisposable)new EncryptedTransactionalDictionary<int, string>(descriptor, key)
			: new EncryptedTransactionalList<string>(descriptor, key), Throws.Exception);
		using (File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) {
		}
	}

	/// <summary>
	/// A commit interrupted after its marker is finished when the file reopens, and one interrupted before it leaves pages that roll
	/// back to the old state.
	/// </summary>
	[Test]
	public void AnInterruptedCommitReopensToTheOldOrTheNewState([Values] bool commitMarked) {
		// An old state is committed
		var folder = Tools.FileSystem.GetTempEmptyDirectory(true);
		using var cleanup = Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectory(folder));
		var path = Path.Combine(folder, "data.db");
		var pages = Directory.CreateDirectory(Path.Combine(folder, "pages")).FullName;
		var copiedPages = Directory.CreateDirectory(Path.Combine(folder, "copied")).FullName;
		var key = StreamEncryptionKey.Generate(1);
		using (var dictionary = new EncryptedTransactionalDictionary<int, string>(Sphere10FrameworkFileDescriptor.From(path, pages), key)) {
			dictionary[1] = "old";
			dictionary.Commit();
		}

		// A new state reaches the pages, and the power fails before or after the commit marker is written
		using (var stream = new EncryptedTransactionalStream(Sphere10FrameworkFileDescriptor.From(path, pages), key)) {
			var dictionary = new TransactionalDictionary<int, string>(
				StreamMappedFactory.CreateDictionary<int, string>(stream, ItemSerializer<int>.Default, ItemSerializer<string>.Default, null, null, null),
				stream
			);
			dictionary.Load();
			dictionary[1] = "new";
			dictionary[2] = "added";
			stream.Flush();
			if (commitMarked)
				Tools.FileSystem.CreateBlankFile(TransactionalFileMappedBuffer.MarkerRepository.GenerateFileMarkerFileName(pages,
					TransactionalFileMappedBuffer.ComputeFileID(path), TransactionalFileMappedBuffer.FileMarkerType.Committing));
			Tools.FileSystem.CopyDirectory(pages, copiedPages);
			dictionary.Rollback();
		}

		// Reopening finishes a marked commit, and an unmarked one leaves its pages pending, so rolling back keeps only what was committed
		using var reopened = new EncryptedTransactionalDictionary<int, string>(Sphere10FrameworkFileDescriptor.From(path, copiedPages), key);
		reopened.Rollback();
		var expected = commitMarked ? new Dictionary<int, string> { [1] = "new", [2] = "added" } : new Dictionary<int, string> { [1] = "old" };
		Assert.That(reopened, Is.EquivalentTo(expected));
	}
}
