// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Text;
using NUnit.Framework;

namespace Sphere10.Framework.Tests;

[TestFixture, Parallelizable(ParallelScope.Children)]
public class CryptoToolTests {
	[TestCase("abc", "abc", true)]
	[TestCase("abc", "xbc", false)]
	[TestCase("abc", "abx", false)]
	[TestCase("abc", "abcd", false)]
	[TestCase("", "", true)]
	public void FixedTimeEqualsChecksCompleteByteSequences(string left, string right, bool expected)
		=> Assert.That(Tools.Crypto.FixedTimeEquals(Encoding.UTF8.GetBytes(left), Encoding.UTF8.GetBytes(right)), Is.EqualTo(expected));

	/// <summary>The HMAC of each supported hash function matches the first two test cases of RFC 2202 (SHA-1) and RFC 4231 (SHA-2).</summary>
	[TestCase(CHF.SHA1_160, "0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b", "Hi There", "b617318655057264e28bc0b6fb378c8ef146be00")]
	[TestCase(CHF.SHA1_160, "4a656665", "what do ya want for nothing?", "effcdf6ae5eb2fa2d27416d5f184df9c259a7c79")]
	[TestCase(CHF.SHA2_256, "0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b", "Hi There", "b0344c61d8db38535ca8afceaf0bf12b881dc200c9833da726e9376c2e32cff7")]
	[TestCase(CHF.SHA2_256, "4a656665", "what do ya want for nothing?", "5bdcc146bf60754e6a042426089575c75a003f089d2739839dec58b964ec3843")]
	[TestCase(CHF.SHA2_384, "0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b", "Hi There",
		"afd03944d84895626b0825f4ab46907f15f9dadbe4101ec682aa034c7cebc59cfaea9ea9076ede7f4af152e8b2fa9cb6")]
	[TestCase(CHF.SHA2_384, "4a656665", "what do ya want for nothing?",
		"af45d2e376484031617f78d2b58a6b1b9c7ef464f5a01b47e42ec3736322445e8e2240ca5e69e2c78b3239ecfab21649")]
	[TestCase(CHF.SHA2_512, "0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b", "Hi There",
		"87aa7cdea5ef619d4ff0b4241a1d6cb02379f4e2ce4ec2787ad0b30545e17cdedaa833b7d6b8a702038b274eaea3f4e4be9d914eeb61f1702e696c203a126854")]
	[TestCase(CHF.SHA2_512, "4a656665", "what do ya want for nothing?",
		"164b7a7bfcf819e2e395fbe73b56e0a387bd64222e831fd610270cd7ea2505549758bf75c05a994a6d034f65f8f0e6fdcaeab1a34d4a6b4b636e070a38bce737")]
	public void HMACMatchesItsPublishedTestVectors(CHF algorithm, string keyHex, string data, string expectedHex) {
		// The array form and the form that writes into the caller's span give the same code
		var key = Convert.FromHexString(keyHex);
		var message = Encoding.ASCII.GetBytes(data);
		var expected = Convert.FromHexString(expectedHex);
		Assert.That(Tools.Crypto.HMAC(algorithm, key, message), Is.EqualTo(expected));
		var destination = new byte[Tools.Crypto.GetHMACSizeBytes(algorithm)];
		Tools.Crypto.HMAC(algorithm, key, message, destination);
		Assert.That(destination, Is.EqualTo(expected));
	}

	/// <summary>A hash function that .NET computes no HMAC for is refused, as is a destination of another length than the code.</summary>
	[Test]
	public void HMACRefusesWhatItCannotCompute() {
		// Blake2b has a keyed mode of its own and no HMAC here
		Assert.That(() => Tools.Crypto.HMAC(CHF.Blake2b_256, [1], [2]), Throws.InstanceOf<NotSupportedException>());
		Assert.That(() => Tools.Crypto.GetHMACSizeBytes(CHF.Blake2b_256), Throws.InstanceOf<NotSupportedException>());
		Assert.That(() => Tools.Crypto.HMAC(CHF.SHA2_256, [1], [2], new byte[31]), Throws.InstanceOf<ArgumentException>());
	}
}
