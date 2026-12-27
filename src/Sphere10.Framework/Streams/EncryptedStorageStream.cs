// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Buffers.Binary;
using System.IO;
using System.Security.Cryptography;

namespace Sphere10.Framework;

/// <summary>An encrypted stream whose storage begins with a plain header naming its mode, key and initialization vector.</summary>
/// <remarks>
/// <para>
/// The header takes the first <see cref="HeaderLength"/> bytes of the storage and the encrypted bytes follow it, so position zero of the
/// stream is the first byte after the header. Empty storage receives a new header with a random initialization vector and salt. Other
/// storage opens only with the key and mode its header names, and a wrong key fails when the stream is created, before any byte is
/// decrypted.
/// </para>
/// <para>
/// The header is the ASCII text <c>S10CRYPT</c>, the format version (1), the mode, the key number, the key kind (0 random bytes, 1 a
/// password), the PBKDF2 iterations (a little-endian 32-bit integer, zero for random bytes), the initialization vector (16 bytes), the
/// salt (32), 32 reserved zero bytes, and an HMAC-SHA256 of everything before it. The cipher key and the check key are derived with
/// HKDF-SHA256 over the salt, from the random bytes or from PBKDF2-SHA256 of the password, so every storage has keys of its own. A
/// changed header fails as a wrong key does. A password header that names more than <see cref="StreamEncryptionKey.MaximumPasswordIterations"/>
/// is refused before the derivation. Only the header is checked: a changed encrypted byte reads as garbage.
/// </para>
/// <para>Instances are not thread-safe.</para>
/// </remarks>
public class EncryptedStorageStream : EncryptedStream<BoundedStream> {
	/// <summary>The bytes the header takes at the start of the storage. The encrypted bytes follow it.</summary>
	public const int HeaderLength = 128;

	private const byte FormatVersion = 1;
	private const int VersionOffset = 8;
	private const int ModeOffset = 9;
	private const int KeyNumberOffset = 10;
	private const int KeyKindOffset = 11;
	private const int IterationsOffset = 12;
	private const int InitializationVectorOffset = 16;
	private const int InitializationVectorLength = 16;
	private const int SaltOffset = 32;
	private const int SaltLength = 32;
	private const int CheckOffset = 96;
	private const int DerivedKeyLength = 32;

	/// <summary>Opens the encrypted bytes of storage, or gives empty storage a new header.</summary>
	/// <param name="storage">The readable, seekable storage. Storage that needs loading is loaded first.</param>
	/// <param name="key">The key the storage is encrypted with.</param>
	/// <param name="mode">The mode the storage is encrypted in.</param>
	/// <param name="leaveOpen">Whether disposal leaves the storage open.</param>
	/// <exception cref="InvalidDataException">The storage is not empty and does not begin with a header this release reads.</exception>
	/// <exception cref="InvalidOperationException">The storage is encrypted in another mode, or is empty and cannot be written.</exception>
	/// <exception cref="CryptographicException">The key does not open the storage, or its header was changed.</exception>
	public EncryptedStorageStream(Stream storage, StreamEncryptionKey key, StreamEncryptionMode mode = StreamEncryptionMode.XTS, bool leaveOpen = false)
		: this(storage, OpenHeader(storage, key, mode), leaveOpen) {
	}

	private EncryptedStorageStream(Stream storage, StorageKeys keys, bool leaveOpen)
		: base(new BoundedStream(storage, HeaderLength, long.MaxValue - HeaderLength) { UseRelativeAddressing = true }, keys.CipherKey, keys.InitializationVector,
			keys.Mode, leaveOpen) {
		// The base keeps its own copy of the key
		IsNew = keys.Created;
		CryptographicOperations.ZeroMemory(keys.CipherKey);
	}

	/// <summary>Whether this stream wrote the header, because the storage was empty.</summary>
	public bool IsNew { get; }

	// The ASCII text every header begins with
	private static ReadOnlySpan<byte> Magic => "S10CRYPT"u8;

	/// <inheritdoc />
	public override long Seek(long offset, SeekOrigin origin) {
		// The bounded storage would seek from its own origins, so the position is worked out from the encrypted bytes
		var position = origin switch {
			SeekOrigin.Begin => offset,
			SeekOrigin.Current => Position + offset,
			SeekOrigin.End => Length + offset,
			_ => throw new ArgumentOutOfRangeException(nameof(origin), origin, null)
		};
		if (position < 0)
			throw new IOException("An attempt was made to move the position before the beginning of the stream.");
		Position = position;
		return position;
	}

