// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using NUnit.Framework;
using Sphere10.Framework.Web.Notion.V3;

namespace Sphere10.Framework.Web.Notion.Tests.V3;

/// <summary>
/// <see cref="NotionFileUrl"/> tells the files Notion hosts from everything else and recovers the stable source that Notion signs.
/// The cases are those of react-notion-x.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.All)]
public class NotionFileUrlTests {

	private const string LegacySource = "https://s3-us-west-2.amazonaws.com/secure.notion-static.com/file-id/image.png";
	private const string AttachmentSource = "attachment:file-id:image.png";

	/// <summary>A stable source is returned as it is, and a temporary address or a proxy's address gives the source inside it.</summary>
	[TestCase(AttachmentSource, AttachmentSource)]
	[TestCase(LegacySource, LegacySource)]
	[TestCase(LegacySource + "?X-Amz-Credential=credential&X-Amz-Signature=signature", LegacySource)]
	[TestCase("https://prod-files-secure.s3.us-west-2.amazonaws.com/file-id/image.png", "https://prod-files-secure.s3.us-west-2.amazonaws.com/file-id/image.png")]
	[TestCase(
		"https://file.notion.com/f/f/space-id/file-id/image.png?table=block&id=block-id&spaceId=space-id&expirationTimestamp=4102444800000&signature=signature",
		AttachmentSource
	)]
	[TestCase("https://file.notion.so/f/f/space-id/file-id/image.png?signature=test", AttachmentSource)]
	[TestCase("https://img.notionusercontent.com/s3/prod-files-secure%2Fspace-id%2Ffile-id%2Fimage.png/size/w=2000?exp=4102444800&sig=fresh", AttachmentSource)]
	[TestCase("https://app.notion.com/image/attachment%3Afile-id%3Aimage.png?table=block&id=block-id&cache=v2", AttachmentSource)]
	[TestCase(
		"https://www.notion.so/image/https%3A%2F%2Fs3-us-west-2.amazonaws.com%2Fsecure.notion-static.com%2Ffile-id%2Fimage.png?table=block&id=block-id&cache=v2",
		LegacySource
	)]
	public void AFileNotionHostsHasAStableSource(string url, string expected)
		=> Assert.That(NotionFileUrl.GetStableSource(url), Is.EqualTo(expected));

	/// <summary>An image on another site, an address that needs no signing and text that is no address have no stable source.</summary>
	[TestCase("https://images.unsplash.com/image.jpg")]
	[TestCase("https://img.notionusercontent.com/s3/prod-files-secure/image.jpg")]
	[TestCase("https://github.com/favicon.ico")]
	[TestCase("https://www.notion.so/images/page-cover/met_william_morris_1877.jpg")]
	[TestCase("/images/page-cover/met_william_morris_1877.jpg")]
	[TestCase("🔥")]
	[TestCase("")]
	[TestCase(null)]
	public void AnythingElseHasNoStableSource(string url)
		=> Assert.That(NotionFileUrl.GetStableSource(url), Is.Null);

	/// <summary>Notion's site is recognised under both of its domains and their subdomains, and nothing that merely ends alike.</summary>
	[TestCase("notion.so", true)]
	[TestCase("www.notion.so", true)]
	[TestCase("app.notion.com", true)]
	[TestCase("NOTION.COM", true)]
	[TestCase("notnotion.so", false)]
	[TestCase("notion.so.example.com", false)]
	public void NotionsOwnHostsAreRecognised(string host, bool expected)
		=> Assert.That(NotionFileUrl.IsNotionHost(host), Is.EqualTo(expected));
}
