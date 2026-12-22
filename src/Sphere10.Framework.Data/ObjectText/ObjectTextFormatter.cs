// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using System.Xml;

namespace Sphere10.Framework.Data;

/// <summary>
/// Writes any object graph as Text, Markdown, JSON, XML, CSV or a flat single line, so that an application turns its objects into text in one place
/// instead of building strings for each screen, copy command or export.
/// </summary>
/// <remarks>
/// <para>
/// The members of a type are the members its <see cref="JsonSerializerOptions"/> serialize, read through
/// <see cref="JsonTypeInfo"/>: <c>[JsonIgnore]</c> and <c>[JsonPropertyName]</c> apply to every format, and an application that
/// publishes with Native AOT passes options whose resolver includes its source-generated context. Each value is described by its
/// runtime type, so a member declared as <see cref="object"/> shows what it holds.
/// </para>
/// <para>
/// A member's caption is its <see cref="DisplayNameAttribute"/>, otherwise its name in Title Case words ("CpuPercent" reads
/// "Cpu Percent"). A scalar reads as <see cref="FormatScalar"/> gives it: "Unavailable" for null, an enum's display text, a date in
/// UTC round-trip form and other values in the invariant culture. Text and Markdown write an object's scalar members as an
/// Item and Value table and each nested object or list under its own heading (in place when its display name is empty), a list of objects as a table over the union of
/// their members and a scalar on its own as its text. CSV writes the same tables as rows and keeps a cell that starts like a formula
/// literal.
/// </para>
/// <para>
/// A flat single line writes an object as <c>Caption: value</c> pairs separated by commas, a nested object in braces, a list in
/// brackets and a line break inside a value as a space. A nested object or list inside a table or CSV cell is written the same way.
/// </para>
/// <para>
/// The static methods write with <see cref="Current"/>: the formatter a product registered as an <see cref="ObjectTextFormatter"/>
/// service while its Framework runs, otherwise <see cref="Default"/>. <see cref="FormatTokens"/> fills <c>{Member}</c> tokens in a text
/// from an object's members.
/// </para>
/// </remarks>
public class ObjectTextFormatter {
	/// <summary>A member's serialized name, used by XML and CSV, and its caption, used by reports.</summary>
	private sealed record Column(string Name, string Caption);

	/// <summary>One member of a described object.</summary>
	private sealed record Member(Column Column, Node Value);

	private const int MaximumDepth = 32;

	private static readonly Column ValueColumn = new("Value", "Value");

	private static readonly string[] ItemValueColumns = { "Item", "Value" };

	private static readonly Synchronized<ObjectTextFormatter> _current = new(null);

	/// <summary>Creates a formatter that reads members through the supplied serializer options.</summary>
	/// <param name="options">The options whose resolver describes the types to write. Without one, reflection describes them.</param>
	public ObjectTextFormatter(JsonSerializerOptions options = null) {
		// Without a resolver the options cannot describe a type, so reflection supplies one.
		options ??= new JsonSerializerOptions();
		if (options.TypeInfoResolver == null)
			options = new JsonSerializerOptions(options) { TypeInfoResolver = new DefaultJsonTypeInfoResolver() };
		options.MakeReadOnly();
		Options = options;
	}

	/// <summary>A formatter that describes types by reflection.</summary>
	public static ObjectTextFormatter Default { get; } = new();

	/// <summary>The formatter the static methods write with: the one entered by <see cref="EnterCurrentScope"/>, otherwise <see cref="Default"/>.</summary>
	/// <remarks>A started Framework enters the <see cref="ObjectTextFormatter"/> service its product registered, and leaves it when it ends.</remarks>
	public static ObjectTextFormatter Current => _current.Value ?? Default;

	/// <summary>The serializer options that describe each type's members and write the JSON form.</summary>
	public JsonSerializerOptions Options { get; }

