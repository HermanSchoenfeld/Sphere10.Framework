// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Sphere10.Framework.Web.Notion.V1;

namespace Sphere10.Framework.Web.Notion.Tests.V1;

/// <summary>
/// A <see cref="TabBlockRequest"/> is written as Notion's native tabs: each child paragraph is one tab, whose text and icon are the
/// label and whose own children are the panel.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.All)]
public class TabBlockRequestTests {

	/// <summary>The label paragraph keeps its icon and its panel content under the tab block.</summary>
	[Test]
	public void ATabIsWrittenAsALabelParagraphWithItsIconAndPanel() {
		// One tab labelled "Overview" with an emoji, and one paragraph in its panel.
		var request = new TabBlockRequest {
			Tab = new() {
				Children = [new ParagraphBlockRequest {
					Paragraph = new() {
						RichText = [new RichTextText { Text = new() { Content = "Overview" } }],
						Icon = new EmojiPageIconRequest { Emoji = "\U0001F4CB" },
						Children = [new ParagraphBlockRequest { Paragraph = new() { RichText = [new RichTextText { Text = new() { Content = "Panel content" } }] } }]
					}
				}]
			}
		};
		var json = JObject.Parse(JsonConvert.SerializeObject(request));

		// The block is a tab, its child a paragraph with the icon, and the panel sits below the label.
		Assert.That((string)json["type"], Is.EqualTo("tab"));
		Assert.That((string)json.SelectToken("tab.children[0].type"), Is.EqualTo("paragraph"));
		Assert.That((string)json.SelectToken("tab.children[0].paragraph.icon.emoji"), Is.EqualTo("\U0001F4CB"));
		Assert.That((string)json.SelectToken("tab.children[0].paragraph.children[0].paragraph.rich_text[0].text.content"), Is.EqualTo("Panel content"));
	}
}
