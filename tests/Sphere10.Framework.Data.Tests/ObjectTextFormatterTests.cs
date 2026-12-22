// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Xml.Linq;
using NUnit.Framework;
using Sphere10.Framework.Data.Csv;

namespace Sphere10.Framework.Data.Tests;

/// <summary>Checks that one description of an object graph gives the same members, captions and values in every text format.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class ObjectTextFormatterTests {

	/// <summary>A list of objects is one Markdown table with spaced captions and every cell escaped as literal text.</summary>
	[Test]
	public void MarkdownEscapesLiteralCellsAndRetainsCompleteMessages() {
		// A long message with Markdown and HTML syntax must arrive whole and inert.
		var message = "First | second\r\n<script>not markup</script> [literal] `code` *value*";
		var rows = new[] { new Row { Name = "C:\\Logs\\capture", Detail = message + new string('X', 16000) + "CompleteTailMarker", Count = 0 } };
		var markdown = ObjectTextFormatter.ToMarkdown(rows, "Report");
		Assert.That(markdown, Does.StartWith("# Report"));
		Assert.That(markdown, Does.Contain("| Name | Detail | Count | Kind |"));
		Assert.That(markdown, Does.Contain("First \\| second<br>&lt;script&gt;not markup&lt;/script&gt; \\[literal\\] \\`code\\` \\*value\\*"));
		Assert.That(markdown, Does.Contain("C:\\\\Logs\\\\capture").And.Contain("CompleteTailMarker | 0 | Process Row |"));
	}

	/// <summary>Nested objects and lists sit under their own headings, missing values read Unavailable and empty lists keep their columns.</summary>
	[TestCase(ObjectTextFormat.Markdown)]
	[TestCase(ObjectTextFormat.Text)]
	public void ReadableReportsIncludeNestedCollectionsAndMissingValues(ObjectTextFormat format) {
		// An anonymous object mixes scalars, a missing value, a nested list and an empty typed list.
		var captured = new { Name = "Fixture", Status = (string)null, Counters = new[] { new { CpuPercent = 0, Details = new[] { "First", "Last" } } }, Empty = Array.Empty<Row>() };
		var report = ObjectTextFormatter.Default.Format(captured, format, "Process Report");
		Assert.That(report, Does.Contain("Process Report").And.Contain("Unavailable").And.Contain("Counters").And.Contain("Cpu Percent"));
		Assert.That(report, Does.Contain(format == ObjectTextFormat.Markdown ? "\\[First, Last\\]" : "[First, Last]"), "A nested list in a cell is a flat single line.");
		Assert.That(report, Does.Contain("Empty").And.Contain("Detail").And.Contain("NO DATA"));
	}

	/// <summary>Only Markdown needs the Item and Value column line, and a display name replaces the member's caption.</summary>
	[TestCase(ObjectTextFormat.Markdown)]
	[TestCase(ObjectTextFormat.Text)]
	public void ItemValueTablesUseDisplayNamesAndOnlyMarkdownHasAColumnLine(ObjectTextFormat format) {
		// A sampled time reads in UTC round-trip form under its display name.
		var sampledAt = new DateTime(2026, 10, 21, 10, 20, 30, DateTimeKind.Utc);
		var report = ObjectTextFormatter.Default.Format(new Envelope { Machine = "Host", SampledAtUtc = sampledAt }, format, "Report");
		var time = sampledAt.ToString("O", CultureInfo.InvariantCulture);
		if (format == ObjectTextFormat.Markdown) {
			Assert.That(report, Does.Contain("| Item | Value |"));
			Assert.That(report, Does.Contain("| Machine | Host |").And.Contain("| Sampled At (UTC) | " + time + " |"));
		} else {
			var lines = report.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
			Assert.That(lines, Does.Not.Contain("Item\tValue"));
			Assert.That(lines, Does.Contain("Machine\tHost").And.Contain("Sampled At (UTC)\t" + time));
		}
	}

	/// <summary>A nested member with an empty display name is written in place, without a heading or an extra level.</summary>
	[Test]
	public void AMemberWithAnEmptyDisplayNameIsWrittenInPlace() {
		// The content's own headings sit directly under the title.
		var markdown = ObjectTextFormatter.ToMarkdown(new Wrapper { Machine = "Host", Content = new Dictionary<string, Row[]> { ["Storage"] = new[] { new Row { Name = "Disk" } } } }, "Report");
		Assert.That(markdown, Does.Contain("| Machine | Host |").And.Contain(Environment.NewLine + "## Storage").And.Contain("| Disk |"));
		Assert.That(markdown, Does.Not.Contain("Content"));
	}

	/// <summary>A single value is written as its own text, so that a copy of a path or name is that path or name.</summary>
	[Test]
	public void AScalarOnItsOwnIsItsText() {
		// No table or caption surrounds the value.
		Assert.That(ObjectTextFormatter.ToText(@"C:\Logs\capture.log").TrimEnd(), Is.EqualTo(@"C:\Logs\capture.log"));
		Assert.That(ObjectTextFormatter.ToMarkdown("a|b").TrimEnd(), Is.EqualTo(@"a\|b"));
	}

	/// <summary>Plain-text tables keep a cell's tabs and line breaks visible so that each entry stays on one line.</summary>
	[Test]
	public void TextTablesKeepMultilineAndTabValuesOnTheSameLogicalRow() {
		// The tab and line break inside the detail are escaped rather than written.
		var text = ObjectTextFormatter.ToText(new[] { new Row { Name = "Fixture", Detail = "First\r\nSecond\tThird", Count = 0 } });
		Assert.That(text, Does.Contain("Name\tDetail\tCount\tKind"));
		Assert.That(text, Does.Contain("Fixture\tFirst\\nSecond\\tThird\t0\tProcess Row"));
	}

	/// <summary>CSV keeps quotes, commas and line breaks, and the header holds the serialized member names.</summary>
	[Test]
	public void CsvRetainsQuotesCommasAndMultilineMessages() {
		// The reader returns each field exactly as the object held it.
		var csv = ObjectTextFormatter.ToCsv(new[] { new Row { Name = "a,b", Detail = "First \"quoted\" line\r\nSecond line", Count = 42 } });
		Assert.That(csv, Does.StartWith("Name,Detail,Count,Kind"));
		using var reader = new CsvReader(new StringReader(csv), true);
		Assert.That(reader.ReadNextRecord(), Is.True);
		Assert.That(reader["Name"], Is.EqualTo("a,b"));
		Assert.That(reader["Count"], Is.EqualTo("42"));
		Assert.That(reader["Detail"], Is.EqualTo("First \"quoted\" line\r\nSecond line"));
	}

	/// <summary>A date of any kind reads as the same UTC instant, to the tick.</summary>
	[TestCase(DateTimeKind.Utc)]
	[TestCase(DateTimeKind.Local)]
	[TestCase(DateTimeKind.Unspecified)]
	public void CsvTimestampsRoundTripTheUtcInstant(DateTimeKind kind) {
		// A local or unspecified time is the same instant expressed in local time.
		var expectedUtc = new DateTime(2026, 1, 1, 12, 30, 0, DateTimeKind.Utc).AddTicks(1234567);
		var time = kind switch {
			DateTimeKind.Utc => expectedUtc,
			DateTimeKind.Local => expectedUtc.ToLocalTime(),
			_ => DateTime.SpecifyKind(expectedUtc.ToLocalTime(), DateTimeKind.Unspecified)
		};

		// The cell parses back to the UTC instant.
		var csv = ObjectTextFormatter.ToCsv(new[] { new { SampledAtUtc = time } });
		var text = csv.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)[1].Trim('"');
		var parsed = DateTime.ParseExact(text, "O", CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
		Assert.That(parsed, Is.EqualTo(expectedUtc));
		Assert.That(parsed.Kind, Is.EqualTo(DateTimeKind.Utc));
	}

	/// <summary>A cell that a spreadsheet would run as a formula keeps a leading apostrophe.</summary>
	[TestCase("=HYPERLINK(\"example\")")]
	[TestCase("+SUM(1,2)")]
	[TestCase("-1+2")]
	[TestCase("@command")]
	[TestCase("\tformula")]
	public void CsvTreatsTextAsLiteralSpreadsheetContent(string value) {
		// The apostrophe is the only change to the value.
		var csv = ObjectTextFormatter.ToCsv(new[] { new Row { Name = value } });
		using var reader = new CsvReader(new StringReader(csv), true);
		Assert.That(reader.ReadNextRecord(), Is.True);
		Assert.That(reader["Name"], Is.EqualTo("'" + value));
	}

	/// <summary>A single object is one CSV row and a scalar one cell under Value.</summary>
	[Test]
	public void CsvWritesAnObjectAsOneRowAndAScalarAsOneCell() {
		// The object's members are the header, and a nested list is one cell.
		var csv = ObjectTextFormatter.ToCsv(new { Name = "Fixture", Tags = new[] { "First", "Last" } });
		Assert.That(csv, Is.EqualTo("Name,Tags" + Environment.NewLine + "Fixture,\"[First, Last]\"" + Environment.NewLine));

		// A scalar has the Value header.
		Assert.That(ObjectTextFormatter.ToCsv(42), Is.EqualTo("Value" + Environment.NewLine + "42" + Environment.NewLine));
	}

	/// <summary>XML names the root after the type, carries the title and writes members, entries and missing values as elements.</summary>
	[Test]
	public void XmlWritesMembersEntriesAndMissingValues() {
		// The row's members are elements and its list entries Item elements.
		var tree = new Tree { Name = "Root", Children = new List<Tree> { new() { Name = "Leaf" } } };
		var xml = XElement.Parse(ObjectTextFormatter.ToXml(tree, "Tree"));
		Assert.That(xml.Name.LocalName, Is.EqualTo("Tree"));
		Assert.That(xml.Attribute("Title")?.Value, Is.EqualTo("Tree"));
		Assert.That(xml.Element("Name")?.Value, Is.EqualTo("Root"));
		Assert.That(xml.Element("Children")?.Elements("Item").Single().Element("Name")?.Value, Is.EqualTo("Leaf"));
		Assert.That(xml.Element("Children")?.Elements("Item").Single().Element("Children")?.IsEmpty, Is.True);

		// A list is rooted at Items, an anonymous type at Object, and a control character is replaced.
		Assert.That(XElement.Parse(ObjectTextFormatter.ToXml(new[] { 1, 2 })).Name.LocalName, Is.EqualTo("Items"));
		Assert.That(XElement.Parse(ObjectTextFormatter.ToXml(new { Text = "a\u0001b" })).Element("Text")?.Value, Is.EqualTo("a\uFFFDb"));
	}

	/// <summary>JSON is the serializer's indented output for the formatter's options.</summary>
	[Test]
	public void JsonIsTheSerializersIndentedOutput() {
		// The output parses back to the same values.
		using var json = JsonDocument.Parse(ObjectTextFormatter.ToJson(new Row { Name = "Fixture", Count = 7 }));
		Assert.That(json.RootElement.GetProperty("Name").GetString(), Is.EqualTo("Fixture"));
		Assert.That(json.RootElement.GetProperty("Count").GetInt32(), Is.EqualTo(7));
		Assert.That(json.RootElement.TryGetProperty("Secret", out _), Is.False);
	}

	/// <summary>A member the serializer ignores is absent from every format, and an enum reads as its display text.</summary>
	[TestCase(ObjectTextFormat.Text)]
	[TestCase(ObjectTextFormat.Markdown)]
	[TestCase(ObjectTextFormat.Xml)]
	[TestCase(ObjectTextFormat.Csv)]
	[TestCase(ObjectTextFormat.FlatSingleLine)]
	public void SerializerIgnoredMembersAreAbsentAndEnumsReadAsDisplayText(ObjectTextFormat format) {
		// The ignored member's value must not appear, and the enum's description must.
		var text = ObjectTextFormatter.Default.Format(new Row { Name = "Fixture", Secret = "Hidden Value", Kind = RowKind.ProcessRow }, format);
		Assert.That(text, Does.Not.Contain("Hidden Value").And.Not.Contain("Secret"));
		Assert.That(text, Does.Contain("Process Row"));
	}

	/// <summary>A cycle, a dictionary and a getter that throws are written rather than failing the whole text.</summary>
	[Test]
	public void CyclesDictionariesAndFailingGettersAreWritten() {
		// A node that contains itself stops at the repeated reference.
		var tree = new Tree { Name = "Loop" };
		tree.Children = new List<Tree> { tree };
		Assert.That(ObjectTextFormatter.ToText(tree), Does.Contain("Loop"));

		// A dictionary's keys are member captions as written.
		var dictionary = new Dictionary<string, int> { ["firstKey"] = 1 };
		Assert.That(ObjectTextFormatter.ToText(dictionary), Does.Contain("firstKey\t1"));

		// A getter that throws reads as a missing value.
		Assert.That(ObjectTextFormatter.ToText(new Failing()), Does.Contain("Value\tUnavailable"));
	}

	/// <summary>Each format has its extension and a dialog filter named after its display text.</summary>
	[Test]
	public void FormatsHaveExtensionsAndFilters() {
		// The filter caption uses the enum's display text.
		Assert.That(ObjectTextFormatter.GetFileExtension(ObjectTextFormat.Markdown), Is.EqualTo(".md"));
		Assert.That(ObjectTextFormatter.GetFileFilter(ObjectTextFormat.Json), Is.EqualTo("JSON (*.json)|*.json"));
		Assert.That(ObjectTextFormatter.GetFileFilter(ObjectTextFormat.Text), Is.EqualTo("Text (*.txt)|*.txt"));
		Assert.That(ObjectTextFormatter.GetFileFilter(ObjectTextFormat.FlatSingleLine), Is.EqualTo("Flattened Text (*.txt)|*.txt"));
	}

	/// <summary>A flat single line shows members, nesting and lists without a line break.</summary>
	[Test]
	public void FlatSingleLineShowsStructureWithoutLineBreaks() {
		// Members are pairs, a nested object is braced, a list bracketed and a line break inside a value is a space.
		var value = new { Name = "Alpha", CpuPercent = 3, Owner = new { Name = "Bob", Id = 7 }, Tags = new[] { "a", "b" }, Note = "First\r\nSecond\tThird", Missing = (string)null };
		Assert.That(ObjectTextFormatter.ToFlatSingleLine(value, "Fixture"),
			Is.EqualTo("Fixture — Name: Alpha, Cpu Percent: 3, Owner: {Name: Bob, Id: 7}, Tags: [a, b], Note: First Second Third, Missing: Unavailable"));

		// A member captioned with nothing is written in place, a list of objects is a bracketed list of braces and a scalar is its text.
		Assert.That(ObjectTextFormatter.Default.Format(new Wrapper { Machine = "Host", Content = new { Id = 1 } }, ObjectTextFormat.FlatSingleLine), Is.EqualTo("Machine: Host, Id: 1"));
		Assert.That(ObjectTextFormatter.ToFlatSingleLine(new[] { new { Id = 1 }, new { Id = 2 } }), Is.EqualTo("[{Id: 1}, {Id: 2}]"));
		Assert.That(ObjectTextFormatter.ToFlatSingleLine(42), Is.EqualTo("42"));
	}

	/// <summary>A text's tokens are filled from an object's members, paths and formats, and other tokens resolve as the Framework resolves them.</summary>
	[Test]
	public void FormatTokensFillsMembersPathsAndFormats() {
		// Names match without regard to case, a path walks members, and a member reads as its own flat single line, nested braces kept.
		var value = new { ProcessName = "explorer.exe", Owner = new { Name = "Bob", Id = 7, Group = new { Id = 1 } }, Tags = new[] { "a", "b" }, SampledAtUtc = new DateTime(2026, 12, 8, 1, 2, 3, DateTimeKind.Utc), Missing = (string)null };
		Assert.That(ObjectTextFormatter.FormatTokens("{processname} by {Owner.Name}: ({Owner}) {Tags} {Missing}", value),
			Is.EqualTo("explorer.exe by Bob: (Name: Bob, Id: 7, Group: {Id: 1}) [a, b] Unavailable"));

		// A format's name selects it, and any other format string belongs to the member's own formatting.
		using var json = JsonDocument.Parse(ObjectTextFormatter.FormatTokens("{Owner:Json}", value));
		Assert.That(json.RootElement.GetProperty("Id").GetInt32(), Is.EqualTo(7));
		Assert.That(ObjectTextFormatter.FormatTokens("{SampledAtUtc:yyyy-MM-dd}", value), Is.EqualTo("2026-12-08"));

		// A token the object does not have stays as written, and positional items still format.
		Assert.That(ObjectTextFormatter.FormatTokens("{Unknown} {0}", value, 5), Is.EqualTo("{Unknown} 5"));
		Assert.That(ObjectTextFormatter.Default.CreateTokenResolver(value).TryResolve("Owner.Missing", out _), Is.False);
	}

	/// <summary>Only the object answers the tokens of a text: the Framework's tokens, registered or built in, stay as written.</summary>
	[Test]
	public void FormatTokensLeavesTheFrameworksTokensAsWritten() {
		// A text may come from a user, so it must never read host values through the registered resolvers.
		var resolver = new ActionTokenResolver(token => token == "HostSecret" ? "leaked" : null);
		StringFormatter.RegisterResolver(resolver);
		try {
			Assert.That(StringFormatter.FormatEx("{HostSecret}"), Is.EqualTo("leaked"));
			Assert.That(ObjectTextFormatter.FormatTokens("{Name} {HostSecret} {CurrentYear} {StartPath}", new { Name = "Alpha" }), Is.EqualTo("Alpha {HostSecret} {CurrentYear} {StartPath}"));
		} finally {
			StringFormatter.UnregisterResolver(resolver);
		}
	}

	#region Inner Types

	/// <summary>The kind of a fixture row.</summary>
	public enum RowKind {
		/// <summary>A row that reads "Process Row".</summary>
		ProcessRow,

		/// <summary>A row with a description.</summary>
		[System.ComponentModel.Description("Service entry")]
		ServiceRow
	}

	/// <summary>A flat fixture row with an ignored member.</summary>
	public sealed class Row {
		/// <summary>The row's name.</summary>
		public string Name { get; init; }

		/// <summary>A detail that may span lines.</summary>
		public string Detail { get; init; }

		/// <summary>A number.</summary>
		public int Count { get; init; }

		/// <summary>The row's kind.</summary>
		public RowKind Kind { get; init; }

		/// <summary>A member the serializer never writes.</summary>
		[JsonIgnore]
		public string Secret { get; init; }
	}

	/// <summary>A fixture with display names, as a report envelope declares them.</summary>
	public sealed class Envelope {
		/// <summary>The machine name.</summary>
		public string Machine { get; init; }

		/// <summary>The sample time.</summary>
		[DisplayName("Sampled At (UTC)")]
		public DateTime SampledAtUtc { get; init; }
	}

	/// <summary>An envelope whose content is written in place.</summary>
	public sealed class Wrapper {
		/// <summary>The machine name.</summary>
		public string Machine { get; init; }

		/// <summary>The wrapped content.</summary>
		[DisplayName("")]
		public object Content { get; init; }
	}

	/// <summary>A self-referencing fixture.</summary>
	public sealed class Tree {
		/// <summary>The node's name.</summary>
		public string Name { get; init; }

		/// <summary>The node's children.</summary>
		public List<Tree> Children { get; set; } = new();
	}

	/// <summary>A fixture whose getter throws.</summary>
	public sealed class Failing {
		/// <summary>A value that cannot be read.</summary>
		public string Value => throw new InvalidOperationException("Unreadable");
	}

	#endregion
}
