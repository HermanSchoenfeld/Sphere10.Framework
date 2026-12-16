// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using NUnit.Framework;

namespace Sphere10.Framework.Tests;

/// <summary>Checks that a sealed block opens unchanged and that everything else is refused before it is decrypted or read.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class ItemSealerTests {
	private const string Purpose = "Tests.Text.v1";
	private const int MaxLength = 1024;

	private static readonly SealingKey Key = new(1, Enumerable.Range(1, 32).Select(value => (byte)value).ToArray());

	[TestCase("")]
	[TestCase("one line")]
	[TestCase("Unicode £ α 世界")]
	public void Block_OpensToWhatWasSealed(string value) {
		// As bytes and as text
		var sealer = Create();
		Assert.That(sealer.TryOpen(sealer.Seal(value), out var opened), Is.True);
		Assert.That(opened, Is.EqualTo(value));
		Assert.That(sealer.TryOpenText(sealer.SealToText(value), out opened), Is.True);
		Assert.That(opened, Is.EqualTo(value));
	}

	[Test]
	public void Block_HasTheDocumentedLayout() {
		// The block is taken apart by hand with the standard primitives, so a misreading shared by Seal and TryOpen would show
		var block = Create().Seal("layout");
		var encryptionKey = HKDF.DeriveKey(HashAlgorithmName.SHA256, SecretOf(1), 32, [], Encoding.UTF8.GetBytes($"Sphere10.ItemSealer.v1\nencryption\n{Purpose}"));
		var checksumKey = HKDF.DeriveKey(HashAlgorithmName.SHA256, SecretOf(1), 32, [], Encoding.UTF8.GetBytes($"Sphere10.ItemSealer.v1\nchecksum\n{Purpose}"));
		Assert.That(block[0], Is.EqualTo(1), "format version");
		Assert.That(block[1], Is.EqualTo(1), "key number");
		Assert.That(block[^32..], Is.EqualTo(HMACSHA256.HashData(checksumKey, block.AsSpan(0, block.Length - 32))), "checksum");

		// The first 16 bytes of content are the counter's own AES block XORed with the start of a gzip stream
		using var aes = Aes.Create();
		aes.Key = encryptionKey;
		var keyStream = aes.EncryptEcb(block.AsSpan(2, 16), PaddingMode.None);
		Assert.That(new[] { (byte)(block[18] ^ keyStream[0]), (byte)(block[19] ^ keyStream[1]) }, Is.EqualTo(new byte[] { 0x1f, 0x8b }), "gzip signature");
	}

	[Test]
	public void SameItemSealedTwice_GivesDifferentBlocks() {
		// Equal blocks would show a reader of two pages that their details are the same
		var sealer = Create();
		Assert.That(sealer.Seal("same"), Is.Not.EqualTo(sealer.Seal("same")));
	}

	[Test]
	public void AnyChangedByte_IsRefusedBeforeTheItemIsRead() {
		// Each byte in turn, the header and the checksum included
		var serializer = new CountingSerializer();
		var sealer = Create(serializer);
		var block = sealer.Seal("change me");
		for (var index = 0; index < block.Length; index++) {
			var changed = (byte[])block.Clone();
			changed[index] ^= 1;
			Assert.That(sealer.TryOpen(changed, out var opened), Is.False, $"byte {index}");
			Assert.That(opened, Is.Null, $"byte {index}");
		}
		Assert.That(serializer.Reads, Is.Zero, "a refused block must not reach the serializer");
	}

	[Test]
	public void PlainChecksumOfAChangedBlock_IsRefused() {
		// Whoever changes a block can compute a checksum without a key, and that must not be enough
		var sealer = Create();
		var forged = sealer.Seal("forge me");
		forged[20] ^= 1;
		SHA256.HashData(forged.AsSpan(0, forged.Length - 32)).CopyTo(forged, forged.Length - 32);
		Assert.That(sealer.TryOpen(forged, out _), Is.False);
	}

	[Test]
	public void ShortenedOrExtendedBlock_IsRefused() {
		// Every length up to the whole block, and one byte more than it
		var sealer = Create();
		var block = sealer.Seal("cut me");
		for (var length = 0; length < block.Length; length++)
			Assert.That(sealer.TryOpen(block.AsSpan(0, length), out _), Is.False, $"length {length}");
		Assert.That(sealer.TryOpen([.. block, 0], out _), Is.False);
	}

	[TestCase(null)]
	[TestCase("")]
	[TestCase("not base64!")]
	[TestCase("AQE=")]
	public void TextThatIsNoBlock_IsRefused(string text) => Assert.That(Create().TryOpenText(text, out _), Is.False);

	[Test]
	public void BlockLongerThanTheLimit_IsNeitherOpenedNorMade() {
		// A genuine block of a sealer with a wider limit is too long for one with a narrower limit
		var noise = Convert.ToHexString(RandomNumberGenerator.GetBytes(MaxLength));
		var wide = new ItemSealer<string>(new StringSerializer(), Purpose, MaxLength * 4, Key);
		var narrow = Create();
		Assert.That(wide.TryOpenText(wide.SealToText(noise), out _), Is.True);
		Assert.That(narrow.TryOpen(wide.Seal(noise), out _), Is.False);
		Assert.That(narrow.TryOpenText(wide.SealToText(noise), out _), Is.False);
		Assert.That(() => narrow.Seal(noise), Throws.InvalidOperationException);
	}

	[Test]
	public void BlockAtTheLimit_IsMadeAndOpened() {
		// The limit is the length of a real block, so one byte less refuses the same item
		var length = Create().Seal("exactly").Length;
		var exact = new ItemSealer<string>(new StringSerializer(), Purpose, length, Key);
		Assert.That(exact.TryOpenText(exact.SealToText("exactly"), out var opened), Is.True);
		Assert.That(opened, Is.EqualTo("exactly"));
		Assert.That(() => new ItemSealer<string>(new StringSerializer(), Purpose, length - 1, Key).Seal("exactly"), Throws.InvalidOperationException);
	}

	[Test]
	public void BlockOfAnotherPurpose_IsRefused() {
		// Both sealers have the same secret
		var other = new ItemSealer<string>(new StringSerializer(), "Tests.Other.v1", MaxLength, Key);
		Assert.That(Create().TryOpen(other.Seal("other"), out _), Is.False);
	}

	[Test]
	public void BlockOfAnotherSecretUnderTheSameNumber_IsRefused()
		=> Assert.That(Create().TryOpen(new ItemSealer<string>(new StringSerializer(), Purpose, MaxLength, SealingKey.Generate(1)).Seal("other"), out _), Is.False);

	[Test]
	public void NewKey_StillOpensBlocksOfTheEarlierOne() {
		// The new key seals, and the earlier key only opens. Without the earlier key its blocks are refused
		var next = SealingKey.Generate(2);
		var earlierBlock = Create().Seal("before");
		var both = new ItemSealer<string>(new StringSerializer(), Purpose, MaxLength, next, Key);
		Assert.That(both.TryOpen(earlierBlock, out var opened), Is.True);
		Assert.That(opened, Is.EqualTo("before"));
		Assert.That(both.Seal("after")[1], Is.EqualTo(2));
		Assert.That(new ItemSealer<string>(new StringSerializer(), Purpose, MaxLength, next).TryOpen(earlierBlock, out _), Is.False);
	}

	[Test]
	public void KeysThatCannotBeUsed_AreRefused() {
		// A short secret, and two secrets under one number
		Assert.That(() => new SealingKey(1, new byte[SealingKey.MinimumSecretLength - 1]), Throws.ArgumentException);
		Assert.That(() => new ItemSealer<string>(new StringSerializer(), Purpose, MaxLength, Key, SealingKey.Generate(1)), Throws.ArgumentException);
	}

	[Test]
	public void KeyKeepsItsOwnCopyOfTheSecret() {
		// The caller erases its bytes after it made the key
		var secret = SecretOf(1);
		var key = new SealingKey(1, secret);
		Array.Clear(secret);
		Assert.That(new ItemSealer<string>(new StringSerializer(), Purpose, MaxLength, key).TryOpen(Create().Seal("copy"), out _), Is.True);
	}

	// The secret of the fixture's key, which the layout test derives its own keys from.
	private static byte[] SecretOf(int first) => Enumerable.Range(first, 32).Select(value => (byte)value).ToArray();

	// A sealer of text with the fixture's purpose, limit and key.
	private static ItemSealer<string> Create(IItemSerializer<string> serializer = null) => new(serializer ?? new StringSerializer(), Purpose, MaxLength, Key);

	#region Inner Types

	/// <summary>Counts how often an item is read.</summary>
	private sealed class CountingSerializer : ItemSerializerBase<string> {
		private readonly StringSerializer _text = new();

		/// <summary>The times an item was read.</summary>
		public int Reads { get; private set; }

		/// <inheritdoc />
		public override long CalculateSize(SerializationContext context, string item) => _text.CalculateSize(context, item);

		/// <inheritdoc />
		public override void Serialize(string item, EndianBinaryWriter writer, SerializationContext context) => _text.Serialize(item, writer, context);

		/// <inheritdoc />
		public override string Deserialize(EndianBinaryReader reader, SerializationContext context) {
			// The count shows that a refused block never came this far
			Reads++;
			return _text.Deserialize(reader, context);
		}
	}

	#endregion
}
