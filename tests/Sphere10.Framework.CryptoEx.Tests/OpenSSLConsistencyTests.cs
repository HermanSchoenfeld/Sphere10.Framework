// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Ugochukwu Mmaduekwe, Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections;
using System.Diagnostics;
using System.Linq;
using NUnit.Framework;
using Sphere10.Framework.CryptoEx.EC;
using System.Text;
using Tools;
using System.IO;
namespace Sphere10.Framework.CryptoEx.Tests;

[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class OpenSSLConsistencyTests {

	/// <summary>The text that PascalOpenSSL prints for a signature that it decodes and finds invalid.</summary>
	private const string InvalidSignatureOutput = "False";

	/// <summary>The text that PascalOpenSSL prints for a signature that it cannot decode.</summary>
	private const string UndecodableSignatureOutput = "Exception: DER Signature Decoding Failed";

	private string _pascalOpenSSLFolder;
	private string _pascalOpenSslFilePath;

	[OneTimeSetUp]
	public void Init() {
		// extract the needed Binaries (OpenSSL dlls and PascalOpenSSL.exe) and assign path to variable below
		_pascalOpenSSLFolder = Tools.FileSystem.GetTempEmptyDirectory(true);
		Tools.FileSystem.AppendAllBytes(Path.Combine(_pascalOpenSSLFolder, "libcrypto-1_1.dll"), Properties.Resource.libcrypto_1_1_dll);
		Tools.FileSystem.AppendAllBytes(Path.Combine(_pascalOpenSSLFolder, "libcrypto-1_1-x64.dll"), Properties.Resource.libcrypto_1_1_x64_dll);
		Tools.FileSystem.AppendAllBytes(Path.Combine(_pascalOpenSSLFolder, "PascalOpenSSL.exe"), Properties.Resource.PascalOpenSSL_exe);
		_pascalOpenSslFilePath = Path.Combine(_pascalOpenSSLFolder, "PascalOpenSSL.exe");
	}

	[OneTimeTearDown]
	public void Cleanup() {
		// Delete the extracted resources here
		Tools.FileSystem.DeleteDirectory(_pascalOpenSSLFolder);
	}

	[SetUp]
	public void InitTest() {
		Assume.That(Environment.GetEnvironmentVariable("GITHUB_ACTIONS"), Is.Not.EqualTo("true"), "Test skipped in GitHub Actions.");
		Assume.That(Environment.OSVersion.Platform, Is.EqualTo(PlatformID.Win32NT), "Test skipped on non-Windows platforms.");
	}

	private string CallPascalOpenSSL(string[] args) {
		var startInfo = new ProcessStartInfo {
			FileName = _pascalOpenSslFilePath,
			UseShellExecute = false,
			Arguments = string.Join(" ", args),
			CreateNoWindow = true,
			RedirectStandardOutput = true
		};

		using (var process = Process.Start(startInfo)) {
			process?.WaitForExit();
			using (var reader = process?.StandardOutput) {
				var result = reader?.ReadToEnd();
				return result?.Trim();
			}
		}
	}

	private static string RandomString(int length) {
		var rng = new Random(31337);
		const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
		return new string(Enumerable.Repeat(chars, length)
			.Select(s => s[rng.Next(s.Length)]).ToArray());
	}


	/// <summary>Checks that the scheme verifies the low-S form of OpenSSL signatures over SHA2-256 and SHA2-512 digests.</summary>
	[Test]
	public void TestThatWeCanVerifyOpenSSLSignatures([Values] ECDSAKeyType keyType, [Values(CHF.SHA2_256, CHF.SHA2_512)] CHF digestCHF, [Range(1, 100)] int seed) {
		// Create a key and the digest of a message
		var rng = new Random(seed * 31337);
		var ecdsa = new ECDSA(keyType, digestCHF);
		var secret = Crypto.GenerateCryptographicallyRandomBytes(rng.Next(5, 64));
		var privateKey = ecdsa.GeneratePrivateKey(secret);
		var privateKeyAsHex = privateKey.Parameters.D.ToByteArray().ToHexString(true);
		var publicKey = ecdsa.DerivePublicKey(privateKey);
		var curveName = Enum.GetName(typeof(ECDSAKeyType), keyType);
		var message = Encoding.ASCII.GetBytes(RandomString(rng.Next(1, 1000)));
		var messageDigest = Hashers.Hash(digestCHF, message).ToHexString(true);
		var order = privateKey.Parameters.Parameters.Curve.Order;

		// Have OpenSSL sign the digest
		string[] args = {
			"-operationtype SIGN",
			$"-curvetype {curveName}",
			$"-messagedigest {messageDigest}",
			$"-privatekey {privateKeyAsHex}"
		};
		var sig = CallPascalOpenSSL(args).ToHexByteArray();

		// OpenSSL doesn't take into account the "LowS fix" to resolve signature malleability so we account for it here
		sig = ECDSATests.CanonicalizeSig(order, sig);
		Assert.That(ecdsa.VerifyDigest(sig, messageDigest.ToHexByteArray(), publicKey), Is.True);
	}

	/// <summary>Checks that OpenSSL verifies the scheme's signatures over SHA2-256 and SHA2-512 digests.</summary>
	[Test]
	public void TestThatOpenSSLCanVerifyOurSignatures([Values] ECDSAKeyType keyType, [Values(CHF.SHA2_256, CHF.SHA2_512)] CHF digestCHF, [Range(1, 100)] int seed) {
		// Sign the digest of a message
		var rng = new Random(seed * 31337);
		var ecdsa = new ECDSA(keyType, digestCHF);
		var secret = Crypto.GenerateCryptographicallyRandomBytes(rng.Next(5, 64));
		var privateKey = ecdsa.GeneratePrivateKey(secret);
		var publicKeyPoint = ecdsa.DerivePublicKey(privateKey).Parameters.Q;
		var xCoord = publicKeyPoint.AffineXCoord.ToBigInteger().ToByteArray().ToHexString(true);
		var yCoord = publicKeyPoint.AffineYCoord.ToBigInteger().ToByteArray().ToHexString(true);
		var curveName = Enum.GetName(typeof(ECDSAKeyType), keyType);
		var message = Encoding.ASCII.GetBytes(RandomString(rng.Next(1, 1000)));
		var messageDigest = Hashers.Hash(digestCHF, message);
		var messageDigestAsHex = messageDigest.ToHexString(true);
		var derSig = ecdsa.SignDigest(privateKey, messageDigest).ToHexString(true);

		// Have OpenSSL verify the signature
		string[] args = {
			"-operationtype VERIFY",
			$"-curvetype {curveName}",
			$"-messagedigest {messageDigestAsHex}",
			$"-xCoord {xCoord}",
			$"-yCoord {yCoord}",
			$"-derSig {derSig}",
		};
		var isValidSig = CallPascalOpenSSL(args);
		Assert.That(isValidSig.ToBool(), Is.True);
	}


	/// <summary>Checks that OpenSSL refuses a signature of the scheme once one of its bits is inverted.</summary>
	[Test]
	public void TestThatOpenSSLDoesNotVerifyBadSignatures([Values] ECDSAKeyType keyType, [Range(1, 100)] int seed) {
		// Sign the digest of a message
		var rng = new Random(seed * 31337);
		var ecdsa = new ECDSA(keyType);
		var secret = Crypto.GenerateCryptographicallyRandomBytes(rng.Next(5, 64));
		var privateKey = ecdsa.GeneratePrivateKey(secret);
		var publicKeyPoint = ecdsa.DerivePublicKey(privateKey).Parameters.Q;
		var xCoord = publicKeyPoint.AffineXCoord.ToBigInteger().ToByteArray().ToHexString(true);
		var yCoord = publicKeyPoint.AffineYCoord.ToBigInteger().ToByteArray().ToHexString(true);
		var curveName = Enum.GetName(typeof(ECDSAKeyType), keyType);
		var message = Encoding.ASCII.GetBytes(RandomString(rng.Next(1, 1000)));
		var messageDigest = Hashers.Hash(CHF.SHA2_256, message);
		var messageDigestAsHex = messageDigest.ToHexString(true);
		var badDerSig = ecdsa.SignDigest(privateKey, messageDigest); // so far signature is good

		// Invert a random bit of the signature
		var bitArray = new BitArray(badDerSig);
		var index = rng.Next(0, bitArray.Length);
		bitArray[index] = !bitArray[index];
		bitArray.CopyTo(badDerSig, 0);

		// Have OpenSSL verify the damaged signature, which it either cannot decode or finds invalid
		string[] args = {
			"-operationtype VERIFY",
			$"-curvetype {curveName}",
			$"-messagedigest {messageDigestAsHex}",
			$"-xCoord {xCoord}",
			$"-yCoord {yCoord}",
			$"-derSig {badDerSig.ToHexString(true)}",
		};
		var output = CallPascalOpenSSL(args);
		Assert.That(output, Is.EqualTo(InvalidSignatureOutput).Or.EqualTo(UndecodableSignatureOutput));
	}
}