	// Opens the header of the storage, or writes one to empty storage, and derives the cipher key from it
	private static StorageKeys OpenHeader(Stream storage, StreamEncryptionKey key, StreamEncryptionMode mode) {
		// Storage that loads on demand is loaded first, so its length is known
		Guard.ArgumentNotNull(storage, nameof(storage));
		Guard.ArgumentNotNull(key, nameof(key));
		Guard.Argument(Enum.IsDefined(mode), nameof(mode), $"Unknown encryption mode {mode}.");
		Guard.Argument(storage.CanRead && storage.CanSeek, nameof(storage), "Encrypted storage must be readable and seekable.");
		if (storage is ILoadable { RequiresLoad: true } loadable)
			loadable.Load();

		// Empty storage gets a new header with a random initialization vector and salt
		var header = new byte[HeaderLength];
		var created = storage.Length == 0;
		if (created) {
			if (!storage.CanWrite)
				throw new InvalidOperationException("The storage is empty and cannot be written, so it has no encryption header to open.");
			Magic.CopyTo(header);
			header[VersionOffset] = FormatVersion;
			header[ModeOffset] = (byte)mode;
			header[KeyNumberOffset] = key.Number;
			header[KeyKindOffset] = key.IsPassword ? (byte)1 : (byte)0;
			BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(IterationsOffset), key.PasswordIterations);
			Tools.Crypto.GenerateCryptographicallyRandomBytes(InitializationVectorLength + SaltLength).CopyTo(header, InitializationVectorOffset);
		} else {
			// Other storage must begin with a header this release reads, for the mode, key number and key kind given
			if (storage.Length < HeaderLength)
				throw new InvalidDataException($"The storage holds {storage.Length} bytes, too few for an encryption header.");
			storage.Position = 0;
			storage.ReadExactly(header);
			if (!header.AsSpan(0, Magic.Length).SequenceEqual(Magic))
				throw new InvalidDataException("The storage does not begin with an encryption header.");
			if (header[VersionOffset] != FormatVersion)
				throw new InvalidDataException($"The encryption header is of version {header[VersionOffset]}, which this release does not read.");
			var storedMode = (StreamEncryptionMode)header[ModeOffset];
			if (!Enum.IsDefined(storedMode))
				throw new InvalidDataException($"The encryption header names an unknown mode {header[ModeOffset]}.");
			if (storedMode != mode)
				throw new InvalidOperationException($"The storage is encrypted in {storedMode} mode, not {mode}.");
			if (header[KeyNumberOffset] != key.Number)
				throw new CryptographicException($"The storage is encrypted with key {header[KeyNumberOffset]}, not key {key.Number}.");
			if (header[KeyKindOffset] != (key.IsPassword ? 1 : 0))
				throw new CryptographicException(key.IsPassword
					? "The storage is encrypted with random bytes, not a password."
					: "The storage is encrypted with a password, not random bytes.");
		}

		// Every storage derives its own cipher and check keys from the secret and its salt, after slowing a password down
		var salt = header.AsSpan(SaltOffset, SaltLength);
		var iterations = BinaryPrimitives.ReadInt32LittleEndian(header.AsSpan(IterationsOffset));
		if (key.IsPassword && iterations <= 0)
			throw new CryptographicException("The encryption header was changed.");
		// The count is read before the check proves it, so a changed header must not buy many minutes of derivation
		if (key.IsPassword && iterations > StreamEncryptionKey.MaximumPasswordIterations)
			throw new CryptographicException(
				$"The encryption header names {iterations} password iterations, more than the {StreamEncryptionKey.MaximumPasswordIterations} a password key may cost.");
		byte[] material = null;
		if (key.IsPassword) {
			var password = key.Secret.ToArray();
			material = PBKDF2.DeriveKey(password, salt.ToArray(), iterations, DerivedKeyLength, HashAlgorithmName.SHA256);
			CryptographicOperations.ZeroMemory(password);
		}
		ReadOnlySpan<byte> secret = material ?? key.Secret;
		var cipherKey = new byte[mode == StreamEncryptionMode.XTS ? 2 * DerivedKeyLength : DerivedKeyLength];
		var checkKey = new byte[DerivedKeyLength];
		HKDF.DeriveKey(HashAlgorithmName.SHA256, secret, cipherKey, salt, "Sphere10.EncryptedStorage.v1\nencryption"u8);
		HKDF.DeriveKey(HashAlgorithmName.SHA256, secret, checkKey, salt, "Sphere10.EncryptedStorage.v1\ncheck"u8);
		var check = HMACSHA256.HashData(checkKey, header.AsSpan(0, CheckOffset));
		CryptographicOperations.ZeroMemory(checkKey);
		if (material is not null)
			CryptographicOperations.ZeroMemory(material);

		// A new header is written with its check, and a stored one opens only when its check matches
		if (created) {
			check.CopyTo(header, CheckOffset);
			storage.Position = 0;
			storage.Write(header);
		} else if (!CryptographicOperations.FixedTimeEquals(check, header.AsSpan(CheckOffset))) {
			CryptographicOperations.ZeroMemory(cipherKey);
			throw new CryptographicException("The key does not open the storage, or its header was changed.");
		}
		return new StorageKeys(cipherKey, header[InitializationVectorOffset..(InitializationVectorOffset + InitializationVectorLength)], mode, created);
	}

	#region Inner Types

	/// <summary>What the header gives the cipher.</summary>
	private sealed record StorageKeys(byte[] CipherKey, byte[] InitializationVector, StreamEncryptionMode Mode, bool Created);

	#endregion
}
