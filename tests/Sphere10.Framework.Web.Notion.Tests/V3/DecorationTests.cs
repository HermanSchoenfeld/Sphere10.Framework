// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Sphere10.Framework.Web.Notion.V3;

namespace Sphere10.Framework.Web.Notion.Tests.V3;

/// <summary>
/// Text of the private API is arrays of runs, each its text and formats. <see cref="Decoration"/> and <see cref="PropertyMap"/> read
/// that form, tolerate the irregular values Notion sends for a few properties, and write the form back.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.All)]
public class DecorationTests {

	/// <summary>A plain run has its text and no formats.</summary>
	[Test]
	public void APlainRunHasNoFormats() {
		var run = JsonConvert.DeserializeObject<Decoration>("""["Hello"]""");
		Assert.That(run.Text, Is.EqualTo("Hello"));
		Assert.That(run.Formats, Is.Empty);
	}

	/// <summary>Each format is read as its kind, and with its value when it has one.</summary>
	[Test]
	public void AFormattedRunHasEachFormatWithItsValue() {
		// A bold link in a colour.
		var run = JsonConvert.DeserializeObject<Decoration>("""["Sphere 10", [["b"], ["a", "https://sphere10.com"], ["h", "red"]]]""");
		Assert.That(run.Text, Is.EqualTo("Sphere 10"));
		Assert.That(run.Formats.Select(format => format.Type), Is.EqualTo(new[] { DecorationType.Bold, DecorationType.Link, DecorationType.Color }));

		// The bold has no value, the link has its address.
		Assert.That(run.FindFormat(DecorationType.Bold).Value, Is.Null);
		Assert.That(run.FindFormat(DecorationType.Link).Text, Is.EqualTo("https://sphere10.com"));
		Assert.That(run.FindFormat(DecorationType.Italic), Is.Null);
	}

	/// <summary>A date mention keeps its object, which reads as a <see cref="FormattedDate"/>.</summary>
	[Test]
	public void ADateMentionKeepsItsDate() {
		var run = JsonConvert.DeserializeObject<Decoration>("""["‣", [["d", { "type": "daterange", "start_date": "2026-12-01", "end_date": "2026-12-11" }]]]""");
		Assert.That(run.IsPlaceholder, Is.True);
		var date = run.FindFormat(DecorationType.Date).Value.ToObject<FormattedDate>();
		Assert.That(date.Type, Is.EqualTo("daterange"));
		Assert.That(date.StartDate, Is.EqualTo("2026-12-01"));
		Assert.That(date.EndDate, Is.EqualTo("2026-12-11"));
	}

	/// <summary>A run is written in the form it was read from, with the formats left out of a plain run.</summary>
	[TestCase("""["Hello"]""")]
	[TestCase("""["Sphere 10",[["b"],["a","https://sphere10.com"]]]""")]
	[TestCase("""["‣",[["p","267c0d1f-1df8-457f-9b5c-8f7efca16d83"]]]""")]
	public void ARunIsWrittenAsItWasRead(string json)
		=> Assert.That(JsonConvert.SerializeObject(JsonConvert.DeserializeObject<Decoration>(json)), Is.EqualTo(json));

	/// <summary>The properties of a block are read by name, and the text of one is its runs joined without formatting or mentions.</summary>
	[Test]
	public void APropertyMapReadsEachPropertyAsItsRuns() {
		// A title of three runs, the middle one a mention of a page.
		var properties = JsonConvert.DeserializeObject<PropertyMap>(
			"""{ "title": [["See "], ["‣", [["p", "267c0d1f-1df8-457f-9b5c-8f7efca16d83"]]], ["for more", [["i"]]]], "source": [["https://example.com/a.png"]] }"""
		);
		Assert.That(properties[PropertyMap.Title], Has.Length.EqualTo(3));
		Assert.That(properties.GetText(PropertyMap.Title), Is.EqualTo("See for more"));
		Assert.That(properties.GetText(PropertyMap.Source), Is.EqualTo("https://example.com/a.png"));

		// A property the block does not have is empty text.
		Assert.That(properties.GetText(PropertyMap.Caption), Is.Empty);
	}

	/// <summary>A property that is not an array of runs, which Notion sends now and then, still loads as one run of its text.</summary>
	[Test]
	public void APropertyInAnotherFormIsReadAsOneRun() {
		var properties = JsonConvert.DeserializeObject<PropertyMap>("""{ "size": "1605.6KB", "count": 3, "missing": null, "odd": ["text only"] }""");
		Assert.That(properties.GetText("size"), Is.EqualTo("1605.6KB"));
		Assert.That(properties.GetText("count"), Is.EqualTo("3"));
		Assert.That(properties["missing"], Is.Empty);
		Assert.That(properties.GetText("odd"), Is.EqualTo("text only"));
	}

	/// <summary>A property map is written as an object of arrays of runs.</summary>
	[Test]
	public void APropertyMapIsWrittenAsItWasRead() {
		var json = """{"title":[["Lacinato kale",[["b"]]],[" is a kale"]],"checked":[["Yes"]]}""";
		var written = JsonConvert.SerializeObject(JsonConvert.DeserializeObject<PropertyMap>(json));
		Assert.That(JToken.DeepEquals(JToken.Parse(written), JToken.Parse(json)), Is.True, written);
	}
}
