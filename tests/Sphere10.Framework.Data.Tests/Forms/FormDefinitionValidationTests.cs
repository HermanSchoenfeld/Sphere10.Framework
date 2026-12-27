// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Linq;
using NUnit.Framework;
using Sphere10.Framework.Data.Forms;
using File = System.IO.File;

namespace Sphere10.Framework.Data.Tests.Forms;

/// <summary>
/// <see cref="Form.Validate"/> names what an author has to fix before a definition can be bound, and
/// <see cref="FileRule.TryParseSize"/> reads the sizes a definition may write.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class FormDefinitionValidationTests {

	/// <summary>The forms of the fixtures have nothing to fix.</summary>
	[TestCaseSource(typeof(FormFixtures), nameof(FormFixtures.PairedForms))]
	public void ASoundDefinitionHasNothingToFix(string name)
		=> Assert.That(FormFixtures.Read(name + ".xml").Validate().ErrorMessages, Is.Empty);

	/// <summary>A mistake among the controls of a section is named in words an author can act on.</summary>
	[TestCase("""{ "type": "textBox", "label": "Name" }""", "The TextBox labelled 'Name' has no id")]
	[TestCase("""{ "type": "textBox", "id": "A" }, { "type": "columns", "fields": [ { "type": "emailBox", "id": "A" } ] }""", "The id 'A' is used by 2 blocks")]
	[TestCase("""null""", "holds an empty entry")]
	[TestCase("""{ "type": "columns", "fields": [ { "type": "column", "fields": [ { "type": "columns" } ] } ] }""", "holds another row of columns")]
	[TestCase("""{ "type": "columns", "fields": [ { "type": "columns" } ] }""", "holds another row of columns")]
	[TestCase("""{ "type": "column", "fields": [ { "type": "textBox", "id": "A" } ] }""", "A column stands outside a row of columns")]
	[TestCase("""{ "type": "fieldRepeater", "id": "R", "fields": [ { "type": "textBox", "id": "A{@}" } ] }""", "The FieldRepeater 'R' names no data source")]
	[TestCase("""{ "type": "textBox", "id": "A", "rules": [ null ] }""", "A list of rules holds an empty entry")]
	[TestCase("""{ "type": "textBox", "id": "A", "rules": [ { "type": "pattern", "value": "\\d+" } ] }""", "The Pattern rule '\\d+' has no message")]
	[TestCase("""{ "type": "textBox", "id": "A", "rules": [ { "type": "pattern", "message": "Digits" } ] }""", "A Pattern rule has no value")]
	[TestCase("""{ "type": "textBox", "id": "A", "rules": [ { "type": "pattern", "value": "(", "message": "M" } ] }""", "'(' is not a regular expression")]
	[TestCase("""{ "type": "textBox", "id": "A", "rules": [ { "type": "length" } ] }""", "A Length rule has no usable limits (min 0, max 0)")]
	[TestCase("""{ "type": "textBox", "id": "A", "rules": [ { "type": "length", "min": 5, "max": 2 } ] }""", "A Length rule has no usable limits (min 5, max 2)")]
	[TestCase("""{ "type": "textBox", "id": "A", "rules": [ { "type": "length", "min": -1, "max": 2 } ] }""", "A Length rule has no usable limits (min -1, max 2)")]
	[TestCase("""{ "type": "numberBox", "id": "A", "rules": [ { "type": "range" } ] }""", "A Range rule has neither a min nor a max")]
	[TestCase("""{ "type": "checkList", "id": "A", "rules": [ { "type": "count" } ] }""", "A Count rule has no usable limits (min 0, max 0)")]
	[TestCase("""{ "type": "checkList", "id": "A", "rules": [ { "type": "count", "min": 3, "max": 2 } ] }""", "A Count rule has no usable limits (min 3, max 2)")]
	[TestCase("""{ "type": "textBox", "id": "A", "rules": [ { "type": "equalTo" } ] }""", "An EqualTo rule names no field")]
	[TestCase("""{ "type": "textBox", "id": "A", "rules": [ { "type": "equalTo", "field": "B" } ] }""", "names the field 'B', which the form does not have")]
	[TestCase("""{ "type": "photoBox", "id": "A", "rules": [ { "type": "file" } ] }""", "A File rule has neither accept nor maxSize")]
	[TestCase("""{ "type": "photoBox", "id": "A", "rules": [ { "type": "file", "maxSize": "big" } ] }""", "The File rule's maxSize 'big' is not a size such as 5MB")]
	[TestCase("""{ "type": "textBox", "id": "A", "rules": [ { "type": "custom" } ] }""", "A Custom rule has no name")]
	[TestCase("""{ "type": "captcha" }, { "type": "columns", "fields": [ { "type": "captcha" } ] }""", "The form holds 2 captchas, and it shows one")]
	[TestCase("""{ "type": "captcha", "submit": "send" }""", "The captcha names the submit button 'send', which the form does not have")]
	[TestCase("""{ "type": "fieldRepeater", "id": "R", "dataSource": "Countries", "fields": [ { "type": "captcha" } ] }""", "A FieldRepeater holds the captcha, which the form shows once")]
	[TestCase("""{ "type": "section", "display": "hidden", "fields": [ { "type": "captcha" } ] }""", "A hidden section holds the captcha, which the form would never show")]
	public void AMistakeAmongTheControlsIsNamed(string fields, string expected) {
		// A form of one section that holds the mistaken controls.
		var form = FormMarkup.ReadJson($$"""{ "sections": [ { "fields": [ {{fields}} ] } ] }""");

		// The result fails and names the mistake.
		Assert.That(form.Validate().IsFailure, Is.True);
		Assert.That(form.Validate().ErrorMessages, Has.Some.Contains(expected));
	}

	/// <summary>The success message shows text and pictures, so a captcha in it is named, by its element.</summary>
	[Test]
	public void ACaptchaInTheSuccessMessageIsNamed()
		=> Assert.That(
			FormMarkup.Read("""<Form name="f"><Section><TextBox id="A" /></Section><Success><Captcha /></Success></Form>""").Validate().ErrorMessages,
			Has.Some.EqualTo("The success message holds a Captcha, and it may hold text and pictures only")
		);

	/// <summary>A mistake among the declarations of a form is named as well.</summary>
	[TestCase("""{ "dataSources": [ { "provider": "url" } ], "sections": [] }""", "A data source or a set of validation rules has no name")]
	[TestCase("""{ "dataSources": [ { "name": "A" }, { "name": "A" } ], "sections": [] }""", "The name 'A' is declared 2 times")]
	[TestCase("""{ "validationRules": [ { "rules": [] } ], "sections": [] }""", "A data source or a set of validation rules has no name")]
	[TestCase("""{ "validationRules": [ { "name": "A", "rules": [] }, { "name": "A", "rules": [] } ], "sections": [] }""", "The name 'A' is declared 2 times")]
	[TestCase("""{ "validationRules": [ { "name": "A", "rules": [ { "type": "pattern", "value": "x" } ] } ], "sections": [] }""", "The Pattern rule 'x' has no message")]
	[TestCase("""{ "sections": [ null ] }""", "holds an empty entry")]
	public void AMistakeAmongTheDeclarationsIsNamed(string json, string expected)
		=> Assert.That(FormMarkup.ReadJson(json).Validate().ErrorMessages, Has.Some.Contains(expected));

	/// <summary>A data source and a set of validation rules may share a name, because each is looked up among its own kind.</summary>
	[Test]
	public void ASourceAndARuleSetMayShareAName() {
		// A form that declares one of each under the name A.
		var form = FormMarkup.ReadJson("""{ "dataSources": [ { "name": "A" } ], "validationRules": [ { "name": "A", "rules": [] } ], "sections": [] }""");

		// Nothing is wrong with it.
		Assert.That(form.Validate().IsSuccess, Is.True);
	}

	/// <summary>A row takes twelve cells and no more.</summary>
	[TestCase(12, true)]
	[TestCase(13, false)]
	public void ARowTakesUpToTwelveCells(int cells, bool expected) {
		// A row of that many text boxes.
		var boxes = Enumerable.Range(0, cells).Select(index => new TextBox { Id = "Cell" + index }).ToArray<FormBlock>();
		var result = FormFixtures.Form(new FormColumns { Children = boxes }).Validate();

		// The thirteenth cell is the mistake.
		Assert.That(result.IsSuccess, Is.EqualTo(expected));
		if (!expected)
			Assert.That(result.ErrorMessages.Single(), Is.EqualTo("A row of columns holds 13 cells, and the most is 12"));
	}

	/// <summary>Every mistake is reported in one go, so that an author fixes a definition in one pass.</summary>
	[Test]
	public void EveryMistakeIsReportedTogether() {
		// A form with three unrelated mistakes.
		var form = FormMarkup.ReadJson("""
			{ "dataSources": [ { "name": "A" }, { "name": "A" } ],
			  "sections": [ { "fields": [ { "type": "textBox" }, { "type": "numberBox", "id": "N", "rules": [ { "type": "range" } ] } ] } ] }
			""");

		// All three are named.
		Assert.That(form.Validate().ErrorMessages.Count(), Is.EqualTo(3));
	}

	/// <summary>A size is a number of bytes or a number with a unit, in steps of 1024.</summary>
	[TestCase("1024", 1024L)]
	[TestCase("2 B", 2L)]
	[TestCase("500KB", 512000L)]
	[TestCase("500 kb", 512000L)]
	[TestCase(" 5MB ", 5242880L)]
	[TestCase("1.5GB", 1610612736L)]
	public void ASizeIsReadWithItsUnit(string text, long expected) {
		// Read the size.
		var parsed = FileRuleChecker.TryParseSize(text, out var bytes);

		// It is that many bytes.
		Assert.That(parsed, Is.True);
		Assert.That(bytes, Is.EqualTo(expected));
	}

	/// <summary>Text that is not a size is refused.</summary>
	[TestCase(null)]
	[TestCase("")]
	[TestCase("MB")]
	[TestCase("-1MB")]
	[TestCase("5TB")]
	[TestCase("5 MB or so")]
	public void TextThatIsNoSizeIsRefused(string text)
		=> Assert.That(FileRuleChecker.TryParseSize(text, out _), Is.False);
}
