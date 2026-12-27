// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Text;

namespace Sphere10.Framework;

/// <summary>A numbered secret, random bytes or a password, that an <see cref="EncryptedStorageStream"/> derives its keys from.</summary>
/// <remarks>
/// Storage writes the number and, for a password, the iterations into its header, so it names the key it needs and keeps opening when
/// the default count rises. Neither is secret. Each storage derives keys of its own from the secret and a random salt in its header,
/// so one key can encrypt any number of files. A password costs its iterations of PBKDF2-SHA256 each time storage is opened, which slows
/// guessing it by the same factor.
/// </remarks>
public sealed class StreamEncryptionKey {
	/// <summary>The fewest bytes a random secret may have, which is the strength of the keys derived from it.</summary>
	public const int MinimumSecretLength = 32;

	/// <summary>The PBKDF2-SHA256 iterations a password key costs unless another count is given, as OWASP recommended in 2023.</summary>
	public const int DefaultPasswordIterations = 600_000;

	/// <summary>
	/// The most PBKDF2-SHA256 iterations a password key may cost, and storage may name in its header. Storage that names more is refused
	/// before the derivation, so a changed header cannot hold the opening for many minutes.
	/// </summary>
	public const int MaximumPasswordIterations = 10_000_000;

	private readonly byte[] _secret;

	/// <summary>Creates a key from random bytes.</summary>
	/// <param name="number">The number storage names the key by. Never give a retired number to another secret.</param>
	/// <param name="secret">At least <see cref="MinimumSecretLength"/> cryptographically random bytes, copied by the constructor.</param>
	public StreamEncryptionKey(byte number, byte[] secret) {
		// The copy keeps the key as it is when the caller erases its own bytes
		Guard.ArgumentNotNull(secret, nameof(secret));
		Guard.Argument(secret.Length >= MinimumSecretLength, nameof(secret), $"A stream encryption key needs at least {MinimumSecretLength} bytes.");
		Number = number;
		_secret = (byte[])secret.Clone();
	}

	private StreamEncryptionKey(byte number, byte[] password, int iterations) {
		Number = number;
		_secret = password;
		PasswordIterations = iterations;
	}

	/// <summary>The number storage names the key by.</summary>
	public byte Number { get; }

	/// <summary>The PBKDF2-SHA256 iterations new storage derives a password key with, or zero for random bytes. Existing storage uses the count in its header.</summary>
	public int PasswordIterations { get; }

	/// <summary>Whether the key is a password.</summary>
	public bool IsPassword => PasswordIterations > 0;

	/// <summary>The random bytes, or the password encoded as UTF-8.</summary>
	internal ReadOnlySpan<byte> Secret => _secret;

	/// <summary>Creates a key from new random bytes.</summary>
	/// <param name="number">The number storage names the key by.</param>
	public static StreamEncryptionKey Generate(byte number) => new(number, Tools.Crypto.GenerateCryptographicallyRandomBytes(MinimumSecretLength));

	/// <summary>Creates a key from a password.</summary>
	/// <param name="number">The number storage names the key by.</param>
	/// <param name="password">The password.</param>
	/// <param name="iterations">The PBKDF2-SHA256 iterations new storage derives the key with, at most <see cref="MaximumPasswordIterations"/>.</param>
	public static StreamEncryptionKey FromPassword(byte number, string password, int iterations = DefaultPasswordIterations) {
		Guard.ArgumentNotNullOrEmpty(password, nameof(password));
		Guard.ArgumentInRange(iterations, 1, MaximumPasswordIterations, nameof(iterations));
		return new StreamEncryptionKey(number, Encoding.UTF8.GetBytes(password), iterations);
	}
}
