// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Security.Cryptography;

namespace Sphere10.Framework.Application;

/// <summary>
/// The settings record that holds the random key of a user secrets file, encrypted with the application secret as every
/// <see cref="EncryptedStringAttribute"/> member is.
/// </summary>
public class UserSecretsKey : SettingsObject {
	/// <summary>The number the key carries, which the secrets file's header records.</summary>
	public const byte KeyNumber = 1;

	/// <summary>The key's random bytes in Base64, or empty until a key is created.</summary>
	[EncryptedString]
	public string Key { get; set; }

	/// <summary>
	/// Reads the key from <paramref name="provider"/>. When the provider holds none, creates, saves and returns a new random key if
	/// <paramref name="create"/> is true, and returns null otherwise. Call it under the secrets file's lock, so that two processes never
	/// create a key each.
	/// </summary>
	/// <exception cref="InvalidOperationException">The provider encrypts its records and the application has no secret to encrypt the key with.</exception>
	public static StreamEncryptionKey LoadOrCreate(DirectoryFileSettingsProvider provider, bool create = true) {
		// The record is read from the folder each time, because a cached record would hide a key another process has just saved
		Guard.ArgumentNotNull(provider, nameof(provider));
		if (provider.EncryptSettings && string.IsNullOrEmpty(EncryptedStringAttribute.ApplicationSharedSecret))
			throw new InvalidOperationException(
				"User secrets keep their key encrypted with the application secret, and the entry assembly declares none. Add " +
				"[assembly: AssemblyApplicationSecret(...)]."
			);
		var record = ((ISettingsProvider)provider).Get<UserSecretsKey>();
		if (string.IsNullOrEmpty(record.Key)) {
			if (!create)
				return null;
			record.Key = Convert.ToBase64String(Tools.Crypto.GenerateCryptographicallyRandomBytes(StreamEncryptionKey.MinimumSecretLength));
			record.Save();
			UserSecretsBase.RestrictToOwner(provider.DetermineFilepath(typeof(UserSecretsKey)));
		}

		// The key keeps its own copy of the bytes, so the decoded ones are cleared
		var secret = Convert.FromBase64String(record.Key);
		try {
			return new StreamEncryptionKey(KeyNumber, secret);
		} finally {
			CryptographicOperations.ZeroMemory(secret);
		}
	}
}
