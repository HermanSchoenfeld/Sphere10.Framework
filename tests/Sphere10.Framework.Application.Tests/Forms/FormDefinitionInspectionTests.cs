// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Serialization;
using NUnit.Framework;

namespace Sphere10.Framework.Application.Tests;

/// <summary>
/// <see cref="FormDefinition.Inspect"/> reads the text an author typed and names every problem with its control and its place in
/// that text, and <see cref="FormDefinition.GetProblems"/> names the control of each problem of a definition. What Inspect says is
/// not read is compared with what .NET's serializer itself passes over, so that the two cannot drift apart unnoticed.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class FormDefinitionInspectionTests {

	// A definition with one of each mistake an author makes among declarations, controls and rules, each on a line of its own.
	private const string Mistaken = """
		<Form name="mistaken">
		  <DataSource name="Sizes"><Option value="s">Small</Option></DataSource>
		  <DataSource name="Sizes"/>
		  <ValidationRules name="Code">
		    <Length/>
		  </ValidationRules>
		  <Section id="Main" title="Main">
		    <Fields>
		      <TextBox label="Name"/>
		      <TextBox id="Email" label="Email"/>
		      <EmailBox id="Email" label="Again">
		        <Rules>
		          <Pattern value="\d+"/>
		          <EqualTo field="Missing"/>
		        </Rules>
		      </EmailBox>
		      <FieldRepeater id="Rows">
		        <Fields><TextBox id="Cell{@}"/></Fields>
		      </FieldRepeater>
		    </Fields>
		  </Section>
		</Form>
		""";

	// A definition that can be bound and holds what the vocabulary does not know, a second title and text where none is read.
	private const string Loose = """
		<Form name="loose" colour="red">
		  <Title>One</Title>
		  <Title>Two</Title>
		  <Heading>Hello</Heading>
		  <Section id="Main" titel="Main">
		    <Fields>
		      <TextBox id="A" lable="Name">Name</TextBox>
		      <TextArea id="B"/>
		    </Fields>
		  </Section>
		</Form>
		""";

	// A definition with something unknown in every kind of place: declarations, rows, lists of options and rules, and after the submit options.
	private const string Untidy = """
		<Form name="untidy" bogus="1" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xsi:noNamespaceSchemaLocation="forms.xsd">
		  <Unknown a="b"><Inner/></Unknown>
		  <DataSource name="Sizes" kind="x"><Option value="s" data="x">Small</Option><Extra/></DataSource>
		  <ValidationRules name="Code"><Length max="3" unit="x"/><Odd/></ValidationRules>
		  <Section id="Main" colour="red">
		    stray text
		    <Fields>
		      <Columns id="Row">
		        <TextBox id="A" nope="1"/>
		        <Colum/>
		        <Column width="6"><TextBox id="B"/><Rules/></Column>
		      </Columns>
		      <DropDownList id="C" datasource="Sizes"><Option value="x">X</Option><Choice/></DropDownList>
		      <NumberBox id="D"><Rules><Range min="1" step="2"/><Nope/></Rules></NumberBox>
		      <Section id="Inner"><Field/></Section>
		      <Label>Read text</Label>
		    </Fields>
		  </Section>
		  <Submit text="Go" colour="x"/>
		  <Submit text="Again"/>
		  <Section id="Second"/>
		  <DataSource name="Later"/>
		</Form>
		""";

	private static readonly XmlSerializer Serializer = new(typeof(FormDefinition));

	/// <summary>The files of the fixtures in both syntaxes, the SH2 definitions among them.</summary>
	public static IEnumerable<string> SoundForms
		=> FormFixtures.PairedForms.SelectMany(name => new[] { name + ".xml", name + ".json" }).Concat(FormFixtures.LegacyForms);

	/// <summary>XML definitions with and without something the serializer passes over, each named by what it is.</summary>
	public static IEnumerable<TestCaseData> XmlTexts
		=> SoundForms.Where(name => name.EndsWith(".xml")).Select(name => new TestCaseData(FormFixtures.ReadText(name)).SetArgDisplayNames(name))
			.Append(new TestCaseData(Mistaken).SetArgDisplayNames(nameof(Mistaken)))
			.Append(new TestCaseData(Loose).SetArgDisplayNames(nameof(Loose)))
			.Append(new TestCaseData(Untidy).SetArgDisplayNames(nameof(Untidy)));

	/// <summary>Every form of the fixtures is read as <see cref="FormDefinition.Read"/> reads it, with no problem and nothing unread.</summary>
	[TestCaseSource(nameof(SoundForms))]
	public void ASoundDefinitionIsReadWithoutProblems(string name) {
		// Inspect the text of the file.
		var text = FormFixtures.ReadText(name);
		var inspection = FormDefinition.Inspect(text);

		// It is the definition Read gives, and nothing is wrong with it.
		Assert.That(inspection.Problems, Is.Empty);
		Assert.That(inspection.HasErrors, Is.False);
		Assert.That(inspection.Definition.WriteJson(), Is.EqualTo(FormDefinition.Read(text).WriteJson()));
	}

	/// <summary>Each mistake of an XML definition is an error that names its control and stands at the line of the element to fix.</summary>
	[Test]
	public void AMistakeNamesItsControlAndItsLine() {
		// Inspect a definition with seven mistakes.
		var inspection = FormDefinition.Inspect(Mistaken);

		// The definition was read, and each mistake stands at its element: a declaration, a rule, a field without an identifier,
		// the second field to use one, and a repeater.
		Assert.That(inspection.Definition.Name, Is.EqualTo("mistaken"));
		Assert.That(inspection.HasErrors, Is.True);
		Assert.That(inspection.Problems.Select(Describe), Is.EqualTo(new[] {
			"Error 3,3 [Sizes] The name 'Sizes' is declared 2 times",
			"Error 5,5 [Code] A Length rule has no usable limits (min 0, max 0)",
			"Error 9,7 [] The FormTextBox labelled 'Name' has no id",
			"Error 11,7 [Email] The id 'Email' is used by 2 controls",
			@"Error 13,11 [Email] The Pattern rule '\d+' has no message, and no default can describe a regular expression",
			"Error 14,11 [Email] An EqualTo rule names the field 'Missing', which the form does not have",
			"Error 17,7 [Rows] The FieldRepeater 'Rows' names no data source"
		}));
	}

	/// <summary>What the text holds that is not read is a warning at its own place, and the definition can still be bound.</summary>
	[Test]
	public void WhatIsNotReadIsAWarningAtItsPlace() {
		// Inspect a definition with an unknown attribute and element at each level, a second title and text in a field.
		var inspection = FormDefinition.Inspect(Loose);

		// Nothing is an error, and each of them is named where it stands, after the control it stands in.
		Assert.That(inspection.HasErrors, Is.False);
		Assert.That(inspection.Definition.Title, Is.EqualTo("One"));
		Assert.That(inspection.Definition.GetAllFields().Select(field => field.ID), Is.EqualTo(new[] { "A" }));
		Assert.That(inspection.Problems.Select(Describe), Is.EqualTo(new[] {
			"Warning 1,20 [] The attribute 'colour' is not known on 'Form' and is not read",
			"Warning 3,3 [] The element 'Title' is written more than once inside 'Form', and only the first is read",
			"Warning 4,3 [] The element 'Heading' is not known inside 'Form' and is not read",
			"Warning 5,22 [Main] The attribute 'titel' is not known on 'Section' and is not read",
			"Warning 7,23 [A] The attribute 'lable' is not known on 'TextBox' and is not read",
			"Warning 7,36 [A] The text inside 'TextBox' is not read",
			"Warning 8,7 [Main] The element 'TextArea' is not known inside 'Fields' and is not read"
		}));
	}

	/// <summary>A list written twice loses the first, which the serializer does without a word and Inspect says.</summary>
	[Test]
	public void AListWrittenTwiceIsNamed() {
		// A section with two lists of fields.
		const string xml = """
			<Form name="twice">
			  <Section id="Main">
			    <Fields>
			      <TextBox id="A"/>
			    </Fields>
			    <Fields>
			      <TextBox id="B"/>
			    </Fields>
			  </Section>
			</Form>
			""";
		var inspection = FormDefinition.Inspect(xml);

		// Only the second was read, and the first is named.
		Assert.That(inspection.Definition.GetAllFields().Select(field => field.ID), Is.EqualTo(new[] { "B" }));
		Assert.That(inspection.Problems.Select(Describe),
			Is.EqualTo(new[] { "Warning 3,5 [Main] The element 'Fields' is written more than once inside 'Section', and only the last is read" }));
	}

	/// <summary>Text that cannot be read gives no definition and one error, at the place its reader stopped.</summary>
	[TestCase("<Form>\n  <Section>\n</Form>", 3, 3, "The XML cannot be read. The 'Section' start tag")]
	[TestCase("<Form>\n <Section>\n  <Fields>\n   <TextBox id=\"A\" required=\"maybe\"/>\n  </Fields>\n </Section>\n</Form>", 4, 20, "The definition cannot be read. ")]
	[TestCase("<Form>\n <Section display=\"sometimes\"/>\n</Form>", 2, 11, "The definition cannot be read. 'sometimes' is not a value of FormDisplayPolicy")]
	[TestCase("<Other/>", 1, 2, "The definition cannot be read. ")]
	[TestCase("<!DOCTYPE Form [<!ENTITY a \"b\">]>\n<Form><Title>&a;</Title></Form>", 0, 0, "The XML cannot be read. ")]
	[TestCase("{ \"name\": \"x\",\n  \"sections\": [ { \"fields\" [ ] } ] }", 2, 27, "The JSON cannot be read. ")]
	[TestCase("{ \"sections\": [ {\n \"fields\": [ { \"type\": \"nopeBox\" } ] } ] }", 2, 32, "The JSON cannot be read. The type 'nopeBox' names no FormControl. ")]
	[TestCase("{ \"sections\": [ { \"fields\": [\n { \"id\": \"A\" } ] } ] }", 2, 2, "The JSON cannot be read. An object has no 'type', so no FormControl can be read from it. ")]
	[TestCase("{ \"sections\": [ { \"fields\": [\n { \"type\": \"textBox\", \"required\": \"maybe\" } ] } ] }", 2, 41, "The JSON cannot be read. ")]
	[TestCase("", 0, 0, "The text holds no definition")]
	[TestCase(" \r\n\t", 0, 0, "The text holds no definition")]
	[TestCase("null", 0, 0, "The text holds no definition")]
	public void TextThatCannotBeReadIsOneError(string text, int line, int column, string message) {
		// Inspect the text, which never throws.
		var inspection = FormDefinition.Inspect(text);
		var problem = inspection.Problems.Single();

		// There is no definition, and the one problem is an error at the reader's place.
		Assert.That(inspection.Definition, Is.Null);
		Assert.That(inspection.HasErrors, Is.True);
		Assert.That(problem.Severity, Is.EqualTo(LogLevel.Error));
		Assert.That(problem.Message, Does.StartWith(message));
		Assert.That((problem.Line, problem.Column), Is.EqualTo((line, column)));
		Assert.That(problem.ControlID, Is.Null);
	}

	/// <summary>A place is one in the text as it was typed, also when white space stands before the definition or its declaration.</summary>
	[TestCase("<Form><Section><Fields><TextBox/></Fields></Section></Form>", 1, 24)]
	[TestCase("\n\n<Form>\n <Section><Fields><TextBox/></Fields></Section>\n</Form>", 4, 19)]
	[TestCase("\r\n\n  <?xml version=\"1.0\"?>\n<Form>\n <Section><Fields><TextBox/></Fields></Section>\n</Form>", 5, 19)]
	[TestCase("\n  <?xml version=\"1.0\"?><Form><Section><Fields><TextBox/></Fields></Section></Form>", 2, 47)]
	public void APlaceIsOneInTheTextAsItWasTyped(string text, int line, int column) {
		// A text box without an identifier is the one problem of each text.
		var problem = FormDefinition.Inspect(text).Problems.Single();

		// It stands where the author typed the text box.
		Assert.That(Describe(problem), Is.EqualTo($"Error {line},{column} [] The FormTextBox labelled '' has no id"));
		Assert.That(text.Split('\n')[line - 1].Substring(column - 1), Does.StartWith("<TextBox/>"));
	}

	/// <summary>The same mistakes written as JSON are the same errors as in XML, each at the object to fix.</summary>
	[Test]
	public void AMistakeInJsonNamesItsControlAndItsLine() {
		// The definition of the XML test, with each object of a mistake on a line of its own.
		var inspection = FormDefinition.Inspect("""
			{ "name": "mistaken",
			  "dataSources": [ { "name": "Sizes", "options": [ { "value": "s", "text": "Small" } ] },
			    { "name": "Sizes" } ],
			  "validationRules": [ { "name": "Code", "rules": [
			    { "type": "length" } ] } ],
			  "sections": [ { "id": "Main", "title": "Main", "fields": [
			    { "type": "textBox", "label": "Name" },
			    { "type": "textBox", "id": "Email", "label": "Email" },
			    { "type": "emailBox", "id": "Email", "label": "Again", "rules": [
			      { "type": "pattern", "value": "\\d+" },
			      { "type": "equalTo", "field": "Missing" } ] },
			    { "type": "fieldRepeater", "id": "Rows", "fields": [ { "type": "textBox", "id": "Cell{@}" } ] } ] } ] }
			""");

		// The messages and the controls are those of the XML definition, and the places are those of the JSON.
		Assert.That(inspection.Problems.Select(Describe), Is.EqualTo(new[] {
			"Error 3,5 [Sizes] The name 'Sizes' is declared 2 times",
			"Error 5,5 [Code] A Length rule has no usable limits (min 0, max 0)",
			"Error 7,5 [] The FormTextBox labelled 'Name' has no id",
			"Error 9,5 [Email] The id 'Email' is used by 2 controls",
			@"Error 10,7 [Email] The Pattern rule '\d+' has no message, and no default can describe a regular expression",
			"Error 11,7 [Email] An EqualTo rule names the field 'Missing', which the form does not have",
			"Error 12,5 [Rows] The FieldRepeater 'Rows' names no data source"
		}));
		Assert.That(inspection.Problems.Select(problem => problem.Message), Is.EqualTo(FormDefinition.Inspect(Mistaken).Problems.Select(problem => problem.Message)));
	}

	/// <summary>What a JSON definition holds that is not read is a warning at the property's name, and the definition can still be bound.</summary>
	[Test]
	public void WhatIsNotReadInJsonIsAWarningAtItsPlace() {
		// Unknown properties at each level, one written twice, one in another case, which is read, and text after the end.
		var inspection = FormDefinition.Inspect("""
			{ "name": "loose", "colour": "red",
			  "title": "One",
			  "title": "Two",
			  "dataSources": [ { "name": "S", "kind": 1, "options": [ { "value": "a", "data": { "any": "thing" }, "extra": [ 1 ] } ] } ],
			  /* a comment is left alone */
			  "sections": [ { "type": "section", "id": "Main", "titel": "Main", "FIELDS": [
			      { "type": "textBox", "id": "A", "lable" : "Name",
			        "rules": [ { "type": "length", "max": 3, "unit": "x" } ] } ] } ],
			  "submit": { "text": "Go", "color": "x" } }
			trailing
			""");

		// Nothing is an error, and each is named where it stands, after the control it stands in.
		Assert.That(inspection.HasErrors, Is.False);
		Assert.That(inspection.Definition.Title, Is.EqualTo("Two"));
		Assert.That(inspection.Definition.GetAllFields().Select(field => field.ID), Is.EqualTo(new[] { "A" }));
		Assert.That(inspection.Problems.Select(Describe).SkipLast(1), Is.EqualTo(new[] {
			"Warning 1,20 [] The property 'colour' is not known in 'Form' and is not read",
			"Warning 2,3 [] The property 'title' is written more than once in 'Form', and only the last is read",
			"Warning 4,35 [S] The property 'kind' is not known in 'dataSources' and is not read",
			"Warning 4,103 [S] The property 'extra' is not known in 'options' and is not read",
			"Warning 6,52 [Main] The property 'titel' is not known in 'section' and is not read",
			"Warning 7,39 [A] The property 'lable' is not known in 'textBox' and is not read",
			"Warning 8,50 [A] The property 'unit' is not known in 'length' and is not read",
			"Warning 9,29 [] The property 'color' is not known in 'submit' and is not read"
		}));
		Assert.That(inspection.Problems[^1].Message, Is.EqualTo("The text after the end of the definition is not read"));
		Assert.That(inspection.Problems[^1].Line, Is.EqualTo(10));
	}

	/// <summary>The lenient JSON that the serializer also reads keeps its places, whatever ends its lines.</summary>
	[TestCase("{ name: 'x',\r\n  sections: [ { fields: [ { type: 'textBox', id: 'A', nope: 1, } ] } ] }", 2, 55)]
	[TestCase("{ 'name': 'x',\r  'sections': [ { 'fields': [ { 'type': 'textBox', 'id': 'A', 'nope': 1 } ] } ] }", 2, 63)]
	[TestCase("\n\n{ \"sections\": [ { \"fields\": [ { \"type\": \"textBox\", \"id\": \"A\",\n\"nope\"\n: 1 } ] } ] }", 5, 1)]
	public void APlaceInLenientJsonIsOneInTheText(string json, int line, int column) {
		// The unknown property is the one problem of each text. A name apart from its colon is placed at the colon's line.
		var problem = FormDefinition.Inspect(json).Problems.Single();
		Assert.That(Describe(problem), Is.EqualTo($"Warning {line},{column} [A] The property 'nope' is not known in 'textBox' and is not read"));
	}

	/// <summary>What Inspect reports as not read is exactly what .NET's serializer passes over, and both read the same definition.</summary>
	[TestCaseSource(nameof(XmlTexts))]
	public void WhatIsReportedUnreadIsWhatTheSerializerPassesOver(string xml) {
		// Read with the serializer itself and collect what it reports. An attribute in a namespace is left out, as Inspect leaves it alone.
		var passed = new List<string>();
		var events = new XmlDeserializationEvents {
			OnUnknownElement = (_, unknown) => passed.Add("element " + unknown.Element.Name),
			OnUnknownAttribute = (_, unknown) => passed.AddRange(unknown.Attr.NamespaceURI.Length == 0 ? ["attribute " + unknown.Attr.Name] : []),
			OnUnknownNode = (_, unknown) => passed.AddRange(unknown.NodeType == XmlNodeType.Text ? ["text"] : [])
		};
		using var reader = new XmlTextReader(new StringReader(xml)) { WhitespaceHandling = WhitespaceHandling.Significant };
		var read = (FormDefinition)Serializer.Deserialize(reader, events);

		// Inspect's warnings name the same things. A list written twice is its own finding, which the serializer has no event for.
		var inspection = FormDefinition.Inspect(xml);
		var reported = inspection.Problems
			.Where(problem => problem.Severity == LogLevel.Warning && !problem.Message.EndsWith("only the last is read"))
			.Select(problem => problem.Message.StartsWith("The text") ? "text" : Regex.Replace(problem.Message, "^The (attribute|element) '([^']+)'.*$", "$1 $2"));
		Assert.That(reported, Is.EquivalentTo(passed));
		Assert.That(inspection.Definition.WriteJson(), Is.EqualTo(read.WriteJson()));
	}

	/// <summary>A problem of a definition names the control, the data source or the set of rules it concerns.</summary>
	[TestCase("""{ "sections": [ { "fields": [ { "type": "textBox", "label": "Name" } ] } ] }""", "has no id", null)]
	[TestCase("""{ "sections": [ { "fields": [ { "type": "textBox", "id": "A" }, { "type": "emailBox", "id": "A" } ] } ] }""", "is used by 2 controls", "A")]
	[TestCase("""{ "sections": [ { "id": "S", "fields": [ null ] } ] }""", "holds an empty entry", "S")]
	[TestCase("""{ "sections": [ { "fields": [ { "type": "fieldRepeater", "id": "R" } ] } ] }""", "names no data source", "R")]
	[TestCase("""{ "sections": [ { "fields": [ { "type": "column", "id": "C" } ] } ] }""", "A column stands outside a row of columns", "C")]
	[TestCase("""{ "sections": [ { "fields": [ { "type": "columns", "id": "Out", "fields": [ { "type": "columns", "id": "In" } ] } ] } ] }""", "holds another row", "In")]
	[TestCase("""{ "sections": [ { "fields": [ { "type": "numberBox", "id": "N", "rules": [ { "type": "range" } ] } ] } ] }""", "A Range rule has neither", "N")]
	[TestCase("""{ "sections": [ { "fields": [ { "type": "textBox", "id": "T", "rules": [ null ] } ] } ] }""", "A list of rules holds an empty entry", "T")]
	[TestCase("""{ "sections": [ { "fields": [ { "type": "textBox", "id": "T", "rules": [ { "type": "equalTo", "field": "B" } ] } ] } ] }""", "names the field 'B'", "T")]
	[TestCase("""{ "validationRules": [ { "name": "V", "rules": [ { "type": "count" } ] } ], "sections": [] }""", "A Count rule has no usable limits", "V")]
	[TestCase("""{ "dataSources": [ { "name": "D" }, { "name": "D" } ], "sections": [] }""", "The name 'D' is declared 2 times", "D")]
	[TestCase("""{ "dataSources": [ { "provider": "url" } ], "sections": [] }""", "has no name", null)]
	public void AProblemNamesWhatItConcerns(string json, string message, string controlID) {
		// The one problem of the definition.
		var problem = FormDefinition.ReadJson(json).GetProblems().Single();

		// It is an error about that control, and a definition alone has no place to give.
		Assert.That(problem.Severity, Is.EqualTo(LogLevel.Error));
		Assert.That(problem.Message, Does.Contain(message));
		Assert.That(problem.ControlID, Is.EqualTo(controlID));
		Assert.That((problem.Line, problem.Column), Is.EqualTo((0, 0)));
	}

	/// <summary><see cref="FormDefinition.Validate"/> gives the messages of the problems, so the two cannot say different things.</summary>
	[Test]
	public void ValidateGivesTheMessagesOfTheProblems() {
		// A definition with seven mistakes, and one with none.
		var mistaken = FormDefinition.ReadXml(Mistaken);
		var sound = FormFixtures.Read("Everything.xml");

		// The result fails with exactly the messages of the problems, in their order, and succeeds without any.
		Assert.That(mistaken.GetProblems(), Has.Length.EqualTo(7));
		Assert.That(mistaken.Validate().IsFailure, Is.True);
		Assert.That(mistaken.Validate().ErrorMessages, Is.EqualTo(mistaken.GetProblems().Select(problem => problem.Message)));
		Assert.That(sound.GetProblems(), Is.Empty);
		Assert.That(sound.Validate().IsSuccess, Is.True);
	}

	// A problem as one line of text: its severity, its place, its control and its message.
	private static string Describe(FormDefinitionProblem problem)
		=> $"{problem.Severity} {problem.Line},{problem.Column} [{problem.ControlID}] {problem.Message}";
}
