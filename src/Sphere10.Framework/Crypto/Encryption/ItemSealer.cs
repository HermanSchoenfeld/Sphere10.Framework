// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Buffers.Text;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Sphere10.Framework;

/// <summary>
/// Seals an item into an encrypted block that can be handed to a stranger, such as a web page, and opens it again when it
/// comes back. The item is serialized, compressed and encrypted, and a keyed checksum shows whether anything was changed.
/// </summary>
/// <remarks>
/// A block is its format version and key number (2 bytes), a random initial counter (16), the compressed item encrypted with
/// AES-256 in counter mode, and an HMAC-SHA256 over everything before it (32). Opening checks the length and then the checksum,
/// and decrypts nothing until both are right, so a forged block costs about as much as hashing it. A block does not expire and
/// can be presented any number of times, so an item that must not be used twice or for ever carries its own identifier or time.
/// The purpose is part of both keys. A block sealed for one purpose therefore never opens for another, even under one secret.
/// For an item protected by a password, use <see cref="Encrypted{TObject}"/>, which derives its key slowly on purpose.
/// Instances are safe to call from several threads when the serializer is.
/// </remarks>
/// <typeparam name="TItem">The type of item sealed.</typeparam>
public sealed class ItemSealer<TItem> {
	/// <summary>The bytes a block has beside its encrypted content.</summary>
	public const int Overhead = HeaderSize + ChecksumSize;

	private const byte FormatVersion = 1;
	private const int CounterSize = 16;
	private const int HeaderSize = 2 + CounterSize;
	private const int ChecksumSize = HMACSHA256.HashSizeInBytes;
	private const int DerivedKeySize = 32;

	private readonly IItemSerializer<TItem> _serializer;
	private readonly Dictionary<byte, DerivedKeys> _keys;
	private readonly byte _currentKey;

	/// <summary>Creates a sealer.</summary>
	/// <param name="serializer">Writes and reads the item. Its layout is part of the block, so a changed layout needs a new purpose.</param>
	/// <param name="purpose">What the blocks are for and the version of the item's layout, such as <c>Shop.Basket.v1</c>. It is not secret.</param>
	/// <param name="maxBlockLength">The longest block made or opened, in bytes. A longer one is refused by its length alone.</param>
	/// <param name="currentKey">The key new blocks are sealed with.</param>
	/// <param name="earlierKeys">Keys that only open blocks sealed before the current key took over.</param>
	public ItemSealer(IItemSerializer<TItem> serializer, string purpose, int maxBlockLength, SealingKey currentKey, params SealingKey[] earlierKeys) {
		// Two keys of one number could not be told apart, so adding the second one fails
		Guard.ArgumentNotNull(serializer, nameof(serializer));
		Guard.ArgumentNotNullOrWhitespace(purpose, nameof(purpose));
		Guard.ArgumentGT(maxBlockLength, Overhead, nameof(maxBlockLength));
		Guard.ArgumentNotNull(currentKey, nameof(currentKey));
		Guard.ArgumentNotNull(earlierKeys, nameof(earlierKeys));
		_serializer = serializer;
		_currentKey = currentKey.Number;
		_keys = earlierKeys.Prepend(currentKey).ToDictionary(key => key.Number, key => Derive(key, purpose));
		MaxBlockLength = maxBlockLength;
	}

	/// <summary>The longest block made or opened, in bytes.</summary>
	public int MaxBlockLength { get; }

	/// <summary>Seals an item. Sealing the same item twice gives two different blocks.</summary>
	/// <param name="item">The item.</param>
	/// <exception cref="InvalidOperationException">The block would be longer than <see cref="MaxBlockLength"/>.</exception>
	public byte[] Seal(TItem item) {
		// The header says which key to check with. The random counter makes every block differ
		var keys = _keys[_currentKey];
		var counter = Tools.Crypto.GenerateCryptographicallyRandomBytes(CounterSize);
		using var block = new MemoryStream();
		block.WriteByte(FormatVersion);
		block.WriteByte(_currentKey);
		block.Write(counter);

		// The encrypted stream counts from the start of its own stream, so the content is encrypted apart and then appended
		using var plain = new MemoryStream(_serializer.SerializeBytesLE(item), false);
		using var content = new MemoryStream();
		using (var encrypted = new EncryptedStream(content, keys.Encryption, counter, StreamEncryptionMode.CTR, leaveOpen: true))
			Tools.Streams.GZipCompress(plain, encrypted);
		content.WriteTo(block);
		Guard.Ensure(block.Length + ChecksumSize <= MaxBlockLength, $"The sealed item is longer than {MaxBlockLength} bytes.");

		// The checksum covers the header too, so a block cannot be made to name another version or key
		block.Write(Tools.Crypto.HMAC(CHF.SHA2_256, keys.Checksum, block.GetBuffer().AsSpan(0, (int)block.Length)));
		return block.ToArray();
	}

