// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
// Original SourceGrid / DevAge code: Copyright (c) 2005-2012 Davide Icardi, Darius Damalakas.
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using Sphere10.Framework;

// ReSharper disable CheckNamespace
namespace Tools;

public class Crypto {
	/// <summary>
	/// Coverup <see cref="bytes"/> with cryptographically random bytes. This stops any forensic analysis of the processes memory from retrieving sensitive <see cref="bytes"/>.
	/// </summary>
	/// <param name="bytes">The sensitive byte array to overwrite</param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static void SecureErase(byte[] bytes) => RandomNumberGenerator.Fill(bytes.AsSpan(0, bytes.Length));

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Guid NewCryptographicGuid() => CryptographicallySecureGUIDGenerator.NewCryptographicGuid();

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static byte[] GenerateCryptographicallyRandomBytes(int count) => new SystemCRNG().NextBytes(count);

	/// <summary>Compares equal-length secret values without branching on their contents. Length differences may return immediately.</summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool FixedTimeEquals(ReadOnlySpan<byte> left, ReadOnlySpan<byte> right) => CryptographicOperations.FixedTimeEquals(left, right);

	/// <summary>
	/// Computes the keyed hash of <paramref name="data"/> under <paramref name="key"/>, as RFC 2104 defines the HMAC of the hash function
	/// <paramref name="algorithm"/>. Only a holder of the key can compute or check it. Compare two codes with <see cref="FixedTimeEquals"/>.
	/// </summary>
	/// <param name="algorithm">SHA-1 or SHA-2 of 256, 384 or 512 bits, which are the hash functions that .NET computes an HMAC with.</param>
	/// <param name="key">The secret key, of any length.</param>
	/// <param name="data">The bytes to authenticate.</param>
	/// <returns>The code, which is as long as the digest of <paramref name="algorithm"/>.</returns>
	/// <exception cref="NotSupportedException"><paramref name="algorithm"/> is another hash function.</exception>
	public static byte[] HMAC(CHF algorithm, ReadOnlySpan<byte> key, ReadOnlySpan<byte> data) {
		// The code fills an array of exactly its length
		var code = new byte[GetHMACSizeBytes(algorithm)];
		HMAC(algorithm, key, data, code);
		return code;
	}

	/// <summary>
	/// Computes the keyed hash of <paramref name="data"/> under <paramref name="key"/> into <paramref name="destination"/>, as RFC 2104 defines the
	/// HMAC of the hash function <paramref name="algorithm"/>.
	/// </summary>
	/// <param name="algorithm">SHA-1 or SHA-2 of 256, 384 or 512 bits, which are the hash functions that .NET computes an HMAC with.</param>
	/// <param name="key">The secret key, of any length.</param>
	/// <param name="data">The bytes to authenticate.</param>
	/// <param name="destination">Receives the code, and is exactly <see cref="GetHMACSizeBytes"/> long.</param>
	/// <exception cref="NotSupportedException"><paramref name="algorithm"/> is another hash function.</exception>
	public static void HMAC(CHF algorithm, ReadOnlySpan<byte> key, ReadOnlySpan<byte> data, Span<byte> destination) {
		// A destination of another length would hide a wrong assumption about the code's length
		var size = GetHMACSizeBytes(algorithm);
		Guard.Argument(destination.Length == size, nameof(destination), $"The HMAC of {algorithm} is {size} bytes, and the destination holds {destination.Length}");
		switch (algorithm) {
			case CHF.SHA1_160:
				HMACSHA1.HashData(key, data, destination);
				break;
			case CHF.SHA2_256:
				HMACSHA256.HashData(key, data, destination);
				break;
			case CHF.SHA2_384:
				HMACSHA384.HashData(key, data, destination);
				break;
			default:
				HMACSHA512.HashData(key, data, destination);
				break;
		}
	}

	/// <summary>The length in bytes of the code that <see cref="HMAC(CHF, ReadOnlySpan{byte}, ReadOnlySpan{byte})"/> computes, which is that of the digest.</summary>
	/// <exception cref="NotSupportedException"><paramref name="algorithm"/> is a hash function that .NET computes no HMAC with.</exception>
	public static int GetHMACSizeBytes(CHF algorithm)
		=> algorithm switch {
			CHF.SHA1_160 => HMACSHA1.HashSizeInBytes,
			CHF.SHA2_256 => HMACSHA256.HashSizeInBytes,
			CHF.SHA2_384 => HMACSHA384.HashSizeInBytes,
			CHF.SHA2_512 => HMACSHA512.HashSizeInBytes,
			_ => throw new NotSupportedException($"No HMAC is available for {algorithm}")
		};

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static string PasswordHash(string password) => PasswordHasher.CreateHash(password);

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool ValidatePassword(string password, string hash) => PasswordHasher.ValidatePassword(password, hash);

	/// <summary>Encodes text using the extracted legacy DES format.</summary>
	public static string EncryptStringDES(string plainText, string key) => Encryptor.EncryptStringDES(plainText, key);

	/// <summary>Decodes text using the extracted legacy DES format.</summary>
	public static string DecryptStringDES(string cipherText, string key) => Encryptor.DecryptStringDES(cipherText, key);

	/// <summary>Encrypts the legacy DES stream format with the original output ownership.</summary>
	public static void EncryptStreamDES(Stream input, Stream output, string key) => Encryptor.EncryptStreamDES(input, output, key);

	/// <summary>Decrypts the legacy DES stream format with the original output ownership.</summary>
	public static void DecryptStreamDES(Stream input, Stream output, string key) => Encryptor.DecryptStreamDES(input, output, key);

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static string EncryptStringAES(string plainText, string sharedSecret, string salt) => Encryptor.EncryptStringAES(plainText, sharedSecret, salt);

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static string EncryptStringAES(string plainText, string sharedSecret, byte[] salt) => Encryptor.EncryptStringAES(plainText, sharedSecret, salt);

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static string DecryptStringAES(string cipherText, string sharedSecret, string salt) => Encryptor.DecryptStringAES(cipherText, sharedSecret, salt);

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static string DecryptStringAES(string cipherText, string sharedSecret, byte[] salt) => Encryptor.DecryptStringAES(cipherText, sharedSecret, salt);

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static void EncryptStream(Stream input, Stream output, SymmetricAlgorithm symmetricAlgorithm) => Encryptor.EncryptStream(input, output, symmetricAlgorithm);

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static void DecryptStream(Stream input, Stream output, SymmetricAlgorithm symmetricAlgorithm) => Encryptor.DecryptStream(input, output, symmetricAlgorithm);

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static SymmetricAlgorithm PrepareSymmetricAlgorithm(string password, byte[] salt = null, PaddingMode paddingMode = PaddingMode.PKCS7, CipherMode cipherMode = CipherMode.CBC)
		=> Encryptor.PrepareSymmetricAlgorithm(password, salt, paddingMode, cipherMode);

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static SymmetricAlgorithm PrepareSymmetricAlgorithm<TSymmetricAlgorithm>(string password, byte[] salt = null, PaddingMode paddingMode = PaddingMode.PKCS7, CipherMode cipherMode = CipherMode.CBC)
		where TSymmetricAlgorithm : SymmetricAlgorithm, new() {
		return Encryptor.PrepareSymmetricAlgorithm<TSymmetricAlgorithm>(password, salt, paddingMode, cipherMode);
	}
}
