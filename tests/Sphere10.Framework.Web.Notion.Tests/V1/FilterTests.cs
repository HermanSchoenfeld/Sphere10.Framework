// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Sphere10.Framework.Web.Notion.V1;

namespace Sphere10.Framework.Web.Notion.Tests.V1;

/// <summary>
/// The transport writes the filters of a data source query as the JSON Notion expects, with the condition under the name of the
/// property type, the property name beside it, and only the members that were given. The cases follow the filter tests of the Notion
/// SDK for .NET.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.All)]
public class FilterTests {

	/// <summary>A compound filter nests its filters under <c>and</c> and <c>or</c>.</summary>
	[Test]
	public void CompoundFilterNestsItsFilters() {
		// A date filter and either of two others.
		var either = new List<Filter> { new RelationFilter("Link", "subtask#1"), new SelectFilter("A select", "Option") };
		var filter = new CompoundFilter(and: new List<Filter> { new DateFilter("Due", pastMonth: new Dictionary<string, object>()), new CompoundFilter(either) });

		// The date filter and the nested group stand under "and".
		Assert.That(
			Serialize(filter),
			Is.EqualTo(
				"{\"and\":[{\"date\":{\"past_month\":{}},\"property\":\"Due\"}," +
				"{\"or\":[{\"relation\":{\"contains\":\"subtask#1\"},\"property\":\"Link\"}," +
				"{\"select\":{\"equals\":\"Option\"},\"property\":\"A select\"}]}]}"
			)
		);
	}

	/// <summary>A checkbox filter writes the value it compares with, also when that is false.</summary>
	[Test]
	public void CheckboxFilterWritesFalse() {
		// Match the unchecked boxes.
		var filter = new CheckboxFilter("Property name", false);

		// False is written, not left out.
		Assert.That(Serialize(filter), Is.EqualTo("""{"checkbox":{"equals":false},"property":"Property name"}"""));
	}

	/// <summary>A date and time of unspecified kind is written without an offset.</summary>
	[Test]
	public void DateFilterWritesAnUnspecifiedTimeWithoutOffset() {
		// A day given as a plain date and time.
		var filter = new DateFilter("When", onOrAfter: new DateTime(2042, 11, 29));

		// The time is written as it is.
		Assert.That(Serialize(filter), Is.EqualTo("""{"date":{"on_or_after":"2042-11-29T00:00:00"},"property":"When"}"""));
	}

	/// <summary>A UTC date and time is written with the UTC mark.</summary>
	[Test]
	public void DateFilterWritesAUtcTimeWithItsMark() {
		// A time given as UTC.
		var filter = new DateFilter("When", after: new DateTime(2042, 11, 29, 10, 30, 0, DateTimeKind.Utc));

		// The time ends in Z.
		Assert.That(Serialize(filter), Is.EqualTo("""{"date":{"after":"2042-11-29T10:30:00Z"},"property":"When"}"""));
	}

	/// <summary>A date and time with an offset is written with that offset.</summary>
	[Test]
	public void DateFilterWritesAnOffsetTimeWithItsOffset() {
		// A time five hours ahead of UTC.
		var filter = new DateFilter("When", before: new DateTimeOffset(2042, 11, 29, 10, 30, 0, TimeSpan.FromHours(5)));

		// The offset follows the time.
		Assert.That(Serialize(filter), Is.EqualTo("""{"date":{"before":"2042-11-29T10:30:00+05:00"},"property":"When"}"""));
	}

	/// <summary>The relative date <c>today</c> is written as its keyword.</summary>
	[Test]
	public void DateFilterWritesToday() {
		// From today on.
		var filter = new DateFilter("Due", onOrAfter: RelativeDateValue.Today);

		// The keyword is written.
		Assert.That(Serialize(filter), Is.EqualTo("""{"date":{"on_or_after":"today"},"property":"Due"}"""));
	}

	/// <summary>The relative date <c>tomorrow</c> is written as its keyword.</summary>
	[Test]
	public void DateFilterWritesTomorrow() {
		// Before tomorrow.
		var filter = new DateFilter("Due", before: RelativeDateValue.Tomorrow);

		// The keyword is written.
		Assert.That(Serialize(filter), Is.EqualTo("""{"date":{"before":"tomorrow"},"property":"Due"}"""));
	}