	/// <summary>Seals an item as base64 text, for an attribute, a form field or JSON.</summary>
	/// <param name="item">The item.</param>
	/// <exception cref="InvalidOperationException">The block would be longer than <see cref="MaxBlockLength"/>.</exception>
	public string SealToText(TItem item) => Convert.ToBase64String(Seal(item));

	/// <summary>Opens a block that this sealer's purpose and one of its keys made. Anything else is refused before it is decrypted.</summary>
	/// <param name="block">The block.</param>
	/// <param name="item">The item, or the type's default when the block is refused.</param>
	/// <returns>Whether the block is genuine and unchanged.</returns>
	public bool TryOpen(ReadOnlySpan<byte> block, out TItem item) {
		// The cheapest checks go first: the length, the version and the key number
		item = default;
		if (block.Length <= Overhead || block.Length > MaxBlockLength || block[0] != FormatVersion || !_keys.TryGetValue(block[1], out var keys))
			return false;

		// The checksum is compared in constant time, so a forger learns nothing from how long a refusal takes
		var sealedPart = block[..^ChecksumSize];
		Span<byte> checksum = stackalloc byte[ChecksumSize];
		Tools.Crypto.HMAC(CHF.SHA2_256, keys.Checksum, sealedPart, checksum);
		if (!Tools.Crypto.FixedTimeEquals(checksum, block[^ChecksumSize..]))
			return false;

		// Only a block this sealer made gets here, so what it holds is trusted to unpack and read
		using var content = new MemoryStream(sealedPart[HeaderSize..].ToArray(), false);
		using var encrypted = new EncryptedStream(content, keys.Encryption, sealedPart.Slice(HeaderSize - CounterSize, CounterSize).ToArray(), StreamEncryptionMode.CTR);
		using var plain = new MemoryStream();
		Tools.Streams.GZipDecompress(encrypted, plain);
		item = _serializer.DeserializeBytesLE(plain.ToArray());
		return true;
	}

	/// <summary>Opens a block given as base64 text.</summary>
	/// <param name="text">The text <see cref="SealToText"/> returned.</param>
	/// <param name="item">The item, or the type's default when the block is refused.</param>
	/// <returns>Whether the text is a genuine and unchanged block.</returns>
	public bool TryOpenText(string text, out TItem item) {
		// A text too long to be a block is refused before any of it is decoded
		item = default;
		if (string.IsNullOrEmpty(text) || text.Length > Base64.GetMaxEncodedToUtf8Length(MaxBlockLength))
			return false;
		var block = new byte[Base64.GetMaxDecodedFromUtf8Length(text.Length)];
		return Convert.TryFromBase64String(text, block, out var length) && TryOpen(block.AsSpan(0, length), out item);
	}

	// The two keys of a purpose. Different keys encrypt and check, and the labels keep every purpose apart.
	private static DerivedKeys Derive(SealingKey key, string purpose) {
		// HKDF is made for this: many independent keys from one strong secret. The Framework's own derivation is for passwords
		byte[] DeriveFor(string use) {
			var derived = new byte[DerivedKeySize];
			HKDF.DeriveKey(HashAlgorithmName.SHA256, key.Secret, derived, ReadOnlySpan<byte>.Empty, Encoding.UTF8.GetBytes($"Sphere10.ItemSealer.v{FormatVersion}\n{use}\n{purpose}"));
			return derived;
		}
		return new DerivedKeys(DeriveFor("encryption"), DeriveFor("checksum"));
	}

	#region Inner Types

	/// <summary>What one sealing key becomes for the sealer's purpose.</summary>
	private sealed record DerivedKeys(byte[] Encryption, byte[] Checksum);

	#endregion
}
