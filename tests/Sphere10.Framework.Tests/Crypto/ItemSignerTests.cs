// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Linq;
using NUnit.Framework;

namespace Sphere10.Framework.Tests;

/// <summary>
/// Tests of <see cref="ItemSigner{TItem}"/> and <see cref="SignedItem{T}"/> over WAMS#, a scheme that salts the message itself. Such a
/// scheme signs the serialized item, since a hash of the item taken before the salt would carry its collisions into the signature.
/// </summary>
[TestFixture]
public class ItemSignerTests {

	private static readonly byte[] Secret = Enumerable.Range(0, 32).Select(value => (byte)value).ToArray();

	/// <summary>
	/// Checks that an item signer refuses a digestor that hashes the item for a scheme that salts the message itself, whatever the length of
	/// the hash, through either constructor.
	/// </summary>
	[Test]
	public void Constructor_SaltingSchemeWithHashingDigestor_Throws([Values(CHF.Blake2b_128, CHF.SHA2_256, CHF.SHA2_512)] CHF chf) {
		// Build item signers over WAMS# with a digestor that hashes the item
		var serializer = ItemSerializer<string>.Default;
		Assert.That(() => new ItemSigner<string>(new ItemDigestor<string>(chf, serializer), DSS.PQC_WAMSSharp),
			Throws.ArgumentException.With.Property(nameof(System.ArgumentException.ParamName)).EqualTo("digestor"), "The digestor constructor");
		Assert.That(() => new ItemSigner<string>(serializer, chf, DSS.PQC_WAMSSharp), Throws.ArgumentException, "The hash function constructor");
	}

	/// <summary>
	/// Checks that an item signer over a scheme that salts the message signs the serialized item itself when its digestor leaves the item as
	/// it is, and that the signature verifies the item and no other.
	/// </summary>
	[Test]
	public void Sign_SaltingSchemeWithConcatBytes_SignsTheSerializedItem() {
		// Sign an item through the item signer
		var serializer = ItemSerializer<string>.Default;
		var signer = new ItemSigner<string>(serializer, CHF.ConcatBytes, DSS.PQC_WAMSSharp);
		var scheme = signer.DigitalSignatureScheme;
		var privateKey = scheme.CreatePrivateKey(Secret);
		var publicKey = scheme.DerivePublicKey(privateKey, 1);
		var signature = signer.Sign("Pay Bob $10", privateKey, 1);

		// It is the scheme's signature of the serialized item, and verifies that item only
		var serialized = serializer.SerializeToBytes("Pay Bob $10", Endianness.LittleEndian);
		Assert.That(signature, Is.EqualTo(scheme.SignDigest(privateKey, serialized, 1)), "The signature is not that of the serialized item");
		Assert.That(signer.Verify("Pay Bob $10", publicKey, signature), Is.True, "The signature did not verify the item");
		Assert.That(signer.Verify("Pay Mallory $10,000", publicKey, signature), Is.False, "The signature verified another item");
	}

	/// <summary>Checks that an item signed over WAMS# with the item left as it is verifies as a signed item, and that an altered item does not.</summary>
	[Test]
	public void AsSignedItem_SaltingSchemeWithConcatBytes_Verifies() {
		// Sign an item as a signed item with the bytes of a private key
		var serializer = ItemSerializer<string>.Default;
		var scheme = Signers.Create(DSS.PQC_WAMSSharp);
		var privateKey = scheme.CreatePrivateKey(Secret);
		var publicKey = scheme.DerivePublicKey(privateKey, 2).RawBytes;
		var signed = "Pay Bob $10".AsSignedItem(serializer, CHF.ConcatBytes, DSS.PQC_WAMSSharp, privateKey.RawBytes, 2);

		// It verifies, and stops verifying once its item changes
		Assert.That(signed.Verify(serializer, CHF.ConcatBytes, DSS.PQC_WAMSSharp, publicKey), Is.True, "The signed item did not verify");
		Assert.That((signed with { Item = "Pay Mallory $10,000" }).Verify(serializer, CHF.ConcatBytes, DSS.PQC_WAMSSharp, publicKey), Is.False,
			"The signed item verified with another item");
	}

}
