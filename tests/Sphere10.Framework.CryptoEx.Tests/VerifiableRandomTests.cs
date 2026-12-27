// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Linq;
using NUnit.Framework;

namespace Sphere10.Framework.CryptoEx.Tests;

[TestFixture]
public class VerifiableRandomTests {

	[Test]
	public void Integration(
		[Values(DSS.ECDSA_SECP256k1, DSS.ECDSA_SECP384R1, DSS.ECDSA_SECP521R1, DSS.ECDSA_SECT283K1, DSS.PQC_WAMS, DSS.PQC_WAMSSharp)]
		DSS dss,

		[Values(CHF.SHA2_256, CHF.SHA2_512, CHF.SHA3_256, CHF.Blake2b_256, CHF.Blake2b_128)]
		CHF chf,

		[Values(0UL, 1UL, 111UL)]
		ulong nonce,

		[Values(32, 256, 1024)]
		int seedLen
	) {
		var rng = new Random(31337);
		var seed = rng.NextBytes(seedLen);

		var privateKey = Signers.GeneratePrivateKey(dss);
		var publicKey = Signers.DerivePublicKey(dss, privateKey, nonce);


		// Generate 1MB of random bytes using private key
		var sourceGenerator = new VerfiableRandom(chf, dss, seed, privateKey, nonce);
		var sourceBytes = sourceGenerator.NextBytes(1048576);

		// Re-generate 1mb of random bytes using public key
		var verifierGenerator = new VerfiableRandom(chf, dss, seed, publicKey, sourceGenerator.VRFProof);
		var destBytes = verifierGenerator.NextBytes(1048576);

		// Ensure bytes generated same
		Assert.That(destBytes, Is.EqualTo(sourceBytes).Using(ByteArrayEqualityComparer.Instance));

		// The bytes are random: the mean of a megabyte of uniform bytes is 127.5 with a standard deviation of 0.072, so a band of one is
		// about 14 deviations, and the 256 byte counts pass a chi-square test of 255 degrees of freedom at a bound of 400, which a uniform
		// source exceeds about once in sixty million runs. The keys and ECDSA signatures are random each run, so the bounds, not the
		// bytes, keep the test repeatable
		var counts = new long[256];
		foreach (var value in sourceBytes)
			counts[value]++;
		var mean = sourceBytes.Sum(value => (double)value) / sourceBytes.Length;
		Assert.That(mean, Is.EqualTo(127.5).Within(1.0), "The mean of the random bytes");
		var expected = sourceBytes.Length / 256.0;
		var chiSquare = counts.Sum(count => (count - expected) * (count - expected) / expected);
		Assert.That(chiSquare, Is.LessThan(400.0), "The chi-square statistic of the 256 byte counts");
	}


		[Test]
	public void IntegrationFails(
		[Values(DSS.ECDSA_SECP256k1, DSS.ECDSA_SECP384R1, DSS.ECDSA_SECP521R1, DSS.ECDSA_SECT283K1, DSS.PQC_WAMS, DSS.PQC_WAMSSharp)]
		DSS dss,

		[Values(CHF.SHA2_256, CHF.SHA2_512, CHF.SHA3_256, CHF.Blake2b_256, CHF.Blake2b_128)]
		CHF chf,

		[Values(0UL, 1UL, 111UL)]
		ulong nonce,

		[Values(32, 256, 1024)]
		int seedLen
	) {
		var rng = new Random(31337);
		var seed = rng.NextBytes(seedLen);

		var privateKey = Signers.GeneratePrivateKey(dss);
		var publicKey = Signers.DerivePublicKey(dss, privateKey, nonce);


		var sourceGenerator = new VerfiableRandom(chf, dss, seed, privateKey, nonce);
		
		// vary a seed byte randomly (try every index)
		var badSeed = Tools.Array.Clone(sourceGenerator.VRFSeed);
		for (var i = 0; i < seed.Length; i++) {
			while ((badSeed[i] = rng.NextByte()) == sourceGenerator.VRFSeed[i]);
			Assert.That(() => new VerfiableRandom(chf, dss, badSeed, publicKey, sourceGenerator.VRFProof), Throws.InvalidOperationException);
		}

		// vary proof byte randomly (try every index)
		var badProof = Tools.Array.Clone(sourceGenerator.VRFProof);
		for (var i = 0; i < sourceGenerator.VRFProof.Length; i++) {
			while ((badProof[i] = rng.NextByte()) == sourceGenerator.VRFProof[i]);
			Assert.That(() => new VerfiableRandom(chf, dss, sourceGenerator.VRFSeed, publicKey, badProof), Throws.InvalidOperationException);
		}
		
	}
}