	/// <summary>Makes a formatter <see cref="Current"/> until the returned scope is disposed, which restores the one it replaced.</summary>
	/// <remarks>Disposing the scope after a later scope has replaced its formatter leaves the later one current.</remarks>
	public static IDisposable EnterCurrentScope(ObjectTextFormatter formatter) {
		// The replaced formatter returns only while this one is still current.
		Guard.ArgumentNotNull(formatter, nameof(formatter));
		ObjectTextFormatter replaced;
		using (_current.EnterWriteScope()) {
			replaced = _current.Value;
			_current.Value = formatter;
		}
		return Tools.Scope.ExecuteOnDispose(() => {
			using (_current.EnterWriteScope())
				if (ReferenceEquals(_current.Value, formatter))
					_current.Value = replaced;
		});
	}

	/// <summary>Writes the value in a format with <see cref="Current"/>.</summary>
	/// <param name="value">The object, list or scalar to write. Null writes as a missing value.</param>
	/// <param name="format">The text form to write.</param>
	/// <param name="title">The report heading, the XML root's <c>Title</c> attribute and the start of a flat single line. JSON and CSV carry no title.</param>
	public static string FormatAs(object value, ObjectTextFormat format, string title = null) => Current.Format(value, format, title);

	/// <summary>Writes the value as a plain-text report with <see cref="Current"/>: an underlined title and tab-separated tables.</summary>
	/// <remarks>An Item and Value table has no column line, and a tab or line break inside a cell is written as <c>\t</c> or <c>\n</c>.</remarks>
	public static string ToText(object value, string title = null) => Current.Format(value, ObjectTextFormat.Text, title);

	/// <summary>Writes the value on one line with <see cref="Current"/>, such as <c>Name: Alpha, Owner: {Name: Bob, Id: 7}, Tags: [a, b]</c>.</summary>
	/// <remarks>
	/// The outermost object has no braces, and a member whose display name is empty is written in place. The title, when given,
	/// leads the line followed by an em dash.
	/// </remarks>
	public static string ToFlatSingleLine(object value, string title = null) => Current.Format(value, ObjectTextFormat.FlatSingleLine, title);

	/// <summary>Writes the value as a Markdown report with <see cref="Current"/>, every cell and heading escaped as literal text.</summary>
	public static string ToMarkdown(object value, string title = null) => Current.Format(value, ObjectTextFormat.Markdown, title);

	/// <summary>Writes the value as indented JSON with <see cref="Current"/>'s serializer options.</summary>
	public static string ToJson(object value) => Current.Format(value, ObjectTextFormat.Json);

	/// <summary>Writes the value as indented XML with <see cref="Current"/>.</summary>
	/// <remarks>
	/// The root element is named after the value's type, or <c>Items</c> for a list and <c>Object</c> for an anonymous type, and
	/// carries the title as an attribute. Each member is an element named after its serialized name, each list entry an
	/// <c>Item</c> element, and a missing value an empty element.
	/// </remarks>
	public static string ToXml(object value, string title = null) => Current.Format(value, ObjectTextFormat.Xml, title);

	/// <summary>Writes the value as CSV with <see cref="Current"/>: a list as one row per entry, an object as a single row and a scalar as a single cell.</summary>
	/// <remarks>
	/// The header holds the serialized member names. A nested list or object is one cell holding its flat single line, and a cell that
	/// starts with <c>=</c>, <c>+</c>, <c>-</c>, <c>@</c>, a tab or a line break is prefixed with an apostrophe so that a spreadsheet
	/// keeps it as text.
	/// </remarks>
	public static string ToCsv(object value) => Current.Format(value, ObjectTextFormat.Csv);

	/// <summary>Fills each <c>{Member}</c> token of a text from an object's members, with <see cref="Current"/>.</summary>
	/// <remarks>
	/// A token is a member's serialized name, matched without regard to case, or a path through members such as <c>{Owner.Name}</c>.
	/// A member reads as a flat single line unless the token names a format (<c>{Owner:Json}</c>) or, for a formattable value, a
	/// format string (<c>{SampledAtUtc:yyyy-MM-dd}</c>). Positional items format as <see cref="StringFormatter"/> formats them. Only the
	/// object answers: the tokens of the Framework's registered resolvers, such as <c>{ProductName}</c> or <c>{StartPath}</c>, stay as
	/// written like any other unknown token, so a text taken from a user never reads host values. A member's text is not formatted
	/// again, so braces inside it stay as written.
	/// </remarks>
	public static string FormatTokens(string text, object value, params object[] formatArgs) {
		// Only the object's members answer, so the registered resolvers never fill a token of the text.
		return new StringFormatter(Current.CreateTokenResolver(value)).Format(text, formatArgs);
	}

