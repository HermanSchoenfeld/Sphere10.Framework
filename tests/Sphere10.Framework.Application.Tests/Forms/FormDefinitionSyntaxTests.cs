// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Sphere10.Framework.Communications;

namespace Sphere10.Framework.Application.Tests;

/// <summary>
/// A form definition reads and writes as XML and as JSON with one vocabulary. The fixtures are the forms of the plan, a form that
/// uses every control and attribute, and the definitions SH2 left behind.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class FormDefinitionSyntaxTests {

	/// <summary>A form written in XML and the same form written in JSON read as one model.</summary>
	[TestCaseSource(typeof(FormFixtures), nameof(FormFixtures.PairedForms))]
	public void TheTwoSyntaxesReadTheSameForm(string name) {
		// Read the form from each syntax.
		var fromXml = FormFixtures.Read(name + ".xml");
		var fromJson = FormFixtures.Read(name + ".json");

		// Written the same way, the two are the same text.
		Assert.That(fromXml.WriteJson(), Is.EqualTo(fromJson.WriteJson()));
		Assert.That(fromXml.WriteXml(), Is.EqualTo(fromJson.WriteXml()));
	}

	/// <summary>What the model writes in either syntax reads back unchanged, also by way of the other syntax.</summary>
	[TestCaseSource(typeof(FormFixtures), nameof(FormFixtures.PairedForms))]
	public void WhatIsWrittenReadsBackTheSame(string name) {
		// Write the form in each syntax and read both back.
		var json = FormFixtures.Read(name + ".xml").WriteJson();
		var fromJson = FormDefinition.ReadJson(json);
		var fromXml = FormDefinition.ReadXml(fromJson.WriteXml());

		// Neither journey loses or changes anything.
		Assert.That(fromJson.WriteJson(), Is.EqualTo(json));
		Assert.That(fromXml.WriteJson(), Is.EqualTo(json));
	}

	/// <summary>Every element, attribute and text of an XML definition is held by the model, so nothing is silently ignored.</summary>
	[TestCaseSource(typeof(FormFixtures), nameof(FormFixtures.PairedForms))]
	public void NothingWrittenInXmlIsLost(string name) {
		// List every element with its attributes and text, as the file has them and as the model writes them back.
		var written = ListElements(XDocument.Parse(FormFixtures.ReadText(name + ".xml")));
		var rewritten = ListElements(XDocument.Parse(FormFixtures.Read(name + ".xml").WriteXml()));

		// The serializer orders the children of a field its own way, so the two lists are compared without their order.
		Assert.That(rewritten, Is.EquivalentTo(written));
	}

	/// <summary>Every member of a JSON definition is held by the model, so nothing is silently ignored.</summary>
	[Test]
	public void NothingWrittenInJsonIsLost() {
		// The form that uses every control and attribute is written as the module writes one.
		var written = JToken.Parse(FormFixtures.ReadText("Everything.json"));
		var rewritten = JToken.Parse(FormFixtures.Read("Everything.json").WriteJson());

		// Read and written again it is the same document.
		Assert.That(JToken.DeepEquals(rewritten, written), Is.True, rewritten.ToString());
	}

	/// <summary>The model holds the values the definition states, in the order it states them.</summary>
	[TestCase("ServicesEnquiry.xml")]
	[TestCase("ServicesEnquiry.json")]
	public void TheModelHoldsWhatTheDefinitionSays(string name) {
		// Read the enquiry form.
		var form = FormFixtures.Read(name);
		var budget = (FormDropDownList)form.Field("Budget");

		// The form's own members.
		Assert.That(form.Name, Is.EqualTo("services-enquiry"));
		Assert.That(form.Title, Is.EqualTo("Services Enquiry"));
		Assert.That(form.DataSources.Select(source => source.Name), Is.EqualTo(new[] { "Countries" }));
		Assert.That(form.Sections.Select(section => section.Title), Is.EqualTo(new[] { "About you", "Your project" }));
		Assert.That(form.Submit.Text, Is.EqualTo("Submit"));
		Assert.That(form.Submit.Message, Is.EqualTo("Thank you. We will be in touch."));

		// The fields in reading order, with their kinds and what each carries.
		Assert.That(
			form.GetAllFields().Select(field => $"{field.GetType().Name} {field.ID}"),
			Is.EqualTo(new[] {
				"FormTextBox FirstName", "FormTextBox LastName", "FormPhoneBox Phone", "FormEmailBox Email", "FormTextBox Company", "FormUrlBox Website",
				"FormDropDownList Country", "FormDropDownList Budget", "FormTextBox Question", "FormHiddenField Page"
			})
		);
		Assert.That(form.Sections[0].Fields.Take(3), Is.All.InstanceOf<FormColumns>());
		Assert.That(form.GetAllFields().Where(field => field.Required).Select(field => field.ID),
			Is.EqualTo(new[] { "FirstName", "LastName", "Phone", "Email", "Country", "Budget", "Question" }));
		Assert.That(form.Field("FirstName").Label, Is.EqualTo("First name"));
		Assert.That(((FormDropDownList)form.Field("Country")).DataSource, Is.EqualTo("Countries"));
		Assert.That(budget.Options.Select(option => $"{option.Value}={option.Text}"),
			Is.EqualTo(new[] { "under-10k=Under $10,000", "10k-50k=$10,000 to $50,000", "over-50k=Over $50,000" }));
		Assert.That(((FormTextBox)form.Field("Question")).Multiline, Is.True);
		Assert.That(form.Field("Page").Value, Is.EqualTo("{PageUrl}"));
	}

	/// <summary>A cell's width, a rule's limits and a source's locator read as their own types.</summary>
	[TestCase("Everything.xml")]
	[TestCase("Everything.json")]
	public void TheLessCommonMembersAreRead(string name) {
		// Read the form that uses every control and attribute.
		var form = FormFixtures.Read(name);
		var states = form.DataSources.Single(source => source.Name == "States");
		var seats = (FormRangeRule)form.Field("Seats").Rules.Single();

		// A few members of each kind.
		Assert.That(form.Version, Is.EqualTo("3"));
		Assert.That(form.Summary, Is.EqualTo("{FullName} ({Email})"));
		Assert.That(form.GetAllControls().OfType<FormColumn>().Select(column => column.Width), Is.EqualTo(new[] { 2d, 1d }));
		Assert.That(states.Provider, Is.EqualTo(FormDataSource.UrlProvider));
		Assert.That(states.Resolve, Is.EqualTo(FormDataSourceResolve.Load));
		Assert.That(states.ValueField + "/" + states.TextField, Is.EqualTo("code/name"));
		Assert.That(form.DataSources[0].EffectiveProvider, Is.EqualTo(FormDataSource.ListProvider));
		Assert.That(form.DataSources[1].EffectiveProvider, Is.EqualTo(FormDataSource.HostProvider));
		Assert.That(seats.Min + ".." + seats.Max, Is.EqualTo("1..500"));
		Assert.That(form.Sections[0].DisplayPolicy, Is.EqualTo(FormDisplayPolicy.HiddenWhenEmpty));
		Assert.That(((FormCheckBox)form.Field("Consent")).Convention, Is.EqualTo(FormCheckBoxDisplayConvention.TrueFalse));
		Assert.That(form.GetAllControls().OfType<FormLabel>().Single().Text, Is.EqualTo("Tell us about yourself."));
		Assert.That(form.Field("ConfirmEmail").Rules.Select(rule => rule.GetType().Name), Is.EqualTo(new[] { nameof(FormEqualToRule), nameof(FormCustomRule) }));
		Assert.That(((FormFileField)form.Field("Resume")).Accept, Is.EqualTo(".pdf,.docx"));
		Assert.That(form.ValidationRules.Single().Rules.Select(rule => rule.GetType().Name), Is.EqualTo(new[] { nameof(FormLengthRule), nameof(FormPatternRule) }));
	}

	/// <summary><see cref="FormDefinition.Read"/> takes either syntax, also when blank lines lead the text.</summary>
	[Test]
	public void ReadTellsTheSyntaxesApart() {
		// Lead each text with a blank line, as a file an author edited may.
		var fromXml = FormDefinition.Read("\r\n  " + FormFixtures.ReadText("Membership.xml"));
		var fromJson = FormDefinition.Read("\r\n  " + FormFixtures.ReadText("Membership.json"));

		// Both read as the same form.
		Assert.That(fromXml.Name, Is.EqualTo("membership"));
		Assert.That(fromJson.WriteJson(), Is.EqualTo(fromXml.WriteJson()));
	}

	/// <summary>The display policy and the check box convention read in SH2's Pascal case and are written in camel case.</summary>
	[Test]
	public void LegacyNamesAreReadWhateverTheirCase() {
		// SH2 wrote these two names with a capital.
		var form = FormDefinition.ReadXml("""
			<Form><Section title="S" display="HiddenWhenEmpty"><Fields><CheckBox id="C" display="Hidden" convention="OpenClosed" /></Fields></Section></Form>
			""");
		var checkBox = (FormCheckBox)form.Field("C");

		// They are the same values, and the module writes them its own way.
		Assert.That(form.Sections[0].DisplayPolicy, Is.EqualTo(FormDisplayPolicy.HiddenWhenEmpty));
		Assert.That(checkBox.DisplayPolicy, Is.EqualTo(FormDisplayPolicy.Hidden));
		Assert.That(checkBox.Convention, Is.EqualTo(FormCheckBoxDisplayConvention.OpenClosed));
		Assert.That(form.WriteXml(), Does.Contain("display=\"hiddenWhenEmpty\"").And.Contain("display=\"hidden\"").And.Contain("convention=\"openClosed\""));
	}

	/// <summary>A JSON control of a type the module does not know is refused, and not read as nothing.</summary>
	[Test]
	public void AnUnknownControlTypeIsRefused()
		=> Assert.That(() => FormDefinition.ReadJson("""{ "sections": [ { "fields": [ { "type": "slider", "id": "S" } ] } ] }"""), Throws.InstanceOf<JsonException>());

	/// <summary>A check box reads as the pair of words its convention names.</summary>
	[TestCase(FormCheckBoxDisplayConvention.YesNo, "Yes", "No")]
	[TestCase(FormCheckBoxDisplayConvention.TrueFalse, "True", "False")]
	[TestCase(FormCheckBoxDisplayConvention.OpenClosed, "Open", "Closed")]
	[TestCase(FormCheckBoxDisplayConvention.EnabledDisabled, "Enabled", "Disabled")]
	[TestCase(FormCheckBoxDisplayConvention.OnOff, "On", "Off")]
	[TestCase(FormCheckBoxDisplayConvention.OneZero, "One", "Zero")]
	[TestCase(FormCheckBoxDisplayConvention.ActivatedDeactivated, "Activated", "Deactivated")]
	public void ACheckBoxReadsByItsConvention(FormCheckBoxDisplayConvention convention, string ticked, string unticked) {
		// A check box of the convention, ticked and then not.
		var checkBox = new FormCheckBox { Convention = convention, Checked = true };
		var whenTicked = checkBox.DisplayText;
		checkBox.Checked = false;

		// Its value is the stored one, and its text follows the convention.
		Assert.That(whenTicked, Is.EqualTo(ticked));
		Assert.That(checkBox.DisplayText, Is.EqualTo(unticked));
		Assert.That(checkBox.Value, Is.EqualTo(FormCheckBox.FalseValue));
	}

	/// <summary>Every control and option an SH2 definition writes is held by the model, and the binder would accept the definition.</summary>
	[TestCaseSource(typeof(FormFixtures), nameof(FormFixtures.LegacyForms))]
	public void EveryControlOfALegacyFormIsRead(string name) {
		// Count the controls and options the file writes. An element is a control when it is named after one.
		var document = XDocument.Parse(FormFixtures.ReadText(name));
		var controlNames = typeof(FormControl).GetCustomAttributes<JsonSubTypeAttribute>(false).Select(subType => (string)subType.DiscriminatorValue)
			.ToHashSet(StringComparer.OrdinalIgnoreCase);
		var writtenControls = document.Descendants().Count(element => controlNames.Contains(element.Name.LocalName));
		var writtenOptions = document.Descendants("Option").Count();

		// The model holds as many of each, with the sources and the title.
		var form = FormFixtures.Read(name);
		var heldOptions = form.GetAllControls().OfType<FormChoiceField>().Sum(choice => choice.Options.Length) + form.DataSources.Sum(source => source.Options.Length);
		Assert.That(form.GetAllControls().Count(), Is.EqualTo(writtenControls));
		Assert.That(heldOptions, Is.EqualTo(writtenOptions));
		Assert.That(form.DataSources.Select(source => source.Name), Is.EqualTo(document.Descendants("DataSource").Select(source => (string)source.Attribute("name"))));
		Assert.That(form.Title, Is.EqualTo((string)document.Root.Element("Title")));
		Assert.That(form.Validate().ErrorMessages, Is.Empty);
	}

	/// <summary>SH2's gallery form, which every renderer has to draw, holds the kinds of control SH2 showed in it.</summary>
	[Test]
	public void TheGalleryHoldsEveryLegacyControl() {
		// Read the gallery.
		var kinds = FormFixtures.Read("Legacy/Gallery.xml").GetAllControls().Select(control => control.GetType()).Distinct().ToArray();

		// Each kind the gallery shows is there. SH2 had no attachment box in it.
		Assert.That(
			kinds,
			Is.SupersetOf(new[] {
				typeof(FormSection), typeof(FormLabel), typeof(FormImage), typeof(FormHtmlLink), typeof(FormTextBox), typeof(FormDropDownList), typeof(FormCheckBox),
				typeof(FormDateBox), typeof(FormTimeBox), typeof(FormDateTimeBox), typeof(FormPhotoBox), typeof(FormVideoBox)
			})
		);
	}

	/// <summary>Keeping a draft is read from both syntaxes, and a form that does not ask for it writes nothing for it.</summary>
	[Test]
	public void KeepingADraftIsReadFromBothSyntaxes() {
		var fromXml = FormDefinition.ReadXml("<Form name=\"f\"><Submit text=\"Send\" keepDraft=\"true\" /></Form>");
		var fromJson = FormDefinition.ReadJson("""{ "name": "f", "submit": { "text": "Send", "keepDraft": true } }""");
		Assert.That(fromXml.Submit.KeepDraft, Is.True);
		Assert.That(fromJson.WriteJson(), Is.EqualTo(fromXml.WriteJson()));
		Assert.That(FormDefinition.ReadJson(fromJson.WriteJson()).Submit.KeepDraft, Is.True);

		// Without it the written form does not mention it.
		var plain = FormDefinition.ReadJson("""{ "name": "f", "submit": { "text": "Send" } }""");
		Assert.That(plain.Submit.KeepDraft, Is.False);
		Assert.That(plain.WriteJson(), Does.Not.Contain("keepDraft"));
		Assert.That(plain.WriteXml(), Does.Not.Contain("keepDraft"));
	}

	/// <summary>The hash names a definition by its content: the same in either syntax and different after any change.</summary>
	[TestCaseSource(typeof(FormFixtures), nameof(FormFixtures.PairedForms))]
	public void TheHashNamesADefinitionByItsContent(string name) {
		var fromXml = FormFixtures.Read(name + ".xml");
		var fromJson = FormFixtures.Read(name + ".json");
		Assert.That(fromXml.GetHash(), Is.EqualTo(fromJson.GetHash()).And.Match("^[0-9a-f]{64}$"));

		// A changed title makes a different definition.
		var changed = FormDefinition.ReadJson(fromJson.WriteJson());
		changed.Title += " (changed)";
		Assert.That(changed.GetHash(), Is.Not.EqualTo(fromJson.GetHash()));
	}

	// Every element of a document as one line of its name, its attributes in name order and its text.
	private static string[] ListElements(XDocument document)
		=> document
			.Descendants()
			.Select(element => string.Join(
				" ",
				element.Attributes()
					.Where(attribute => !attribute.IsNamespaceDeclaration)
					.OrderBy(attribute => attribute.Name.LocalName)
					.Select(attribute => $"{attribute.Name.LocalName}={attribute.Value}")
					.Prepend(element.Name.LocalName)
					.Append(element.HasElements ? string.Empty : element.Value.Trim())
			))
			.ToArray();
}
