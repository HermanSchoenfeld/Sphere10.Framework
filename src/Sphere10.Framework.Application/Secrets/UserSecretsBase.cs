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

namespace Sphere10.Framework.Application;

/// <summary>
/// Keeps user secrets in an <see cref="EncryptedTransactionalDictionary{TKey,TValue}"/> file, where names and values are both
/// encrypted. A subclass says where the file is (<see cref="ResolveFilePath"/>) and where its key is kept (<see cref="LoadOrCreateKey"/>).
/// </summary>
/// <remarks>
/// Each operation takes the exclusive <see cref="LockFileName"/> lock beside the file, opens the file, commits a change or rolls back,
/// and closes the file again, so that processes and containers sharing the folder see each other's changes and never write at once.
/// A missing file reads as empty, and only <see cref="Set"/> creates it and its key. On macOS and Linux the file, its lock and its key
/// record are readable and writable by their owner alone. The encryption protects the file when it is copied, backed up or committed
/// on its own: whoever holds the program and the whole folder, key record included, can still read it.
/// </remarks>
public abstract class UserSecretsBase : IUserSecrets {
	/// <summary>The name of the secrets file.</summary>
	public const string FileName = "user_secrets.dat";

	/// <summary>The name of the lock file beside the secrets file.</summary>
	public const string LockFileName = "user_secrets.lock";

	/// <summary>How long an operation waits for another process to release the lock, unless <see cref="LockTimeout"/> says otherwise.</summary>
	public static readonly TimeSpan DefaultLockTimeout = TimeSpan.FromSeconds(30);

	private readonly SynchronizedLazyLoad<string> _filePath;

	// The key, once read. Operations read and write it under the file's lock, and the wrapper keeps it visible to every thread
	private readonly Synchronized<StreamEncryptionKey> _key = new(null);

	/// <summary>Resolves the file's path at the first operation.</summary>
	protected UserSecretsBase() => _filePath = Tools.Values.Future.SynchronizedLazyLoad(ResolveFilePath);

	/// <summary>The full path of the secrets file.</summary>
	public string FilePath => _filePath.Value;

	/// <summary>How long an operation waits for another process to release the lock before it throws <see cref="TimeoutException"/>.</summary>
	public TimeSpan LockTimeout { get; set; } = DefaultLockTimeout;

	/// <inheritdoc />
	public IReadOnlyCollection<string> Names => Execute(static dictionary => dictionary.Keys.ToArray(), Array.Empty<string>(), false, false);

	/// <inheritdoc />
	public bool TryGet(string name, out string value) {
		Guard.ArgumentNotNullOrEmpty(name, nameof(name));
		value = Execute(dictionary => dictionary.TryGetValue(name, out var stored) ? stored : null, null, false, false);
		return value is not null;
	}

	/// <inheritdoc />
	public string Get(string name) => TryGet(name, out var value) ? value : throw new KeyNotFoundException($"No user secret is called {name}.");

	/// <inheritdoc />
	public void Set(string name, string value) {
		Guard.ArgumentNotNullOrEmpty(name, nameof(name));
		Guard.ArgumentNotNull(value, nameof(value));
		Execute(dictionary => dictionary[name] = value, null, true, true);
	}

	/// <inheritdoc />
	public bool Remove(string name) {
		Guard.ArgumentNotNullOrEmpty(name, nameof(name));
		return Execute(dictionary => dictionary.Remove(name), false, true, false);
	}

	/// <inheritdoc />
	public bool Contains(string name) {
		Guard.ArgumentNotNullOrEmpty(name, nameof(name));
		return Execute(dictionary => dictionary.ContainsKey(name), false, false, false);
	}

	/// <summary>Lets only the owner read and write the file on macOS and Linux, where a new file is readable by others by default.</summary>
	internal static void RestrictToOwner(string path) {
		if (!OperatingSystem.IsWindows())
			File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
	}

	/// <summary>The full path of the secrets file, which the first operation asks for, once.</summary>
	protected abstract string ResolveFilePath();

	/// <summary>
	/// The key of the secrets file at <paramref name="filePath"/>. When there is none yet, a new key is created and kept if
	/// <paramref name="create"/> is true, and null is returned otherwise. The first operation that finds or creates the file asks for it,
	/// under the file's lock, and later operations reuse it. Only the operation that creates the file creates a key, because a new key
	/// never opens a file that exists.
	/// </summary>
	protected abstract StreamEncryptionKey LoadOrCreateKey(string filePath, bool create);

	// Opens the file under its lock, runs the operation and commits what a writing operation changed. A missing file gives the value
	// for a missing file, unless the operation creates the file
	private T Execute<T>(Func<EncryptedTransactionalDictionary<string, string>, T> operation, T whenMissing, bool write, bool create) {
		// A reader of a missing file does not wait for the lock, and the file is looked for again once the lock is held
		var path = FilePath;
		if (!create && !File.Exists(path))
			return whenMissing;
		var folder = Path.GetDirectoryName(path) ?? throw new InvalidOperationException($"The user secrets file {path} has no folder.");
		Directory.CreateDirectory(folder);
		var lockPath = Path.Combine(folder, LockFileName);
		using (Tools.Scope.EnterFileLockScope(lockPath, LockTimeout)) {
			RestrictToOwner(lockPath);
			var exists = File.Exists(path);
			if (!exists && !create)
				return whenMissing;

			// A key that does not open the file is read again by the next operation, in case its record is restored meanwhile. Names are
			// found through their SHA2-256 digest, which the file's index stores, so the digest never changes
			var key = _key.Value;
			if (key is null) {
				key = LoadOrCreateKey(path, !exists) ?? throw new CryptographicException(KeyMismatchMessage(path));
				_key.Value = key;
			}
			EncryptedTransactionalDictionary<string, string> dictionary;
			try {
				dictionary = new EncryptedTransactionalDictionary<string, string>(
					Sphere10FrameworkFileDescriptor.From(path),
					key,
					keyChecksum: new ItemDigestor<string>(CHF.SHA2_256, endianness: Endianness.LittleEndian)
				);
			} catch (CryptographicException error) {
				_key.Value = null;
				throw new CryptographicException(KeyMismatchMessage(path), error);
			}

			// A change is committed, and anything else is rolled back as the file closes
			using (dictionary) {
				if (!exists)
					RestrictToOwner(path);
				var result = operation(dictionary);
				if (write)
					dictionary.Commit();
				return result;
			}
		}

		static string KeyMismatchMessage(string path)
			=> $"The user secrets key does not open {path}. Restore the {nameof(UserSecretsKey)} record the file was created with, or delete " +
				"the file and set its secrets again.";
	}
}
