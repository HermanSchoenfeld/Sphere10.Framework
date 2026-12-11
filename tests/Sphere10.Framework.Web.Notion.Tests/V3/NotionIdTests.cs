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
/// <see cref="NotionId"/> finds the ID in what a person copies from Notion and converts between its two forms. The cases are those of
/// react-notion-x.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.All)]
public class NotionIdTests {

	/// <summary>An ID is found bare, at the end of a page's address and before a query, and returned with dashes.</summary>
	[TestCase("267c0d1f1df8457f9b5c8f7efca16d83", "267c0d1f-1df8-457f-9b5c-8f7efca16d83")]
	[TestCase("Twitter-Automation-Tool-267c0d1f1df8457f9b5c8f7efca16d83", "267c0d1f-1df8-457f-9b5c-8f7efca16d83")]
	[TestCase("www.notion.so/saasifysh/Twitter-Automation-Tool-267c0d1f1df8457f9b5c8f7efca16d83", "267c0d1f-1df8-457f-9b5c-8f7efca16d83")]
	[TestCase("www.notion.so/saasifysh/Twitter-Automation-Tool-267c0d1f1df8457f9b5c8f7efca16d83?foo=bar&bar=foo", "267c0d1f-1df8-457f-9b5c-8f7efca16d83")]
	[TestCase("https://www.notion.so/saasifysh/Standalone-Notion-Hosting-717a3608b1874cc5bafb5b9680b53395", "717a3608-b187-4cc5-bafb-5b9680b53395")]
	[TestCase("Standalone-Notion-Hosting-717a3608b1874cc5bafb5b9680b53395?foo", "717a3608-b187-4cc5-bafb-5b9680b53395")]
	[TestCase("-717a3608b1874cc5bafb5b9680b53395", "717a3608-b187-4cc5-bafb-5b9680b53395")]
	[TestCase("717a3608b1874cc5bafb5b9680b53395?", "717a3608-b187-4cc5-bafb-5b9680b53395")]
	[TestCase("e5a735e3-3baa-458b-9889-93b55a54ee54", "e5a735e3-3baa-458b-9889-93b55a54ee54")]
	[TestCase("about-e5a735e3-3baa-458b-9889-93b55a54ee54", "e5a735e3-3baa-458b-9889-93b55a54ee54")]
	[TestCase(".com/about-e5a735e3-3baa-458b-9889-93b55a54ee54", "e5a735e3-3baa-458b-9889-93b55a54ee54")]
	[TestCase("About-d9ae0c6e7cad49a78e21d240cf2e3d04", "d9ae0c6e-7cad-49a7-8e21-d240cf2e3d04")]
	public void ParseFindsTheIdAndAddsItsDashes(string text, string expected)
		=> Assert.That(NotionId.Parse(text), Is.EqualTo(expected));

	/// <summary>Text without a whole lower-case ID has none: upper case, too short, too long, broken by another character, or only in a query.</summary>
	[TestCase("717A3608b1874CC5bafb5b9680b53395")]
	[TestCase("717A36")]
	[TestCase("")]
	[TestCase(null)]
	[TestCase("notion.so/saasifysh/Twitter-Automation-Tool-267c0d1f1df8457f9b5c8f7efca16d83abc")]
	[TestCase("a267c0d1f1df8457f9b5c8f7efca16d83")]
	[TestCase("267c0d1f1df8457f9b5c8f7efca16d83a")]
	[TestCase("267c0d1f1%f8457f9b5c8f7efca16d83")]
	[TestCase("Twitter-Automation-Tool")]
	[TestCase("fde5ac74-eea3-4527-8f00-4482710e1af")]
	[TestCase("https://www.notion.so/Recipes?p=717a3608b1874cc5bafb5b9680b53395")]
	public void ParseReturnsNullWithoutAnId(string text)
		=> Assert.That(NotionId.Parse(text), Is.Null);

	/// <summary>The two forms convert into each other.</summary>
	[Test]
	public void TheTwoFormsConvertIntoEachOther() {
		Assert.That(NotionId.ToUuid("267c0d1f1df8457f9b5c8f7efca16d83"), Is.EqualTo("267c0d1f-1df8-457f-9b5c-8f7efca16d83"));
		Assert.That(NotionId.ToCompact("267c0d1f-1df8-457f-9b5c-8f7efca16d83"), Is.EqualTo("267c0d1f1df8457f9b5c8f7efca16d83"));
	}

	/// <summary>Only 32 digits can be given dashes.</summary>
	[Test]
	public void ToUuidRejectsAnIdOfTheWrongLength()
		=> Assert.That(() => NotionId.ToUuid("267c0d1f"), Throws.ArgumentException);
}
