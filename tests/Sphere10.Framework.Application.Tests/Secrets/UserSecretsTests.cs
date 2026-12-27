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

namespace Sphere10.Framework.Application.Tests;

/// <summary>
/// What <see cref="UserSettingsSecrets"/> stores and shares. A new instance over the same folder stands for another process, because
/// every operation opens and closes the file under its lock.
/// </summary>
[TestFixture, Parallelizable(ParallelScope.Children)]
public class UserSecretsTests {

	/// <summary>A stored secret reads back, is listed and found, and is gone once removed.</summary>
	[Test]
	public void SecretsAreStoredListedAndRemoved() {
		// Two secrets are stored and one replaced
		using var folder = new TestFolder();
		var secrets = folder.CreateSecrets();
		secrets.Set("notion_api_key", "first");
		secrets.Set("notion_token_v2", "token");
		secrets.Set("notion_api_key", "second");

		// Both are there, with the replaced value
		Assert.That(secrets.Get("notion_api_key"), Is.EqualTo("second"));
		Assert.That(secrets.TryGet("notion_token_v2", out var token), Is.True);
		Assert.That(token, Is.EqualTo("token"));
		Assert.That(secrets.Names, Is.EquivalentTo(new[] { "notion_api_key", "notion_token_v2" }));
		Assert.That(secrets.Contains("notion_api_key"), Is.True);

		// One removed is gone, and removing it again finds nothing
		Assert.That(secrets.Remove("notion_api_key"), Is.True);
		Assert.That(secrets.Remove("notion_api_key"), Is.False);
		Assert.That(secrets.Contains("notion_api_key"), Is.False);
		Assert.That(secrets.TryGet("notion_api_key", out var removed), Is.False);
		Assert.That(removed, Is.Null);
		Assert.That(() => secrets.Get("notion_api_key"), Throws.TypeOf<KeyNotFoundException>());
		Assert.That(secrets.Names, Is.EqualTo(new[] { "notion_token_v2" }));
	}

	/// <summary>Names are case-sensitive, and an empty value is a value.</summary>
	[Test]
	public void NamesAreCaseSensitiveAndEmptyValuesAreKept() {
		using var folder = new TestFolder();
		var secrets = folder.CreateSecrets();
		secrets.Set("Key", "upper");
		secrets.Set("key", string.Empty);
		Assert.That(secrets.Get("Key"), Is.EqualTo("upper"));
		Assert.That(secrets.TryGet("key", out var empty), Is.True);
		Assert.That(empty, Is.Empty);
	}

	/// <summary>Another instance over the folder, as another process would, reads what the first stored and stores what the first then reads.</summary>
	[Test]
	public void AnotherInstanceSharesTheSecrets() {
		using var folder = new TestFolder();
		var first = folder.CreateSecrets();
		first.Set("shared", "from the first");
		var second = folder.CreateSecrets();
		Assert.That(second.Get("shared"), Is.EqualTo("from the first"));
		second.Set("shared", "from the second");
		Assert.That(first.Get("shared"), Is.EqualTo("from the second"));
	}

	/// <summary>Reading, listing and removing with no file create neither the file nor a key.</summary>
	[Test]
	public void ReadingWithoutAFileCreatesNothing() {
		using var folder = new TestFolder();
		var secrets = folder.CreateSecrets();
		Assert.That(secrets.TryGet("missing", out _), Is.False);
		Assert.That(secrets.Contains("missing"), Is.False);
		Assert.That(secrets.Names, Is.Empty);
		Assert.That(secrets.Remove("missing"), Is.False);
		Assert.That(Directory.EnumerateFileSystemEntries(folder.Path), Is.Empty);
	}

	/// <summary>No file in the folder, the uncommitted pages included, holds a stored name or value, where the key record holds the key.</summary>
	[Test]
	public void NoFileHoldsANameOrValue() {
		// A recognisable name and value are stored
		using var folder = new TestFolder();
		folder.CreateSecrets().Set("PLAINTEXT-NAME", "PLAINTEXT-VALUE");

		// Neither appears in any file, in UTF-8 or UTF-16
		var files = Directory.GetFiles(folder.Path, "*", SearchOption.AllDirectories);
		Assert.That(files, Has.Some.EndsWith(UserSecretsBase.FileName));
		foreach (var text in new[] { "PLAINTEXT-NAME", "PLAINTEXT-VALUE" })
			foreach (var encoding in new[] { Encoding.UTF8, Encoding.Unicode })
				Assert.That(files.Where(file => File.ReadAllBytes(file).AsSpan().IndexOf(encoding.GetBytes(text)) >= 0), Is.Empty, $"{text} in {encoding.WebName}");
	}