	/// <summary>Writes the value in the requested format.</summary>
	/// <param name="value">The object, list or scalar to write. Null writes as a missing value.</param>
	/// <param name="format">The text form to write.</param>
	/// <param name="title">The report heading, the XML root's <c>Title</c> attribute and the start of a flat single line. JSON and CSV carry no title.</param>
	public string Format(object value, ObjectTextFormat format, string title = null) => format switch {
		ObjectTextFormat.Text => FormatReport(value, title, false),
		ObjectTextFormat.FlatSingleLine => FormatFlatSingleLine(value, title),
		ObjectTextFormat.Markdown => FormatReport(value, title, true),
		ObjectTextFormat.Json => FormatJson(value),
		ObjectTextFormat.Xml => FormatXml(value, title),
		ObjectTextFormat.Csv => FormatCsv(value),
		_ => throw new ArgumentOutOfRangeException(nameof(format), format, null)
	};

	/// <summary>A token resolver whose tokens are the members of an object, written by this formatter.</summary>
	/// <remarks>Use it with <see cref="StringFormatter"/> directly, or call <see cref="FormatTokens"/>.</remarks>
	public ITokenResolver CreateTokenResolver(object value) => new ObjectTextTokenResolver(this, value);

	/// <summary>The file extension, with its dot, of a format.</summary>
	public static string GetFileExtension(ObjectTextFormat format) => format switch {
		ObjectTextFormat.Text => ".txt",
		ObjectTextFormat.Markdown => ".md",
		ObjectTextFormat.Json => ".json",
		ObjectTextFormat.Xml => ".xml",
		ObjectTextFormat.Csv => ".csv",
		ObjectTextFormat.FlatSingleLine => ".txt",
		_ => throw new ArgumentOutOfRangeException(nameof(format), format, null)
	};

	/// <summary>The file dialog filter of a format, such as <c>JSON (*.json)|*.json</c>.</summary>
	public static string GetFileFilter(ObjectTextFormat format)
		=> $"{Tools.Enums.GetDisplayText(format)} (*{GetFileExtension(format)})|*{GetFileExtension(format)}";

