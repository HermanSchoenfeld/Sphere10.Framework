// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using NUnit.Framework;
using Sphere10.Framework.Web.Notion.V1;

namespace Sphere10.Framework.Web.Notion.Tests.V1;

/// <summary>
/// <see cref="NotionWebhookSignature"/> signs a request body with HMAC-SHA256 under the verification token and accepts only that signature. The
/// body, token and digest are the second test case of RFC 4231.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.All)]
public class NotionWebhookSignatureTests {
	// The key and data of RFC 4231 test case 2, and its HMAC-SHA256 with the prefix Notion writes
	private const string Token = "Jefe";
	private const string Body = "what do ya want for nothing?";
	private const string Signature = "sha256=5bdcc146bf60754e6a042426089575c75a003f089d2739839dec58b964ec3843";

	/// <summary>A body is signed as the prefix and the lower-case hex of its HMAC-SHA256.</summary>
	[Test]
	public void SignPayloadWritesThePrefixedDigest()
		=> Assert.That(NotionWebhookSignature.SignPayload(Body, Token), Is.EqualTo(Signature));

	/// <summary>The signature of a body under its token is accepted, in either case of its hex digits.</summary>
	[Test]
	public void VerifySignatureAcceptsTheSignatureOfTheBody() {
		// Notion writes lower case, and upper case names the same digest
		Assert.That(NotionWebhookSignature.VerifySignature(Body, Signature, Token), Is.True);
		Assert.That(NotionWebhookSignature.VerifySignature(Body, "sha256=" + Signature[7..].ToUpperInvariant(), Token), Is.True);
	}

	/// <summary>Another body, another token, another scheme, a shortened digest and missing input are all refused without an exception.</summary>
	[TestCase(Body + " ", Signature, Token)]
	[TestCase(Body, Signature, "jefe")]
	[TestCase(Body, "sha1=5bdcc146bf60754e6a042426089575c75a003f089d2739839dec58b964ec3843", Token)]
	[TestCase(Body, "sha256=5bdcc146bf60754e6a042426089575c75a003f089d2739839dec58b964ec38", Token)]
	[TestCase(Body, "sha256=not-hex", Token)]
	[TestCase(Body, "", Token)]
	[TestCase(Body, Signature, "")]
	[TestCase(null, Signature, Token)]
	public void VerifySignatureRefusesEverythingElse(string body, string signature, string token)
		=> Assert.That(NotionWebhookSignature.VerifySignature(body, signature, token), Is.False);
}
