// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework;

/// <summary>A numbered secret that an <see cref="ItemSealer{TItem}"/> derives its encryption and checksum keys from.</summary>
/// <remarks>The number is written into every block, so blocks of an earlier key still open after a new key takes over. It is not secret.</remarks>
public sealed class SealingKey {
	/// <summary>The fewest bytes a secret may have, which is the strength of the keys derived from it.</summary>
	public const int MinimumSecretLength = 32;

	private readonly byte[] _secret;

	/// <summary>Creates a key.</summary>
	/// <param name="number">The number blocks name the key by. Never give a retired number to another secret.</param>
	/// <param name="secret">At least <see cref="MinimumSecretLength"/> cryptographically random bytes, copied by the constructor.</param>
	public SealingKey(byte number, byte[] secret) {
		// The copy keeps the key as it is when the caller erases its own bytes
		Guard.ArgumentNotNull(secret, nameof(secret));
		Guard.Argument(secret.Length >= MinimumSecretLength, nameof(secret), $"A sealing key needs at least {MinimumSecretLength} bytes.");
		Number = number;
		_secret = (byte[])secret.Clone();
	}

	/// <summary>The number blocks name the key by.</summary>
	public byte Number { get; }

	/// <summary>The secret bytes, for deriving keys from.</summary>
	internal ReadOnlySpan<byte> Secret => _secret;

	/// <summary>Creates a key from new random bytes.</summary>
	/// <param name="number">The number blocks name the key by.</param>
	public static SealingKey Generate(byte number) => new(number, Tools.Crypto.GenerateCryptographicallyRandomBytes(MinimumSecretLength));
}