	/// <summary>The text a scalar value reads as in every format but JSON.</summary>
	/// <remarks>
	/// Null reads "Unavailable", an enum its display text, a <see cref="DateTime"/> or <see cref="DateTimeOffset"/> its UTC
	/// round-trip form, a byte array its hexadecimal digits and any other value its invariant-culture text.
	/// </remarks>
	protected virtual string FormatScalar(object value) => value switch {
		null => "Unavailable",
		string text => text,
		Enum choice => Tools.Enums.GetDisplayText(choice),
		DateTime time => time.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture),
		DateTimeOffset time => time.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture),
		byte[] bytes => Convert.ToHexString(bytes),
		IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
		_ => value.ToString()
	};

	/// <summary>The caption of a member: its <see cref="DisplayNameAttribute"/>, otherwise its name in Title Case words.</summary>
	protected virtual string GetCaption(JsonPropertyInfo property)
		=> property.AttributeProvider?.GetCustomAttributes(typeof(DisplayNameAttribute), true).OfType<DisplayNameAttribute>().FirstOrDefault()?.DisplayName
		   ?? Tools.Text.ToTitleCaseWords(property.Name);

	/// <summary>Whether a value is written as one piece of text even though the serializer would write its members.</summary>
	/// <remarks>
	/// A type the serializer writes as a single JSON value is always a scalar. This adds addresses and end points, whose members
	/// describe how they are stored rather than what they are, and types and delegates, which the serializer refuses.
	/// </remarks>
	protected virtual bool IsScalar(object value) => value is IPAddress or EndPoint or Type or Delegate;

	/// <summary>The value of a member of an object, by its serialized name or a dictionary key, matched without regard to case.</summary>
	/// <returns>False when the value is missing or a scalar, or has no such member. A getter that throws reads as a missing value.</returns>
	internal bool TryGetMember(object value, string name, out object member) {
		// A missing value and a scalar have no members.
		member = null;
		if (value == null || IsScalar(value))
			return false;
		var typeInfo = Options.GetTypeInfo(value.GetType());

		// An object's members are what the serializer writes.
		if (typeInfo.Kind == JsonTypeInfoKind.Object) {
			var property = typeInfo.Properties.FirstOrDefault(property => property.Get != null && string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase));
			if (property == null)
				return false;
			try {
				member = property.Get(value);
			} catch (Exception) {
				member = null;
			}
			return true;
		}

		// A dictionary's keys read as their scalar text.
		if (typeInfo.Kind == JsonTypeInfoKind.Dictionary && value is IDictionary dictionary)
			foreach (DictionaryEntry entry in dictionary)
				if (string.Equals(FormatScalar(entry.Key), name, StringComparison.OrdinalIgnoreCase)) {
					member = entry.Value;
					return true;
				}
		return false;
	}

	// Writes a Text or Markdown report: the title as the first heading and the value one level below it.
	private string FormatReport(object value, string title, bool markdown) {
		// The title heads the report, and the value's content follows one level below it.
		var report = new StringWriter(CultureInfo.InvariantCulture);
		if (!string.IsNullOrEmpty(title))
			WriteHeading(report, title, 1, markdown);
		WriteReport(report, Describe(value, 0, new HashSet<object>(ReferenceEqualityComparer.Instance)), 2, markdown);
		return report.ToString();
	}

	// Writes a flat single line, led by the title when there is one.
	private string FormatFlatSingleLine(object value, string title) {
		// The title leads the line, and the value follows on the same line.
		var line = FlatSingleLine(Describe(value, 0, new HashSet<object>(ReferenceEqualityComparer.Instance)), true);
		return string.IsNullOrEmpty(title) ? line : FlatSingleLine(new Node(NodeKind.Scalar, title), true) + " — " + line;
	}

	// Writes indented JSON with the serializer options.
	private string FormatJson(object value) {
		// The writer indents whatever the options say, since the text is read by people as well as programs.
		using var stream = new MemoryStream();
		using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true, Encoder = Options.Encoder }))
			JsonSerializer.Serialize(writer, value, value?.GetType() ?? typeof(object), Options);
		return Encoding.UTF8.GetString(stream.ToArray());
	}

	// Writes indented XML whose root is named after the value and carries the title.
	private string FormatXml(object value, string title) {
		// Describe the graph first, then name the root after what it is.
		var node = Describe(value, 0, new HashSet<object>(ReferenceEqualityComparer.Instance));
		var typeName = value?.GetType().Name ?? "Value";
		var root = node.Kind switch {
			NodeKind.List => "Items",
			NodeKind.Object when typeName.IndexOfAny(new[] { '<', '>', '`' }) >= 0 => "Object",
			_ => typeName
		};

		// Write the root, its title and its content.
		var text = new StringWriter(CultureInfo.InvariantCulture);
		using (var writer = XmlWriter.Create(text, new XmlWriterSettings { Indent = true, OmitXmlDeclaration = true })) {
			writer.WriteStartElement(XmlConvert.EncodeLocalName(root));
			if (!string.IsNullOrEmpty(title))
				writer.WriteAttributeString("Title", title);
			WriteXml(writer, node);
			writer.WriteEndElement();
		}
		return text.ToString();
	}

	// Writes CSV rows over the serialized member names.
	private string FormatCsv(object value) {
		// A list gives rows, an object one row and a scalar a single value.
		var node = Describe(value, 0, new HashSet<object>(ReferenceEqualityComparer.Instance));
		var (columns, rows) = node.Kind switch {
			NodeKind.List => (node.Columns, node.Items),
			NodeKind.Object => (node.Members.Select(member => member.Column).ToArray(), new List<Node> { node }),
			_ => (new[] { ValueColumn }, new List<Node> { node })
		};

		// Write the header, then one escaped row per entry.
		using var csv = new StringWriter(CultureInfo.InvariantCulture);
		Tools.Data.WriteCsvRow(csv, columns, (column, destination) => Tools.Data.WriteCsvField(destination, column.Name), ",", Environment.NewLine);
		foreach (var row in rows)
			Tools.Data.WriteCsvRow(csv, columns, (column, destination) => {
				// A spreadsheet runs a cell that starts like a formula, so such text keeps a leading apostrophe.
				var cell = CellText(row, column);
				if (!string.IsNullOrEmpty(cell) && "=+-@\t\r\n".Contains(cell[0]))
					cell = "'" + cell;
				Tools.Data.WriteCsvField(destination, cell);
			}, ",", Environment.NewLine);
		return csv.ToString();
	}

	// Describes a value as a scalar, an object of members or a list of entries, with the columns a list of objects shows.
	private Node Describe(object value, int depth, HashSet<object> path) {
		// A missing value, a scalar, a repeated reference and anything past the depth limit are text.
		if (value == null)
			return new Node(NodeKind.Null, FormatScalar(null));
		if (IsScalar(value))
			return new Node(NodeKind.Scalar, FormatScalar(value));
		var typeInfo = Options.GetTypeInfo(value.GetType());
		if (typeInfo.Kind == JsonTypeInfoKind.None)
			return new Node(NodeKind.Scalar, FormatScalar(value));
		var reference = !value.GetType().IsValueType;
		if (depth >= MaximumDepth || reference && !path.Add(value))
			return new Node(NodeKind.Scalar, value.ToString());

		// An object's members are what the serializer writes, read without failing the whole text when one getter throws.
		try {
			if (typeInfo.Kind == JsonTypeInfoKind.Object) {
				var node = new Node(NodeKind.Object, null);
				foreach (var property in typeInfo.Properties.Where(property => property.Get != null)) {
					object member;
					try {
						member = property.Get(value);
					} catch (Exception) {
						member = null;
					}
					if (property.ShouldSerialize == null || property.ShouldSerialize(value, member))
						node.Members.Add(new Member(new Column(property.Name, GetCaption(property)), Describe(member, depth + 1, path)));
				}
				return node;
			}

			// A dictionary's keys are its member names, as data rather than identifiers.
			if (typeInfo.Kind == JsonTypeInfoKind.Dictionary && value is IDictionary dictionary) {
				var node = new Node(NodeKind.Object, null);
				foreach (DictionaryEntry entry in dictionary) {
					var key = FormatScalar(entry.Key);
					node.Members.Add(new Member(new Column(key, key), Describe(entry.Value, depth + 1, path)));
				}
				return node;
			}

			// A list's columns are its element type's members followed by any other member an entry has, so an empty list keeps its columns.
			var list = new Node(NodeKind.List, null);
			foreach (var item in (IEnumerable)value)
				list.Items.Add(Describe(item, depth + 1, path));
			var columns = new List<Column>();
			var type = value.GetType();
			var elementType = type.IsArray ? type.GetElementType()
				: type.GetInterfaces().FirstOrDefault(contract => contract.IsGenericType && contract.GetGenericTypeDefinition() == typeof(IEnumerable<>))?.GetGenericArguments()[0];
			if (elementType != null && elementType != typeof(object) && Options.GetTypeInfo(elementType) is { Kind: JsonTypeInfoKind.Object } elementInfo)
				columns.AddRange(elementInfo.Properties.Where(property => property.Get != null).Select(property => new Column(property.Name, GetCaption(property))));
			foreach (var member in list.Items.Where(item => item.Kind == NodeKind.Object).SelectMany(item => item.Members))
				if (columns.All(column => column.Name != member.Column.Name))
					columns.Add(member.Column);
			list.Columns = columns.Count > 0 && list.Items.All(item => item.Kind == NodeKind.Object) ? columns.ToArray() : new[] { ValueColumn };
			return list;
		} finally {
			if (reference)
				path.Remove(value);
		}
	}

	// Writes a described value at a heading level: scalar members as an Item and Value table, nested content under headings.
	private static void WriteReport(TextWriter report, Node node, int level, bool markdown) {
		// An object's scalar members form one table, and each nested object or list follows under its caption.
		if (node.Kind == NodeKind.Object) {
			var values = node.Members.Where(member => member.Value.Kind is NodeKind.Null or NodeKind.Scalar).ToArray();
			if (values.Length > 0)
				WriteTable(report, markdown ? ItemValueColumns : null, values.Select(member => new[] { member.Column.Caption, member.Value.Text }), markdown);
			foreach (var member in node.Members.Where(member => member.Value.Kind is NodeKind.Object or NodeKind.List)) {
				// A member captioned with nothing is the object's content itself, written in place at the object's own level.
				if (member.Column.Caption.Length == 0) {
					WriteReport(report, member.Value, level, markdown);
					continue;
				}
				WriteHeading(report, member.Column.Caption, level, markdown);
				WriteReport(report, member.Value, level + 1, markdown);
			}
			if (node.Members.Count == 0) {
				report.WriteLine("NO DATA");
				report.WriteLine();
			}
			return;
		}

		// A list is a table over its columns, and an empty one says so beneath its column line.
		if (node.Kind == NodeKind.List) {
			WriteTable(report, node.Columns.Select(column => column.Caption).ToArray(), node.Items.Select(item => node.Columns.Select(column => CellText(item, column)).ToArray()), markdown);
			if (node.Items.Count == 0) {
				report.WriteLine("NO DATA");
				report.WriteLine();
			}
			return;
		}

		// A scalar on its own is its text, so that copying a single value copies the value itself.
		report.WriteLine(markdown ? MarkdownCell(node.Text) : node.Text);
		report.WriteLine();
	}

	// Writes a heading: a Markdown heading of the level, or the text underlined in plain text.
	private static void WriteHeading(TextWriter report, string text, int level, bool markdown) {
		// Markdown has six heading levels, and plain text marks every heading the same way.
		if (markdown)
			report.WriteLine(new string('#', Math.Min(level, 6)) + " " + MarkdownCell(text));
		else {
			report.WriteLine(text);
			report.WriteLine(new string('=', Math.Max(1, text.Length)));
		}
		report.WriteLine();
	}

	// Writes a table whose column line is optional in plain text and always present in Markdown, followed by a blank line.
	private static void WriteTable(TextWriter report, string[] columns, IEnumerable<string[]> rows, bool markdown) {
		// Markdown needs a column line and its separator before the rows.
		if (columns != null) {
			WriteRow(report, columns, markdown);
			if (markdown)
				WriteRow(report, columns.Select(_ => "---").ToArray(), true);
		}

		// Each row follows, then a blank line closes the table.
		foreach (var row in rows)
			WriteRow(report, row, markdown);
		report.WriteLine();
	}

	// Writes one table row as a Markdown pipe row or a tab-separated line that keeps tabs and line breaks visible.
	private static void WriteRow(TextWriter report, string[] cells, bool markdown) {
		// Each format escapes the characters that would end its cell or row.
		if (markdown)
			report.WriteLine("| " + string.Join(" | ", cells.Select(MarkdownCell)) + " |");
		else
			report.WriteLine(string.Join('\t', cells.Select(cell => (cell ?? string.Empty).Replace("\r\n", "\n").Replace('\r', '\n').Replace("\n", "\\n").Replace("\t", "\\t"))));
	}

	// Escapes text so that Markdown shows it literally, with line breaks as <br>.
	private static string MarkdownCell(string value) {
		// Entities and backslashes first, so that the escapes added after them stay intact.
		var literal = (value ?? string.Empty).Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\\", "\\\\");
		foreach (var character in new[] { "|", "`", "*", "_", "[", "]", "#", "~" })
			literal = literal.Replace(character, "\\" + character);
		return literal.Replace("\r\n", "\n").Replace('\r', '\n').Replace("\n", "<br>");
	}

	// The text of one table cell: an object entry's member, or a list entry itself, with nested content as a flat single line.
	private static string CellText(Node row, Column column) {
		// A list's own entries fill the Value column, and an object entry fills the column of its member.
		var node = row.Kind == NodeKind.Object && !ReferenceEquals(column, ValueColumn) ? row.Members.FirstOrDefault(member => member.Column.Name == column.Name)?.Value : row;
		return node?.Kind switch {
			null => string.Empty,
			NodeKind.List or NodeKind.Object => FlatSingleLine(node, false),
			_ => node.Text
		};
	}

	// Writes a described value on one line: members as "Caption: value" separated by commas, nested objects in braces, lists in brackets.
	private static string FlatSingleLine(Node node, bool outermost) {
		// An object's members are pairs, except one captioned with nothing, whose content is written in place.
		if (node.Kind == NodeKind.Object) {
			var members = string.Join(", ", node.Members
				.Select(member => member.Column.Caption.Length == 0 ? FlatSingleLine(member.Value, true) : member.Column.Caption + ": " + FlatSingleLine(member.Value, false))
				.Where(text => text.Length > 0));
			return outermost ? members : "{" + members + "}";
		}

		// A list's entries are bracketed, and a scalar keeps its text with every line break and tab as a space.
		if (node.Kind == NodeKind.List)
			return "[" + string.Join(", ", node.Items.Select(item => FlatSingleLine(item, false))) + "]";
		return node.Text.Replace("\r\n", " ").Replace('\r', ' ').Replace('\n', ' ').Replace('\t', ' ');
	}

	// Writes a described value inside its element: text for a scalar, an element per member and an Item element per entry.
	private static void WriteXml(XmlWriter writer, Node node) {
		// A missing value leaves its element empty.
		switch (node.Kind) {
			case NodeKind.Scalar:
				// XML cannot hold control characters, so each one reads as the replacement character.
				writer.WriteString(string.Concat(node.Text.Select(character => XmlConvert.IsXmlChar(character) || char.IsSurrogate(character) ? character : (char)0xFFFD)));
				break;
			case NodeKind.Object:
				foreach (var member in node.Members) {
					writer.WriteStartElement(XmlConvert.EncodeLocalName(member.Column.Name));
					WriteXml(writer, member.Value);
					writer.WriteEndElement();
				}
				break;
			case NodeKind.List:
				foreach (var item in node.Items) {
					writer.WriteStartElement("Item");
					WriteXml(writer, item);
					writer.WriteEndElement();
				}
				break;
		}
	}

	#region Inner Types

	/// <summary>What a described value is.</summary>
	private enum NodeKind {
		/// <summary>A missing value.</summary>
		Null,

		/// <summary>A value written as one piece of text.</summary>
		Scalar,

		/// <summary>A value written as its named members.</summary>
		Object,

		/// <summary>A value written as its entries.</summary>
		List
	}

	/// <summary>A value described once, then written by every format.</summary>
	private sealed class Node {
		/// <summary>Creates a node of a kind, with the text of a scalar or missing value.</summary>
		public Node(NodeKind kind, string text) {
			// Only a scalar or missing value has text.
			Kind = kind;
			Text = text;
		}

		/// <summary>What the value is.</summary>
		public NodeKind Kind { get; }

		/// <summary>The text of a scalar or missing value.</summary>
		public string Text { get; }

		/// <summary>The members of an object.</summary>
		public List<Member> Members { get; } = new();

		/// <summary>The entries of a list.</summary>
		public List<Node> Items { get; } = new();

		/// <summary>The columns a list is tabled by.</summary>
		public Column[] Columns { get; set; }
	}

	#endregion
}
