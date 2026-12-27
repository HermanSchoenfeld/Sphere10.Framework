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
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using NUnit.Framework;
using Sphere10.Framework.NUnit;

namespace Sphere10.Framework.Tests;

/// <summary>Tests the plain header an <see cref="EncryptedStorageStream"/> keeps in front of its ciphertext, and the keys it derives.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class EncryptedStorageStreamTests {
	// Password keys derive cheaply here, and the header keeps the count, so storage made with it opens with any key of that password
	private const int TestIterations = 1000;

	/// <summary>XTS storage behaves as a memory stream through random writes, reads, seeks and resizes.</summary>
	[Test]
	public void BehavesAsAMemoryStream([Values(15, 16, 200, 9000)] int maxSize) {
		// The integration suite compares every operation with a memory stream
		using var storage = new MemoryStream();
		using var stream = new EncryptedStorageStream(storage, StreamEncryptionKey.Generate(1), leaveOpen: true);
		AssertEx.StreamIntegrationTests(maxSize, stream, iterations: 250);
	}

	/// <summary>CTR storage is written once: it reads back at any position and refuses to be resized.</summary>
	[Test]
	public void CtrStorageIsWrittenOnce() {
		// Bytes written once read back from the middle, and resizing is refused as for any CTR stream
		var plaintext = new Random(2).NextBytes(1000);
		using var stream = new EncryptedStorageStream(new MemoryStream(), StreamEncryptionKey.Generate(1), StreamEncryptionMode.CTR);
		stream.Write(plaintext);
		stream.Position = 500;
		Assert.That(stream.ReadBytes(100), Is.EqualTo(plaintext[500..600]));
		Assert.That(() => stream.SetLength(10), Throws.InstanceOf<NotSupportedException>());
	}

	/// <summary>Empty storage receives a header, and only ciphertext follows it.</summary>
	[Test]
	public void EmptyStorageReceivesAHeaderAndCiphertext([Values] StreamEncryptionMode mode) {
		// A repeated phrase is written through the stream
		var marker = Encoding.UTF8.GetBytes("secret value");
		var plaintext = Enumerable.Repeat(marker, 40).SelectMany(bytes => bytes).ToArray();
		using var storage = new MemoryStream();
		using (var stream = new EncryptedStorageStream(storage, StreamEncryptionKey.Generate(1), mode, leaveOpen: true)) {
			Assert.That(stream.IsNew, Is.True);
			Assert.That(stream.Mode, Is.EqualTo(mode));
			stream.Write(plaintext);
			Assert.That(stream.Length, Is.EqualTo(plaintext.Length));
		}

		// The storage holds the header and as many encrypted bytes, none of them the phrase
		var stored = storage.ToArray();
		Assert.That(stored.Length, Is.EqualTo(EncryptedStorageStream.HeaderLength + plaintext.Length));
		Assert.That(stored.AsSpan().IndexOf(marker), Is.EqualTo(-1));
	}

	/// <summary>Storage reopens with its key alone, whether the key is random bytes or a password.</summary>
	[Test]
	public void StorageReopensWithItsKey([Values] StreamEncryptionMode mode, [Values] bool password) {
		// Bytes are written under one key
		var key = password ? StreamEncryptionKey.FromPassword(3, "correct horse", TestIterations) : StreamEncryptionKey.Generate(3);
		var plaintext = new Random(7).NextBytes(5000);
		using var storage = new MemoryStream();
		using (var stream = new EncryptedStorageStream(storage, key, mode, leaveOpen: true))
			stream.Write(plaintext);

		// The same key reads them back from the start of the encrypted bytes
		using var reopened = new EncryptedStorageStream(storage, key, mode, leaveOpen: true);
		Assert.That(reopened.IsNew, Is.False);
		Assert.That(reopened.Position, Is.EqualTo(0));
		Assert.That(reopened.Length, Is.EqualTo(plaintext.Length));
		Assert.That(reopened.ReadBytes(plaintext.Length), Is.EqualTo(plaintext));
	}

	/// <summary>A password opens its storage with the iteration count in the header, whatever count the key was made with.</summary>
	[Test]
	public void APasswordOpensWithTheIterationsInTheHeader() {
		// The storage is made with one count and opened with a key of another
		var plaintext = new Random(11).NextBytes(100);
		using var storage = new MemoryStream();
		using (var stream = new EncryptedStorageStream(storage, StreamEncryptionKey.FromPassword(0, "pass phrase", TestIterations), leaveOpen: true))
			stream.Write(plaintext);
		using var reopened = new EncryptedStorageStream(storage, StreamEncryptionKey.FromPassword(0, "pass phrase", 2 * TestIterations), leaveOpen: true);
		Assert.That(reopened.ReadBytes(plaintext.Length), Is.EqualTo(plaintext));
	}

	/// <summary>Two storages under one key encrypt the same bytes differently, because each header has its own initialization vector and salt.</summary>
	[Test]
	public void StoragesUnderOneKeyDiffer([Values] StreamEncryptionMode mode) {
		// The same bytes are written to two storages under one key
		var key = StreamEncryptionKey.Generate(1);
		var plaintext = new byte[300];
		var first = Encrypt(key, mode, plaintext);
		var second = Encrypt(key, mode, plaintext);

		// Their headers and their ciphertexts differ
		Assert.That(first[..EncryptedStorageStream.HeaderLength], Is.Not.EqualTo(second[..EncryptedStorageStream.HeaderLength]));
		Assert.That(first[EncryptedStorageStream.HeaderLength..], Is.Not.EqualTo(second[EncryptedStorageStream.HeaderLength..]));
	}

	/// <summary>
	/// The header and keys are made as documented: HKDF-SHA256 over the header's salt, after PBKDF2-SHA256 for a password, and an
	/// HMAC-SHA256 check of the header.
	/// </summary>
	[Test]
	public void KeysAreDerivedAsDocumented([Values] StreamEncryptionMode mode, [Values] bool password) {
		// Bytes are encrypted under a secret known to the test
		var secret = new Random(5).NextBytes(StreamEncryptionKey.MinimumSecretLength);
		var key = password ? StreamEncryptionKey.FromPassword(9, "pass phrase", TestIterations) : new StreamEncryptionKey(9, secret);
		var plaintext = new Random(6).NextBytes(4200);
		var stored = Encrypt(key, mode, plaintext);
		var header = stored[..EncryptedStorageStream.HeaderLength];

		// The header names the format, the mode, the key and the derivation
		Assert.That(Encoding.ASCII.GetString(header, 0, 8), Is.EqualTo("S10CRYPT"));
		Assert.That(header[8..12], Is.EqualTo(new byte[] { 1, (byte)mode, 9, password ? (byte)1 : (byte)0 }));
		Assert.That(BinaryPrimitives.ReadInt32LittleEndian(header.AsSpan(12)), Is.EqualTo(password ? TestIterations : 0));
		Assert.That(header[64..96], Is.EqualTo(new byte[32]));

		// The keys derived independently check the header and decrypt the bytes after it
		var initializationVector = header[16..32];
		var salt = header[32..64];
		var material = password ? Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes("pass phrase"), salt, TestIterations, HashAlgorithmName.SHA256, 32) : secret;
		var cipherKeyLength = mode == StreamEncryptionMode.XTS ? 64 : 32;
		var cipherKey = HKDF.DeriveKey(HashAlgorithmName.SHA256, material, cipherKeyLength, salt, Encoding.UTF8.GetBytes("Sphere10.EncryptedStorage.v1\nencryption"));
		var checkKey = HKDF.DeriveKey(HashAlgorithmName.SHA256, material, 32, salt, Encoding.UTF8.GetBytes("Sphere10.EncryptedStorage.v1\ncheck"));
		Assert.That(header[96..], Is.EqualTo(HMACSHA256.HashData(checkKey, header[..96])));
		using var decrypted = new EncryptedStream(new MemoryStream(stored[EncryptedStorageStream.HeaderLength..]), cipherKey, initializationVector, mode);
		Assert.That(decrypted.ReadBytes(plaintext.Length), Is.EqualTo(plaintext));
	}

	/// <summary>A wrong key fails when the storage is opened, before anything is decrypted.</summary>
	[Test]
	public void AWrongKeyFailsAtOnce([Values] bool password) {
		// The storage is opened with another key of the same number and kind
		var key = password ? StreamEncryptionKey.FromPassword(1, "right", TestIterations) : StreamEncryptionKey.Generate(1);
		var wrongKey = password ? StreamEncryptionKey.FromPassword(1, "wrong", TestIterations) : StreamEncryptionKey.Generate(1);
		using var storage = new MemoryStream(Encrypt(key, StreamEncryptionMode.XTS, new byte[50]));
		Assert.That(() => new EncryptedStorageStream(storage, wrongKey), Throws.TypeOf<CryptographicException>());
	}

	/// <summary>A key of another number fails and the error names both numbers.</summary>
	[Test]
	public void AKeyOfAnotherNumberIsNamed() {
		using var storage = new MemoryStream(Encrypt(StreamEncryptionKey.Generate(2), StreamEncryptionMode.XTS, new byte[50]));
		Assert.That(() => new EncryptedStorageStream(storage, StreamEncryptionKey.Generate(5)),
			Throws.TypeOf<CryptographicException>().With.Message.Contains("key 2").And.Message.Contains("key 5"));
	}

	/// <summary>
	/// A password does not open storage encrypted with random bytes, nor random bytes storage encrypted with a password, and the error
	/// names the kind the storage needs.
	/// </summary>
	[Test]
	public void AKeyOfTheOtherKindFails([Values] bool password) {
		var key = password ? StreamEncryptionKey.FromPassword(1, "pass phrase", TestIterations) : StreamEncryptionKey.Generate(1);
		var otherKey = password ? StreamEncryptionKey.Generate(1) : StreamEncryptionKey.FromPassword(1, "pass phrase", TestIterations);
		using var storage = new MemoryStream(Encrypt(key, StreamEncryptionMode.XTS, new byte[50]));
		Assert.That(() => new EncryptedStorageStream(storage, otherKey),
			Throws.TypeOf<CryptographicException>().With.Message.Contains(password ? "encrypted with a password" : "encrypted with random bytes"));
	}

	/// <summary>Opening in the other mode fails and the error names the mode the storage is in.</summary>
	[Test]
	public void TheOtherModeFails([Values] StreamEncryptionMode mode) {
		var key = StreamEncryptionKey.Generate(1);
		var otherMode = mode == StreamEncryptionMode.XTS ? StreamEncryptionMode.CTR : StreamEncryptionMode.XTS;
		using var storage = new MemoryStream(Encrypt(key, mode, new byte[50]));
		Assert.That(() => new EncryptedStorageStream(storage, key, otherMode), Throws.InvalidOperationException.With.Message.Contains(mode.ToString()));
	}

	/// <summary>Storage that does not begin with an encryption header is refused, whatever its length.</summary>
	[Test]
	public void StorageWithoutAHeaderIsRefused([Values(1, 100, 127, 128, 500)] int length) {
		using var storage = new MemoryStream(new Random(length).NextBytes(length));
		Assert.That(() => new EncryptedStorageStream(storage, StreamEncryptionKey.Generate(1)), Throws.TypeOf<InvalidDataException>());
	}

	/// <summary>A header whose first eight bytes are not the encryption header's signature is refused for that, before its other fields are read.</summary>
	[Test]
	public void ADifferentSignatureIsRefused([Values(0, 7)] int offset) {
		// One byte of the signature of an otherwise valid header is changed
		var key = StreamEncryptionKey.Generate(1);
		var stored = Encrypt(key, StreamEncryptionMode.XTS, new byte[50]);
		stored[offset] ^= 0x20;
		using var storage = new MemoryStream(stored);
		Assert.That(() => new EncryptedStorageStream(storage, key),
			Throws.TypeOf<InvalidDataException>().With.Message.Contains("does not begin with an encryption header"));
	}

	/// <summary>A header of an unknown version or mode is refused.</summary>
	[Test]
	public void AnUnknownVersionOrModeIsRefused([Values(8, 9)] int offset) {
		// The version or the mode is set to a value no release has written
		var key = StreamEncryptionKey.Generate(1);
		var stored = Encrypt(key, StreamEncryptionMode.XTS, new byte[50]);
		stored[offset] = 200;
		using var storage = new MemoryStream(stored);
		Assert.That(() => new EncryptedStorageStream(storage, key), Throws.TypeOf<InvalidDataException>());
	}

	/// <summary>Changing any byte the check covers, or the check itself, fails like a wrong key.</summary>
	[Test]
	public void AChangedHeaderFails([Values(12, 16, 31, 32, 63, 64, 95, 96, 127)] int offset) {
		// One bit of the iteration count, initialization vector, salt, reserved bytes or check is flipped
		var key = StreamEncryptionKey.Generate(1);
		var stored = Encrypt(key, StreamEncryptionMode.XTS, new byte[50]);
		stored[offset] ^= 1;
		using var storage = new MemoryStream(stored);
		Assert.That(() => new EncryptedStorageStream(storage, key), Throws.TypeOf<CryptographicException>());
	}

	/// <summary>
	/// A header that names more password iterations than a key may cost is refused before the derivation runs, so a changed count cannot
	/// hold the opening for hours before the check fails.
	/// </summary>
	[Test]
	public void AHeaderNamingTooManyIterationsIsRefusedBeforeTheDerivation() {
		// The count of a password header is set one above the bound, which unbounded would derive for seconds before failing the check
		var key = StreamEncryptionKey.FromPassword(1, "pass phrase", TestIterations);
		var stored = Encrypt(key, StreamEncryptionMode.XTS, new byte[50]);
		BinaryPrimitives.WriteInt32LittleEndian(stored.AsSpan(12), StreamEncryptionKey.MaximumPasswordIterations + 1);
		using var storage = new MemoryStream(stored);
		Assert.That(() => new EncryptedStorageStream(storage, key),
			Throws.TypeOf<CryptographicException>().With.Message.Contains($"{StreamEncryptionKey.MaximumPasswordIterations + 1} password iterations"));
	}

	/// <summary>Empty storage that cannot be written has no header to open.</summary>
	[Test]
	public void EmptyReadOnlyStorageIsRefused() {
		using var storage = new MemoryStream(Array.Empty<byte>(), writable: false);
		Assert.That(() => new EncryptedStorageStream(storage, StreamEncryptionKey.Generate(1)), Throws.InvalidOperationException);
	}

	/// <summary>Seeking from the current position and from the end is relative to the encrypted bytes, not to the storage.</summary>
	[Test]
	public void SeekingIsRelativeToTheEncryptedBytes() {
		// A hundred bytes are written and sought from every origin
		var plaintext = new Random(3).NextBytes(100);
		using var stream = new EncryptedStorageStream(new MemoryStream(), StreamEncryptionKey.Generate(1));
		stream.Write(plaintext);
		Assert.That(stream.Seek(10, SeekOrigin.Begin), Is.EqualTo(10));
		Assert.That(stream.Seek(5, SeekOrigin.Current), Is.EqualTo(15));
		Assert.That(stream.Seek(-20, SeekOrigin.End), Is.EqualTo(80));
		Assert.That(stream.ReadByte(), Is.EqualTo(plaintext[80]));
	}

	/// <summary>A random secret shorter than the minimum is refused, and a key keeps a copy of its secret.</summary>
	[Test]
	public void AKeyCopiesItsSecretAndRefusesAShortOne() {
		// The caller's bytes are erased after the key is made and before it is used
		Assert.That(() => new StreamEncryptionKey(0, new byte[StreamEncryptionKey.MinimumSecretLength - 1]), Throws.InstanceOf<ArgumentException>());
		var secret = new Random(1).NextBytes(StreamEncryptionKey.MinimumSecretLength);
		var original = (byte[])secret.Clone();
		var key = new StreamEncryptionKey(4, secret);
		Array.Clear(secret);
		var stored = Encrypt(key, StreamEncryptionMode.XTS, new byte[50]);

		// A key of the original bytes opens what was encrypted
		using var storage = new MemoryStream(stored);
		Assert.That(() => new EncryptedStorageStream(storage, new StreamEncryptionKey(4, original)), Throws.Nothing);
		Assert.That(key.Number, Is.EqualTo(4));
		Assert.That(key.PasswordIterations, Is.EqualTo(0));
	}

	/// <summary>A password key needs a password and an iteration count from one to the maximum.</summary>
	[Test]
	public void APasswordKeyNeedsAPasswordAndIterations() {
		Assert.That(() => StreamEncryptionKey.FromPassword(0, "", TestIterations), Throws.InstanceOf<ArgumentException>());
		Assert.That(() => StreamEncryptionKey.FromPassword(0, "pass phrase", 0), Throws.InstanceOf<ArgumentException>());
		Assert.That(() => StreamEncryptionKey.FromPassword(0, "pass phrase", StreamEncryptionKey.MaximumPasswordIterations + 1), Throws.InstanceOf<ArgumentException>());
		Assert.That(StreamEncryptionKey.FromPassword(0, "pass phrase", StreamEncryptionKey.MaximumPasswordIterations).PasswordIterations,
			Is.EqualTo(StreamEncryptionKey.MaximumPasswordIterations));
		Assert.That(StreamEncryptionKey.FromPassword(0, "pass phrase").PasswordIterations, Is.EqualTo(StreamEncryptionKey.DefaultPasswordIterations));
	}

	// The storage of bytes written at once through a new stream
	private static byte[] Encrypt(StreamEncryptionKey key, StreamEncryptionMode mode, byte[] plaintext) {
		using var storage = new MemoryStream();
		using (var stream = new EncryptedStorageStream(storage, key, mode, leaveOpen: true))
			stream.Write(plaintext);
		return storage.ToArray();
	}
}