	/// <summary>The relative date <c>one_week_from_now</c> is written as its keyword.</summary>
	[Test]
	public void DateFilterWritesOneWeekFromNow() {
		// Until a week from now.
		var filter = new DateFilter("Due", onOrBefore: RelativeDateValue.OneWeekFromNow);

		// The keyword is written.
		Assert.That(Serialize(filter), Is.EqualTo("""{"date":{"on_or_before":"one_week_from_now"},"property":"Due"}"""));
	}

	/// <summary>The relative date <c>one_month_ago</c> is written as its keyword.</summary>
	[Test]
	public void DateFilterWritesOneMonthAgo() {
		// Exactly a month ago.
		var filter = new DateFilter("Modified", equal: RelativeDateValue.OneMonthAgo);

		// The keyword is written.
		Assert.That(Serialize(filter), Is.EqualTo("""{"date":{"equals":"one_month_ago"},"property":"Modified"}"""));
	}

	/// <summary>A relative date made from text is written as that text.</summary>
	[Test]
	public void DateFilterWritesARelativeDateMadeFromText() {
		// A keyword given as text.
		RelativeDateValue custom = "yesterday";
		var filter = new DateFilter("Due", after: custom);

		// The text is written.
		Assert.That(Serialize(filter), Is.EqualTo("""{"date":{"after":"yesterday"},"property":"Due"}"""));
	}

	/// <summary>A files filter writes the flag it was given, also when that is false.</summary>
	[Test]
	public void FilesFilterWritesFalse() {
		// Ask for the not-empty condition with false.
		var filter = new FilesFilter("Attachments", isNotEmpty: false);

		// False is written, not left out.
		Assert.That(Serialize(filter), Is.EqualTo("""{"files":{"is_not_empty":false},"property":"Attachments"}"""));
	}

	/// <summary>A formula filter nests the condition of the formula's result type.</summary>
	[Test]
	public void FormulaFilterNestsTheConditionOfItsResult() {
		// Match the formulas whose number is empty.
		var filter = new FormulaFilter("Some", number: new NumberFilter.Condition(isEmpty: true));

		// The number condition stands under "formula".
		Assert.That(Serialize(filter), Is.EqualTo("""{"formula":{"number":{"is_empty":true}},"property":"Some"}"""));
	}

	/// <summary>A multi-select filter writes the option it excludes.</summary>
	[Test]
	public void MultiSelectFilterWritesTheExcludedOption() {
		// Match the properties without a tag.
		var filter = new MultiSelectFilter("category 1", doesNotContain: "tag");

		// The option is written.
		Assert.That(Serialize(filter), Is.EqualTo("""{"multi_select":{"does_not_contain":"tag"},"property":"category 1"}"""));
	}

	/// <summary>A number filter writes the number it compares with as its only condition.</summary>
	[Test]
	public void NumberFilterWritesItsNumber() {
		// Match the sums from minus 54 up.
		var filter = new NumberFilter("sum", greaterThanOrEqualTo: -54);
		var json = JObject.Parse(Serialize(filter));

		// The number is compared by value, because a whole number means the same with and without a decimal place.
		Assert.That(json["number"], Has.Count.EqualTo(1));
		Assert.That(json["number"].Value<double>("greater_than_or_equal_to"), Is.EqualTo(-54));
		Assert.That(json.Value<string>("property"), Is.EqualTo("sum"));
	}

	/// <summary>A people filter writes the user it excludes.</summary>
	[Test]
	public void PeopleFilterWritesTheExcludedUser() {
		// Match the properties without a user.
		var filter = new PeopleFilter("assignee PM", doesNotContain: "some-uuid");

		// The user is written.
		Assert.That(Serialize(filter), Is.EqualTo("""{"people":{"does_not_contain":"some-uuid"},"property":"assignee PM"}"""));
	}

	/// <summary>A rich text filter writes the text it excludes.</summary>
	[Test]
	public void RichTextFilterWritesTheExcludedText() {
		// Match the properties that differ from a text.
		var filter = new RichTextFilter("Some property", doesNotEqual: "Example text");

		// The text is written.
		Assert.That(Serialize(filter), Is.EqualTo("""{"rich_text":{"does_not_equal":"Example text"},"property":"Some property"}"""));
	}

	/// <summary>Writes a filter as the transport writes it into a request body.</summary>
	/// <param name="filter">The filter to write.</param>
	private static string Serialize(Filter filter) {
		// The settings are those of the real transport, which gives them without a network.
		using var transport = new ScriptedNotionRestClient();
		return JsonConvert.SerializeObject(filter, transport.SerializerSettings);
	}
}