	/// <summary>
	/// A file whose key record is lost does not open with the new key: the error names the record, the file stays closed and
	/// deleting the file lets the secrets start again.
	/// </summary>
	[Test]
	public void AFileWhoseKeyIsLostFailsWithGuidance() {
		// The key record of a stored secret is deleted
		using var folder = new TestFolder();
		folder.CreateSecrets().Set("name", "value");
		File.Delete(Path.Combine(folder.Path, $"{nameof(UserSecretsKey)}.setting"));

		// A new key does not open the file, and the file can be deleted afterwards
		var secrets = folder.CreateSecrets();
		Assert.That(() => secrets.Get("name"), Throws.TypeOf<CryptographicException>().With.Message.Contains(nameof(UserSecretsKey)));
		File.Delete(Path.Combine(folder.Path, UserSecretsBase.FileName));

		// The secrets start again under the new key
		secrets.Set("name", "again");
		Assert.That(folder.CreateSecrets().Get("name"), Is.EqualTo("again"));
	}

	/// <summary>
	/// A file whose key record is lost gets no new key, from a read or a write, because a new key never opens it: no record is written and the
	/// file is left as it was.
	/// </summary>
	[Test]
	public void AFileWhoseKeyIsLostGetsNoNewKey() {
		// The key record of a stored secret is deleted
		using var folder = new TestFolder();
		folder.CreateSecrets().Set("name", "value");
		var record = Path.Combine(folder.Path, $"{nameof(UserSecretsKey)}.setting");
		var file = Path.Combine(folder.Path, UserSecretsBase.FileName);
		var stored = File.ReadAllBytes(file);
		File.Delete(record);

		// Reading and writing both fail with the guidance and leave no record behind
		var secrets = folder.CreateSecrets();
		Assert.That(() => secrets.Get("name"), Throws.TypeOf<CryptographicException>().With.Message.Contains(nameof(UserSecretsKey)));
		Assert.That(() => secrets.Names, Throws.TypeOf<CryptographicException>());
		Assert.That(() => secrets.Set("name", "other"), Throws.TypeOf<CryptographicException>());
		Assert.That(File.Exists(record), Is.False);
		Assert.That(File.ReadAllBytes(file), Is.EqualTo(stored));
	}

	/// <summary>A key that failed to open the file is read again by the next operation, so restoring its record mends the same instance.</summary>
	[Test]
	public void ARestoredKeyRecordIsReadAgain() {
		// The key record of a stored secret is moved aside, so the next operation finds no key that opens the file
		using var folder = new TestFolder();
		folder.CreateSecrets().Set("name", "value");
		var record = Path.Combine(folder.Path, $"{nameof(UserSecretsKey)}.setting");
		File.Move(record, record + ".aside");
		var secrets = folder.CreateSecrets();
		Assert.That(() => secrets.Get("name"), Throws.TypeOf<CryptographicException>());

		// Once the record is restored, the same instance opens the file
		File.Move(record + ".aside", record, true);
		Assert.That(secrets.Get("name"), Is.EqualTo("value"));
	}

	/// <summary>Instances writing at the same time, as processes would, take turns under the lock, and every write lands.</summary>
	[Test]
	public void SimultaneousWritersAllLand() {
		using var folder = new TestFolder();
		Parallel.For(0, 16, i => folder.CreateSecrets().Set($"name {i}", $"value {i}"));
		var secrets = folder.CreateSecrets();
		Assert.That(secrets.Names, Has.Count.EqualTo(16));
		Assert.That(Enumerable.Range(0, 16).Select(i => secrets.Get($"name {i}")), Is.EqualTo(Enumerable.Range(0, 16).Select(i => $"value {i}")));
	}

	/// <summary>The secrets look through the settings cache to the folder beneath it, and refuse a provider with no folder.</summary>
	[Test]
	public void OnlyAProviderWithAFolderIsAccepted() {
		using var folder = new TestFolder();
		var secrets = new UserSettingsSecrets(new CachedSettingsProvider(new PlainProvider(folder.Path)));
		Assert.That(secrets.FilePath, Is.EqualTo(Path.Combine(Path.GetFullPath(folder.Path), UserSecretsBase.FileName)));
		Assert.That(() => new UserSettingsSecrets(new ProhibitedSettingsProvider()), Throws.TypeOf<NotSupportedException>());
	}

	/// <summary>On macOS and Linux the file, its lock and its key record are readable and writable by their owner alone.</summary>
	[Test]
	[Platform(Exclude = "Win")]
	public void FilesAreTheOwnersAlone() {
		using var folder = new TestFolder();
		folder.CreateSecrets().Set("name", "value");
		foreach (var file in new[] { UserSecretsBase.FileName, UserSecretsBase.LockFileName, $"{nameof(UserSecretsKey)}.setting" })
			Assert.That(File.GetUnixFileMode(Path.Combine(folder.Path, file)), Is.EqualTo(UnixFileMode.UserRead | UnixFileMode.UserWrite), file);
	}

	/// <summary>A settings provider that keeps the key record readable, so the tests need no application secret.</summary>
	internal sealed class PlainProvider(string directory) : DirectoryFileSettingsProvider(directory) {
		public override bool EncryptSettings => false;
	}

	/// <summary>An empty temporary folder, deleted with this object, whose secrets keep their key record in plain text.</summary>
	internal sealed class TestFolder : IDisposable {
		public string Path { get; } = Tools.FileSystem.GetTempEmptyDirectory(true);

		public UserSettingsSecrets CreateSecrets() => new(new PlainProvider(Path));

		public void Dispose() => Tools.FileSystem.DeleteDirectory(Path);
	}
}
