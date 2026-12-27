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
using Sphere10.Framework.Data.Forms;
using File = System.IO.File;

namespace Sphere10.Framework.Data.Tests.Forms;

/// <summary>
/// <see cref="FormInspector.Inspect"/> reads the text an author typed and names every problem with its block and its place in
/// that text, and <see cref="FormExtensions.GetProblems"/> names the block of each problem of a form. What the markup holds that
/// is not read is named by the form markup reader (FormMarkup), whose own tests check it in full; these tests check that it reaches the inspection.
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


	/// <summary>The files of the fixtures in both syntaxes, the SH2 definitions among them.</summary>
	public static IEnumerable<string> SoundForms
		=> FormFixtures.PairedForms.SelectMany(name => new[] { name + ".xml", name + ".json" }).Concat(FormFixtures.LegacyForms);

	/// <summary>Every form of the fixtures is read as <see cref="FormMarkup.Read"/> reads it, with no problem and nothing unread.</summary>
	[TestCaseSource(nameof(SoundForms))]
	public void ASoundDefinitionIsReadWithoutProblems(string name) {
		// Inspect the text of the file.
		var text = FormFixtures.ReadText(name);
		var inspection = FormInspector.Inspect(text);

		// It is the definition Read gives, and nothing is wrong with it.
		Assert.That(inspection.Problems, Is.Empty);
		Assert.That(inspection.HasErrors, Is.False);
		Assert.That(FormMarkup.WriteJson(inspection.Form), Is.EqualTo(FormMarkup.WriteJson(FormMarkup.Read(text))));
	}

	/// <summary>Each mistake of an XML definition is an error that names its control and stands at the line of the element to fix.</summary>
	[Test]
	public void AMistakeNamesItsControlAndItsLine() {
		// Inspect a definition with seven mistakes.
		var inspection = FormInspector.Inspect(Mistaken);

		// The definition was read, and each mistake stands at its element: a declaration, a rule, a field without an identifier,
		// the second field to use one, and a repeater.
		Assert.That(inspection.Form.Name, Is.EqualTo("mistaken"));
		Assert.That(inspection.HasErrors, Is.True);
		Assert.That(inspection.Problems.Select(Describe), Is.EqualTo(new[] {
			"Error 3,3 [Sizes] The name 'Sizes' is declared 2 times",
			"Error 5,5 [Code] A Length rule has no usable limits (min 0, max 0)",
			"Error 9,7 [] The TextBox labelled 'Name' has no id",
			"Error 11,7 [Email] The id 'Email' is used by 2 blocks",
			@"Error 13,11 [Email] The Pattern rule '\d+' has no message, and no default can describe a regular expression",
			"Error 14,11 [Email] An EqualTo rule names the field 'Missing', which the form does not have",
			"Error 17,7 [Rows] The FieldRepeater 'Rows' names no data source"
		}));
	}

	/// <summary>A mistaken captcha stands at the line of its element, which is Captcha though its class is <see cref="CaptchaBlock"/>.</summary>
	[Test]
	public void AMistakenCaptchaStandsAtItsElement() {
		// A captcha that names a submit button the form does not have.
		var inspection = FormInspector.Inspect("<Form name=\"f\">\n <Section>\n  <TextBox id=\"A\" />\n  <Captcha id=\"Robot\" submit=\"send\" />\n </Section>\n</Form>");

		// The one problem stands at the captcha's element.
		Assert.That(inspection.Problems.Select(Describe), Is.EqualTo(new[] { "Error 4,3 [Robot] The captcha names the submit button 'send', which the form does not have" }));
	}

	/// <summary>
	/// What the markup holds that is not read is a warning at its own place, after the block it stands in, in the markup reader's words, and
	/// the form can still be bound.
	/// </summary>
	[Test]
	public void WhatIsNotReadIsAWarningAtItsPlace() {
		// Inspect a form with an unknown attribute and element at each level, a second title and text in a field.
		var inspection = FormInspector.Inspect(Loose);

		// Nothing is an error, what is known is read, and each of the rest is named where it stands.
		Assert.That(inspection.HasErrors, Is.False);
		Assert.That(inspection.Form.Title, Is.EqualTo("One"));
		Assert.That(inspection.Form.GetAllFields().Select(field => field.Id), Is.EqualTo(new[] { "A" }));
		Assert.That(inspection.Problems.Select(Describe), Is.EqualTo(new[] {
			"Warning 1,20 [] <Form> has no attribute colour. It is left out.",
			"Warning 3,4 [] <Title> is not allowed in <Form>. It is left out.",
			"Warning 4,4 [] <Heading> is not allowed in <Form>. It is left out.",
			"Warning 5,22 [Main] <Section> has no attribute titel. It is left out.",
			"Warning 7,23 [A] <TextBox> has no attribute lable. It is left out.",
			"Warning 7,42 [] <TextBox> holds no text, so \"Name\" is left out.",
			"Warning 8,8 [Main] <TextArea> is not allowed in <Fields>. It is left out."
		}));
	}

	/// <summary>Markup whose root is not a form says that it holds no form, and is read no further.</summary>
	[Test]
	public void MarkupWithoutAFormSaysSo() {
		// Inspect markup with another element at its root.
		var inspection = FormInspector.Inspect("<Other/>");

		// There is no form, and the problems say why.
		Assert.That(inspection.Form, Is.Null);
		Assert.That(inspection.Problems.Select(Describe), Is.EqualTo(new[] {
			"Error 1,1 [] The markup holds no form: its root has to be one <Form>."
		}));
	}

	/// <summary>Blocks written in two <c>&lt;Fields&gt;</c> lists, as an old shape could, are all read, in their order.</summary>
	[Test]
	public void ListsWrittenTwiceAreBothRead() {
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
		var inspection = FormInspector.Inspect(xml);

		// Both were read, and nothing is wrong.
		Assert.That(inspection.Form.GetAllFields().Select(field => field.Id), Is.EqualTo(new[] { "A", "B" }));
		Assert.That(inspection.Problems, Is.Empty);
	}

	/// <summary>Text that cannot be read gives no definition and one error, at the place its reader stopped.</summary>
	[TestCase("<Form>\n  <Section>\n</Form>", 3, 3, "The 'Section' start tag")]
	[TestCase("<Form>\n <Section>\n  <Fields>\n   <TextBox id=\"A\" required=\"maybe\"/>\n  </Fields>\n </Section>\n</Form>", 4, 20, "The string 'maybe' is not a valid Boolean value.")]
	[TestCase("<Form>\n <Section display=\"sometimes\"/>\n</Form>", 2, 11, "'sometimes' is not a value of FormDisplayPolicy")]
	[TestCase("<!DOCTYPE Form [<!ENTITY a \"b\">]>\n<Form><Title>&a;</Title></Form>", 1, 3, "Unexpected DTD declaration.")]
	[TestCase("{ \"name\": \"x\",\n  \"sections\": [ { \"fields\" [ ] } ] }", 2, 27, "The JSON cannot be read. ")]
	[TestCase("{ \"sections\": [ {\n \"fields\": [ { \"type\": \"nopeBox\" } ] } ] }", 2, 32, "The JSON cannot be read. The type 'nopeBox' names no FormBlock. ")]
	[TestCase("{ \"sections\": [ { \"fields\": [\n { \"id\": \"A\" } ] } ] }", 2, 2, "The JSON cannot be read. An object has no 'type', so no FormBlock can be read from it. ")]
	[TestCase("{ \"sections\": [ { \"fields\": [\n { \"type\": \"textBox\", \"required\": \"maybe\" } ] } ] }", 2, 41, "The JSON cannot be read. ")]
	[TestCase("", 0, 0, "The text holds no form")]
	[TestCase(" \r\n\t", 0, 0, "The text holds no form")]
	[TestCase("null", 0, 0, "The text holds no form")]
	public void TextThatCannotBeReadIsOneError(string text, int line, int column, string message) {
		// Inspect the text, which never throws.
		var inspection = FormInspector.Inspect(text);
		var problem = inspection.Problems.Single();

		// There is no definition, and the one problem is an error at the reader's place.
		Assert.That(inspection.Form, Is.Null);
		Assert.That(inspection.HasErrors, Is.True);
		Assert.That(problem.Severity, Is.EqualTo(LogLevel.Error));
		Assert.That(problem.Message, Does.StartWith(message));
		Assert.That((problem.Line, problem.Column), Is.EqualTo((line, column)));
		Assert.That(problem.BlockId, Is.Null);
	}

	/// <summary>A place is one in the text as it was typed, also when white space stands before the definition or its declaration.</summary>
	[TestCase("<Form><Section><Fields><TextBox/></Fields></Section></Form>", 1, 24)]
	[TestCase("\n\n<Form>\n <Section><Fields><TextBox/></Fields></Section>\n</Form>", 4, 19)]
	[TestCase("\r\n\n  <?xml version=\"1.0\"?>\n<Form>\n <Section><Fields><TextBox/></Fields></Section>\n</Form>", 5, 19)]
	[TestCase("\n  <?xml version=\"1.0\"?><Form><Section><Fields><TextBox/></Fields></Section></Form>", 2, 47)]
	public void APlaceIsOneInTheTextAsItWasTyped(string text, int line, int column) {
		// A text box without an identifier is the one problem of each text.
		var problem = FormInspector.Inspect(text).Problems.Single();

		// It stands where the author typed the text box.
		Assert.That(Describe(problem), Is.EqualTo($"Error {line},{column} [] The TextBox labelled '' has no id"));
		Assert.That(text.Split('\n')[line - 1].Substring(column - 1), Does.StartWith("<TextBox/>"));
	}

	/// <summary>The same mistakes written as JSON are the same errors as in XML, each at the object to fix.</summary>
	[Test]
	public void AMistakeInJsonNamesItsControlAndItsLine() {
		// The definition of the XML test, with each object of a mistake on a line of its own.
		var inspection = FormInspector.Inspect("""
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
			"Error 7,5 [] The TextBox labelled 'Name' has no id",
			"Error 9,5 [Email] The id 'Email' is used by 2 blocks",
			@"Error 10,7 [Email] The Pattern rule '\d+' has no message, and no default can describe a regular expression",
			"Error 11,7 [Email] An EqualTo rule names the field 'Missing', which the form does not have",
			"Error 12,5 [Rows] The FieldRepeater 'Rows' names no data source"
		}));
		Assert.That(inspection.Problems.Select(problem => problem.Message), Is.EqualTo(FormInspector.Inspect(Mistaken).Problems.Select(problem => problem.Message)));
	}

	/// <summary>What a JSON definition holds that is not read is a warning at the property's name, and the definition can still be bound.</summary>
	[Test]
	public void WhatIsNotReadInJsonIsAWarningAtItsPlace() {
		// Unknown properties at each level, one written twice, one in another case, which is read, and text after the end.
		var inspection = FormInspector.Inspect("""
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
		Assert.That(inspection.Form.Title, Is.EqualTo("Two"));
		Assert.That(inspection.Form.GetAllFields().Select(field => field.Id), Is.EqualTo(new[] { "A" }));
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
		var problem = FormInspector.Inspect(json).Problems.Single();
		Assert.That(Describe(problem), Is.EqualTo($"Warning {line},{column} [A] The property 'nope' is not known in 'textBox' and is not read"));
	}

	/// <summary>Whatever the markup holds that is not read is named at its own place, and the form is read as it is without it.</summary>
	[Test]
	public void WhatIsNotReadInMarkupIsNamed() {
		// Inspect a form with something unknown in every kind of place.
		var inspection = FormInspector.Inspect(Untidy);

		// Each unknown name is in a problem with a place, and what is known is read.
		var messages = string.Join("\n", inspection.Problems.Select(problem => problem.Message));
		foreach (var unknown in new[] { "bogus", "Unknown", "kind", "Extra", "unit", "Odd", "colour", "nope", "Colum", "Choice", "step", "Nope", "Field" })
			Assert.That(messages, Does.Contain(unknown), unknown);
		Assert.That(inspection.Problems.Select(problem => problem.Line), Is.All.GreaterThan(0));
		Assert.That(inspection.Form, Is.Not.Null);
		Assert.That(inspection.Form.GetAllFields().Select(field => field.Id), Is.SupersetOf(new[] { "A", "B", "C", "D" }));
	}
	/// <summary>A problem of a definition names the control, the data source or the set of rules it concerns.</summary>
	[TestCase("""{ "sections": [ { "fields": [ { "type": "textBox", "label": "Name" } ] } ] }""", "has no id", null)]
	[TestCase("""{ "sections": [ { "fields": [ { "type": "textBox", "id": "A" }, { "type": "emailBox", "id": "A" } ] } ] }""", "is used by 2 blocks", "A")]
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
		var problem = FormMarkup.ReadJson(json).GetProblems().Single();

		// It is an error about that control, and a definition alone has no place to give.
		Assert.That(problem.Severity, Is.EqualTo(LogLevel.Error));
		Assert.That(problem.Message, Does.Contain(message));
		Assert.That(problem.BlockId, Is.EqualTo(controlID));
		Assert.That((problem.Line, problem.Column), Is.EqualTo((0, 0)));
	}

	/// <summary><see cref="FormExtensions.Validate"/> gives the messages of the problems, so the two cannot say different things.</summary>
	[Test]
	public void ValidateGivesTheMessagesOfTheProblems() {
		// A definition with seven mistakes, and one with none.
		var mistaken = FormMarkup.Read(Mistaken);
		var sound = FormFixtures.Read("Everything.xml");

		// The result fails with exactly the messages of the problems, in their order, and succeeds without any.
		Assert.That(mistaken.GetProblems(), Has.Length.EqualTo(7));
		Assert.That(mistaken.Validate().IsFailure, Is.True);
		Assert.That(mistaken.Validate().ErrorMessages, Is.EqualTo(mistaken.GetProblems().Select(problem => problem.Message)));
		Assert.That(sound.GetProblems(), Is.Empty);
		Assert.That(sound.Validate().IsSuccess, Is.True);
	}

	// A problem as one line of text: its severity, its place, its control and its message.
	private static string Describe(FormProblem problem)
		=> $"{problem.Severity} {problem.Line},{problem.Column} [{problem.BlockId}] {problem.Message}";
}
