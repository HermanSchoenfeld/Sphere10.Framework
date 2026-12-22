// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Sphere10.Framework.Forms;
using Sphere10.Framework.Web.VisualRenderer;
using Sphere10.Framework.Web.VisualRenderer.Forms;
using File = System.IO.File;
using Section = Sphere10.Framework.Web.VisualRenderer.Forms.Section;

namespace Sphere10.Framework.Forms.Tests;

/// <summary>
/// <see cref="FormBinder"/> turns a definition into a form a renderer can draw without asking for anything. It fills in values,
/// fetches options, repeats templates, copies shared rules, resolves messages and descriptions and applies the display policies.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class FormBinderTests {

	// A form whose controls carry each display policy, some with a value and some without.
	private const string DisplayForm = """
		{ "sections": [
			{ "id": "Shown", "fields": [
				{ "type": "textBox", "id": "Secret", "label": "Secret", "display": "hidden", "value": "s3" },
				{ "type": "label", "id": "Note", "display": "hidden", "text": "Internal" },
				{ "type": "textBox", "id": "Optional", "display": "hiddenWhenEmpty" },
				{ "type": "textBox", "id": "Filled", "display": "hiddenWhenEmpty" },
				{ "type": "hiddenField", "id": "Page", "value": "p" },
				{ "type": "section", "id": "EmptyGroup", "display": "hiddenWhenEmpty", "fields": [ { "type": "textBox", "id": "InEmpty" } ] },
				{ "type": "section", "id": "FilledGroup", "display": "hiddenWhenEmpty", "fields": [
					{ "type": "columns", "id": "Row", "fields": [ { "type": "textBox", "id": "InFilled" } ] } ] } ] },
			{ "id": "Gone", "display": "hidden", "fields": [ { "type": "textBox", "id": "InGone" } ] },
			{ "id": "EmptySection", "display": "hiddenWhenEmpty", "fields": [ { "type": "textBox", "id": "InEmptySection" } ] } ] }
		""";

	/// <summary>Binding returns another form and leaves the definition as its author wrote it.</summary>
	[Test]
	public async Task TheDefinitionIsLeftAsItWasWritten() {
		// Bind a form whose binding changes nearly everything.
		using var services = CreateServices();
		var definition = FormFixtures.Read("Everything.xml");
		var before = FormMarkup.WriteJson(definition);
		var bound = await services.GetRequiredService<FormBinder>().BindAsync(definition, new FormBindContext { Values = new FormValues { ["FullName"] = "Ada" } });

		// The bound form is another object that differs, and the definition still writes as before.
		Assert.That(bound, Is.Not.SameAs(definition));
		Assert.That(FormMarkup.WriteJson(bound), Is.Not.EqualTo(before));
		Assert.That(FormMarkup.WriteJson(definition), Is.EqualTo(before));
	}

	/// <summary>A submitted value replaces a default, and a default may use the host's tokens.</summary>
	[Test]
	public async Task ValuesAndTokensFillTheFields() {
		// Bind once with a value and the host's token, and once with neither.
		using var services = CreateServices();
		var binder = services.GetRequiredService<FormBinder>();
		var context = new FormBindContext {
			Values = new FormValues { ["FullName"] = "{PageUrl}", ["Seats"] = "7", ["Stray"] = "ignored" },
			Tokens = new Dictionary<string, string> { ["PageUrl"] = "https://sphere10.com/contact" }
		};
		var bound = await binder.BindAsync(FormFixtures.Read("Everything.xml"), context);
		var unfilled = await binder.BindAsync(FormFixtures.Read("Everything.xml"));

		// The token fills the default only. What a visitor typed is never read for tokens, and a token nobody knows stays.
		Assert.That(bound.Field("Page").Value, Is.EqualTo("https://sphere10.com/contact"));
		Assert.That(bound.Field("FullName").Value, Is.EqualTo("{PageUrl}"));
		Assert.That(bound.Field("Seats").Value, Is.EqualTo("7"));
		Assert.That(bound.Field("Email").Value, Is.Null);
		Assert.That(unfilled.Field("Page").Value, Is.EqualTo("{PageUrl}"));
		Assert.That(unfilled.Field("Seats").Value, Is.EqualTo("1"));
	}

	/// <summary>A choice field holds the options written in it and then the rows of its source, each with a value.</summary>
	[Test]
	public async Task WrittenOptionsComeBeforeTheRowsOfTheSource() {
		// Bind the form whose choice fields use a host source, a list source and a source the page loads.
		using var services = CreateServices();
		var bound = await services.GetRequiredService<FormBinder>().BindAsync(FormFixtures.Read("Everything.xml"));

		// The written option comes first and takes its text as its value. The source the page loads is left alone.
		Assert.That(ListOptions(bound, "Country"), Is.EqualTo(new[] { "None=None", "au=Australia", "nz=New Zealand" }));
		Assert.That(ListOptions(bound, "Size"), Is.EqualTo(new[] { "s=Small", "l=Large" }));
		Assert.That(ListOptions(bound, "Interests"), Is.EqualTo(new[] { "web=Websites", "apps=Applications" }));
		Assert.That(ListOptions(bound, "State"), Is.Empty);
	}

	/// <summary>A host source is found by the name of the declaration, by the name its <c>source</c> gives, or without a declaration.</summary>
	[Test]
	public async Task AHostSourceIsFoundByName() {
		// One declared source that points at the host's country list, and one field that names the list itself.
		using var services = CreateServices();
		var definition = FormMarkup.ReadJson("""
			{ "dataSources": [ { "name": "Nations", "source": "Countries" } ],
			  "sections": [ { "fields": [
				{ "type": "dropDownList", "id": "A", "dataSource": "Countries" },
				{ "type": "radioList", "id": "B", "dataSource": "Nations" } ] } ] }
			""");
		var bound = await services.GetRequiredService<FormBinder>().BindAsync(definition);

		// Both hold the host's rows.
		Assert.That(ListOptions(bound, "A"), Is.EqualTo(new[] { "au=Australia", "nz=New Zealand" }));
		Assert.That(ListOptions(bound, "B"), Is.EqualTo(new[] { "au=Australia", "nz=New Zealand" }));
	}

	/// <summary>A source the page fetches for itself is fetched by the binder only when all are asked for, and only once its field has a value.</summary>
	[Test]
	public async Task ASourceThePageLoadsIsFetchedOnlyWhenAllAreAsked() {
		// The states come from an address that names the country field.
		var provider = new RecordingFormDataSourceProvider(new Option("qld", "Queensland"));
		using var services = CreateServices(provider);
		var binder = services.GetRequiredService<FormBinder>();
		var withCountry = new FormValues { ["Country"] = "au" };

		// Drawing the form does not fetch them, and neither does a submission that has no country yet.
		var drawn = await binder.BindAsync(FormFixtures.Read("Everything.xml"), new FormBindContext { Values = withCountry });
		var withoutCountry = await binder.BindAsync(FormFixtures.Read("Everything.xml"), new FormBindContext { ResolveAllSources = true });
		var emptyCountry = new FormBindContext { Values = new FormValues { ["Country"] = string.Empty }, ResolveAllSources = true };
		var withEmptyCountry = await binder.BindAsync(FormFixtures.Read("Everything.xml"), emptyCountry);
		Assert.That(ListOptions(drawn, "State"), Is.Empty);
		Assert.That(ListOptions(withoutCountry, "State"), Is.Empty);
		Assert.That(ListOptions(withEmptyCountry, "State"), Is.Empty);
		Assert.That(provider.Declarations, Is.Empty);

		// A submission with a country does, and the provider is given the declaration and the values.
		var submitted = await binder.BindAsync(FormFixtures.Read("Everything.xml"), new FormBindContext { Values = withCountry, ResolveAllSources = true });
		Assert.That(ListOptions(submitted, "State"), Is.EqualTo(new[] { "qld=Queensland" }));
		Assert.That(provider.Declarations.Single().Source, Is.EqualTo("https://example.test/states?country={Country}"));
		Assert.That(provider.Values.Single()["Country"], Is.EqualTo("au"));
	}

	/// <summary>A source is fetched once for a bind, and each control gets options of its own.</summary>
	[Test]
	public async Task ASourceIsFetchedOnceHoweverManyControlsNameIt() {
		// Two choice fields and a repeater whose template holds a third all name one source.
		var provider = new RecordingFormDataSourceProvider(new Option("a", "Alpha"), new Option("b", "Beta"));
		using var services = FormFixtures.CreateServices(collection => collection.AddNamedSingleton<IFormDataSourceProvider>("counting", _ => provider));
		var definition = FormMarkup.ReadJson("""
			{ "dataSources": [ { "name": "Rows", "provider": "counting" } ],
			  "sections": [ { "fields": [
				{ "type": "dropDownList", "id": "A", "dataSource": "Rows" },
				{ "type": "radioList", "id": "B", "dataSource": "Rows" },
				{ "type": "fieldRepeater", "dataSource": "Rows", "fields": [ { "type": "checkList", "id": "C{@}", "dataSource": "Rows" } ] } ] } ] }
			""");
		var bound = await services.GetRequiredService<FormBinder>().BindAsync(definition);

		// The provider was asked once, every field has the rows, and no two fields share an option object.
		Assert.That(provider.Declarations, Has.Count.EqualTo(1));
		Assert.That(bound.GetAllFields().Select(field => field.Id), Is.EqualTo(new[] { "A", "B", "C0", "C1" }));
		Assert.That(bound.GetAllFields().Select(field => ListOptions(bound, field.Id)), Is.All.EqualTo(new[] { "a=Alpha", "b=Beta" }));
		Assert.That(((ChoiceField)bound.Field("A")).Options[0], Is.Not.SameAs(((ChoiceField)bound.Field("B")).Options[0]));
	}

	/// <summary>A source nobody supplies is reported by its name.</summary>
	[TestCase("""{ "name": "Rows", "provider": "nowhere" }""", "uses the provider 'nowhere', which is not registered")]
	[TestCase("""{ "name": "Rows" }""", "The host has no form data source named 'Rows'")]
	[TestCase("""{ "name": "Rows", "source": "Elsewhere" }""", "The host has no form data source named 'Elsewhere'")]
	public async Task ASourceNobodySuppliesIsReported(string declaration, string expected) {
		// A form whose only field names the source.
		using var services = CreateServices();
		var definition = FormMarkup.ReadJson($$"""
			{ "dataSources": [ {{declaration}} ], "sections": [ { "fields": [ { "type": "dropDownList", "id": "A", "dataSource": "Rows" } ] } ] }
			""");

		// Binding it says what is missing.
		await Assert.ThatAsync(async () => await services.GetRequiredService<FormBinder>().BindAsync(definition),
			Throws.InvalidOperationException.With.Message.Contains(expected));
	}

	/// <summary>A repeater is replaced where it stands by one copy of its template for each row, with the row's tokens filled in.</summary>
	[Test]
	public async Task ARepeaterRepeatsItsTemplateForEachRowInPlace() {
		// Two trucks, each a row with columns of its own. The second has no bay.
		using var services = FormFixtures.CreateServices(collection => collection.AddFormDataSource("Trucks", _ => new ListDataSource<Option>([
			new Option("t1", "Truck One") { Data = new Dictionary<string, string> { ["Name"] = "DT01", ["Bay"] = "North" } },
			new Option("t2", "Truck Two") { Data = new Dictionary<string, string> { ["Name"] = "DT02", ["Bay"] = null } }
		])));
		var definition = FormMarkup.ReadJson("""
			{ "sections": [ { "id": "Top", "fields": [
				{ "type": "textBox", "id": "Before" },
				{ "type": "fieldRepeater", "id": "Trucks", "dataSource": "Trucks", "fields": [
					{ "type": "section", "id": "{Name} Section", "title": "{Text}", "description": "{{{Name} Operator}} in bay {Bay}", "fields": [
						{ "type": "textBox", "id": "{Name} Operator", "label": "Operator of {Name}" },
						{ "type": "checkBox", "id": "Ready{@}", "label": "{Value} ready ({Unknown})" } ] } ] },
				{ "type": "textBox", "id": "After" } ] } ] }
			""");
		var bound = await services.GetRequiredService<FormBinder>().BindAsync(definition, new FormBindContext { Values = new FormValues { ["DT01 Operator"] = "Ann" } });
		var sections = bound.GetAllBlocks().OfType<Section>().Skip(1).ToArray();

		// The copies stand between the neighbours of the repeater, in row order, and the repeater is gone.
		Assert.That(
			bound.GetAllBlocks().Select(control => control.Id),
			Is.EqualTo(new[] { "Top", "Before", "DT01 Section", "DT01 Operator", "Ready0", "DT02 Section", "DT02 Operator", "Ready1", "After" })
		);

		// Identifiers, labels, titles and descriptions took the row's value, text, index and columns. An unknown token stays.
		Assert.That(sections.Select(section => section.Title), Is.EqualTo(new[] { "Truck One", "Truck Two" }));
		Assert.That(sections.Select(section => section.Description), Is.EqualTo(new[] { "Ann in bay North", "? in bay " }));
		Assert.That(bound.Field("DT02 Operator").Label, Is.EqualTo("Operator of DT02"));
		Assert.That(bound.Field("Ready1").Label, Is.EqualTo("t2 ready ({Unknown})"));
		Assert.That(bound.Field("DT01 Operator").Value, Is.EqualTo("Ann"));
	}

	/// <summary>A repeater inside a template is repeated for its own rows, whose source the outer row may name.</summary>
	[Test]
	public async Task ARepeaterInsideATemplateIsRepeatedForItsOwnRows() {
		// Two crews, each with members of its own. The inner tokens are written with doubled braces, so that the outer pass leaves them.
		using var services = FormFixtures.CreateServices(collection => {
			collection.AddFormDataSource("Crews", _ => new ListDataSource<Option>([new Option("red", "Red"), new Option("blue", "Blue")]));
			collection.AddFormDataSource("Members-red", _ => new ListDataSource<Option>([new Option("ann", "Ann"), new Option("bob", "Bob")]));
			collection.AddFormDataSource("Members-blue", _ => new ListDataSource<Option>([new Option("cy", "Cy")]));
		});
		var definition = FormMarkup.ReadJson("""
			{ "sections": [ { "fields": [
				{ "type": "fieldRepeater", "dataSource": "Crews", "fields": [
					{ "type": "dropDownList", "id": "Lead-{Value}", "label": "Lead of {Text}", "dataSource": "Members-{Value}" },
					{ "type": "fieldRepeater", "dataSource": "Members-{Value}", "fields": [
						{ "type": "textBox", "id": "Role-{Value}-{{Value}}", "label": "{{Text}} of {Text}" } ] } ] } ] } ] }
			""");
		var bound = await services.GetRequiredService<FormBinder>().BindAsync(definition);

		// Each crew has a lead to choose among its own members, and each member a field that names its crew and itself.
		Assert.That(
			bound.GetAllFields().Select(field => $"{field.Id}: {field.Label}"),
			Is.EqualTo(new[] {
				"Lead-red: Lead of Red", "Role-red-ann: Ann of Red", "Role-red-bob: Bob of Red", "Lead-blue: Lead of Blue", "Role-blue-cy: Cy of Blue"
			})
		);
		Assert.That(ListOptions(bound, "Lead-red"), Is.EqualTo(new[] { "ann=Ann", "bob=Bob" }));
		Assert.That(ListOptions(bound, "Lead-blue"), Is.EqualTo(new[] { "cy=Cy" }));
		Assert.That(bound.GetAllBlocks().OfType<FieldRepeater>(), Is.Empty);
	}

	/// <summary>Repeaters nest as deep as <see cref="FormBinder.MaxRepeaterDepth"/> and no deeper.</summary>
	[TestCase(FormBinder.MaxRepeaterDepth, true)]
	[TestCase(FormBinder.MaxRepeaterDepth + 1, false)]
	public async Task RepeatersNestToALimit(int depth, bool binds) {
		// Wrap one text box in that many repeaters over a source of one row.
		var one = new ListDataSource<Option>([new Option("1", "One")]);
		using var services = FormFixtures.CreateServices(collection => collection.AddFormDataSource("One", _ => one));
		Block control = new TextBox { Id = "Innermost" };
		for (var level = 0; level < depth; level++)
			control = new FieldRepeater { DataSource = "One", Children = [control] };
		var definition = FormFixtures.Form(control);
		var binder = services.GetRequiredService<FormBinder>();

		// The limit binds, and one more is refused.
		if (binds)
			Assert.That((await binder.BindAsync(definition)).GetAllBlocks().Select(bound => bound.Id), Is.EqualTo(new[] { null, "Innermost" }));
		else
			await Assert.ThatAsync(async () => await binder.BindAsync(definition), Throws.InvalidOperationException.With.Message.Contains("nested more than 8 deep"));
	}

	/// <summary>Copies of a template that end up with one identifier are refused, as two written controls would be.</summary>
	[Test]
	public async Task CopiesThatShareAnIdentifierAreRefused() {
		// A template whose identifier takes nothing from the row.
		using var services = CreateServices();
		var definition = FormFixtures.Form(new FieldRepeater { DataSource = "Countries", Children = [new TextBox { Id = "Same" }] });

		// Two rows make two controls of that identifier.
		await Assert.ThatAsync(
			async () => await services.GetRequiredService<FormBinder>().BindAsync(definition),
			Throws.InvalidOperationException.With.Message.Contains("The id 'Same' is used by 2 blocks")
		);
	}

	/// <summary>The shared rules a field names are copied into it before its own, with every message written out.</summary>
	[Test]
	public async Task SharedRulesAreCopiedIntoTheFieldsThatNameThem() {
		// Bind the membership form, whose fields share two sets of rules.
		using var services = CreateServices();
		var definition = FormFixtures.Read("Membership.xml");
		var bound = await services.GetRequiredService<FormBinder>().BindAsync(definition);
		var nickname = bound.Field("Nickname");

		// The field holds the set's rules and then its own, each with a message that names the field, and no longer names the set.
		Assert.That(nickname.Validation, Is.Null);
		Assert.That(
			nickname.Rules.Select(rule => rule.Message),
			Is.EqualTo(new[] {
				"Nickname must be between 2 and 80 characters",
				"Nickname may contain letters, spaces, hyphens and apostrophes only",
				"Nickname must be 20 characters or fewer"
			})
		);
		Assert.That(bound.Field("Postcode").Rules.Select(rule => rule.Message), Is.EqualTo(new[] { "Postcode must be four digits" }));

		// Each field has copies of its own, and the sets keep their templates.
		Assert.That(bound.Field("FirstName").Rules[1].Message, Is.EqualTo("First name may contain letters, spaces, hyphens and apostrophes only"));
		Assert.That(bound.Field("FirstName").Rules[0], Is.Not.SameAs(bound.Field("LastName").Rules[0]));
		Assert.That(bound.ValidationRules[0].Rules[1].Message, Does.StartWith("{Label} may"));
		Assert.That(definition.Field("Nickname").Rules, Has.Length.EqualTo(1));
	}

	/// <summary>A set the form does not declare is the host's, and the form's own set wins over a host's of the same name.</summary>
	[Test]
	public async Task ASetTheFormDoesNotDeclareIsTheHosts() {
		// The host has two sets, one of which the form declares itself.
		var hostOnly = new ValidationRules { Name = "HostOnly", Rules = [new LengthRule { Min = 2 }] };
		using var services = FormFixtures.CreateServices(collection => {
			collection.AddFormValidationRules(hostOnly);
			collection.AddFormValidationRules(new ValidationRules { Name = "Shared", Rules = [new LengthRule { Max = 9 }] });
		});
		var definition = FormMarkup.ReadJson("""
			{ "validationRules": [ { "name": "Shared", "rules": [ { "type": "length", "max": 5 } ] } ],
			  "sections": [ { "fields": [
				{ "type": "textBox", "id": "A", "label": "A", "validation": "Shared" },
				{ "type": "textBox", "id": "B", "label": "B", "validation": "HostOnly Shared" } ] } ] }
			""");
		var bound = await services.GetRequiredService<FormBinder>().BindAsync(definition);

		// The form's set is used where it has one, the host's where it has not, and the host's own object is left as it was.
		Assert.That(bound.Field("A").Rules.Select(rule => rule.Message), Is.EqualTo(new[] { "A must be 5 characters or fewer" }));
		Assert.That(bound.Field("B").Rules.Select(rule => rule.Message), Is.EqualTo(new[] { "B must be at least 2 characters", "B must be 5 characters or fewer" }));
		Assert.That(hostOnly.Rules[0].Message, Is.Null);
	}

	/// <summary>A set that neither the form nor the host declares is reported by its name and its field.</summary>
	[Test]
	public async Task ASetNobodyDeclaresIsReported() {
		// A field that names a set nobody has.
		using var services = CreateServices();
		var definition = FormFixtures.Form(new TextBox { Id = "A", Validation = "Missing" });

		// Binding says which field and which name.
		await Assert.ThatAsync(
			async () => await services.GetRequiredService<FormBinder>().BindAsync(definition),
			Throws.InvalidOperationException.With.Message.Contains("The field 'A' names the validation rules 'Missing'")
		);
	}

	/// <summary>What a file field accepts becomes a rule of its own, so that a page and the validator see it as one.</summary>
	[Test]
	public async Task AFileFieldGetsARuleForWhatItAccepts() {
		// Bind the form with a photo box, a video box and an attachment box.
		using var services = CreateServices();
		var bound = await services.GetRequiredService<FormBinder>().BindAsync(FormFixtures.Read("Everything.xml"));
		var photo = (FileRule)bound.Field("Photo").Rules.Single();
		var resume = bound.Field("Resume").Rules.Cast<FileRule>().ToArray();

		// The photo box takes pictures up to its size. The attachment box has the rule of its attributes and then its written one.
		Assert.That(photo.Accept + " " + photo.MaxSize, Is.EqualTo("image/* 5MB"));
		Assert.That(photo.Message, Is.EqualTo("Photo must be an image no larger than 5 MB"));
		Assert.That(resume.Select(rule => rule.Message), Is.EqualTo(new[] { "Resume must be a .pdf or .docx file", "Resume must be no larger than 2 MB" }));
	}

	/// <summary>A file field that accepts anything of any size gets no rule.</summary>
	[Test]
	public async Task AFileFieldThatAcceptsAnythingGetsNoRule() {
		// An attachment box without attributes.
		using var services = CreateServices();
		var bound = await services.GetRequiredService<FormBinder>().BindAsync(FormFixtures.Form(new AttachmentBox { Id = "Any" }));

		// It has no rules.
		Assert.That(bound.Field("Any").Rules, Is.Empty);
	}

	/// <summary>The required and invalid messages a page shows are written into each field.</summary>
	[Test]
	public async Task RequiredAndInvalidMessagesAreWrittenIntoTheFields() {
		// Bind the form whose fields mix their own messages with the defaults.
		using var services = CreateServices();
		var bound = await services.GetRequiredService<FormBinder>().BindAsync(FormFixtures.Read("Everything.xml"));

		// A field's own message is kept and the default fills the rest. A field that is not required has no required message.
		Assert.That(bound.Field("FullName").RequiredMessage, Is.EqualTo("Tell us your name"));
		Assert.That(bound.Field("Email").RequiredMessage, Is.EqualTo("Email is required"));
		Assert.That(bound.Field("Email").InvalidMessage, Is.EqualTo("That is not an email address"));
		Assert.That(bound.Field("Phone").RequiredMessage, Is.Null);
		Assert.That(bound.Field("Phone").InvalidMessage, Is.EqualTo("Enter a valid phone number"));
		Assert.That(bound.Field("FullName").InvalidMessage, Is.Null);
		Assert.That(bound.Field("Country").InvalidMessage, Is.EqualTo("Choose one of the options"));
		Assert.That(bound.Field("ConfirmEmail").Rules.Select(rule => rule.Message), Is.EqualTo(new[] { "The two email addresses differ", "Confirm email is not valid" }));
		Assert.That(bound.Field("Interests").Rules.Single().Message, Is.EqualTo("Interested in: choose between 1 and 2"));
	}

	/// <summary>A host's own message texts replace the defaults.</summary>
	[Test]
	public async Task AHostsMessagesReplaceTheDefaults() {
		// A host that words two messages its own way.
		var messages = new FormMessages { Required = "{Label} fehlt", LengthMax = "{Label}: höchstens {Max} Zeichen" };
		using var services = FormFixtures.CreateServices(collection => collection.AddSingleton(messages));
		var definition = FormFixtures.Form(new TextBox { Id = "A", Label = "Name", Required = true, Rules = [new LengthRule { Max = 3 }] });
		var bound = await services.GetRequiredService<FormBinder>().BindAsync(definition);

		// The bound form carries the host's wording.
		Assert.That(bound.Field("A").RequiredMessage, Is.EqualTo("Name fehlt"));
		Assert.That(bound.Field("A").Rules.Single().Message, Is.EqualTo("Name: höchstens 3 Zeichen"));
	}

	/// <summary>A section's description quotes the values of fields and the descriptions of sections inside it.</summary>
	[Test]
	public async Task ASectionDescriptionQuotesItsFields() {
		// An outer section that quotes an inner one, which quotes two fields and something the form does not have.
		using var services = CreateServices();
		var binder = services.GetRequiredService<FormBinder>();
		var definition = FormMarkup.ReadJson("""
			{ "sections": [ { "id": "Outer", "description": "Trucks: {Inner}", "fields": [
				{ "type": "section", "id": "Inner", "description": "{Truck} - {Operator} @ {Missing}", "fields": [
					{ "type": "textBox", "id": "Truck" },
					{ "type": "textBox", "id": "Operator" } ] } ] } ] }
			""");
		var bound = await binder.BindAsync(definition, new FormBindContext { Values = new FormValues { ["Truck"] = "DT01" } });
		var withBraces = await binder.BindAsync(definition, new FormBindContext { Values = new FormValues { ["Truck"] = "{Operator}", ["Operator"] = "Ann" } });

		// A field without a value reads as a question mark, an unknown token stays, and a quoted value is not read for tokens again.
		Assert.That(bound.Sections[0].Children[0], Has.Property(nameof(Section.Description)).EqualTo("DT01 - ? @ {Missing}"));
		Assert.That(bound.Sections[0].Description, Is.EqualTo("Trucks: DT01 - ? @ {Missing}"));
		Assert.That(withBraces.Sections[0].Description, Is.EqualTo("Trucks: {Operator} - Ann @ {Missing}"));
	}

	/// <summary>
	/// The Framework's own tokens, such as the folder the server runs from, are not the form's tokens, so a form that writes them
	/// shows them as written wherever the binder replaces tokens.
	/// </summary>
	[Test]
	public async Task TheFrameworksTokensAreNotTheFormsTokens() {
		// A form that writes two tokens the built-in resolver knows in a default, a description, a message of its own, a rule's message
		// and a repeater's template.
		const string written = "{StartPath} {CurrentYear}";
		using var services = FormFixtures.CreateServices(collection => collection.AddFormDataSource("Rows", _ => new ListDataSource<Option>([new Option("a", "Alpha")])));
		var definition = FormMarkup.ReadJson($$"""
			{ "sections": [ { "id": "Top", "description": "{{written}}", "fields": [
				{ "type": "textBox", "id": "Name", "value": "{{written}}", "required": true, "requiredMessage": "{Label}: {{written}}",
				  "rules": [ { "type": "length", "max": 3, "message": "{Label} {Max}: {{written}}" } ] },
				{ "type": "fieldRepeater", "id": "Rows", "dataSource": "Rows", "fields": [
					{ "type": "textBox", "id": "Row{@}", "label": "{Text}: {{written}}" } ] } ] } ] }
			""");
		var bound = await services.GetRequiredService<FormBinder>().BindAsync(definition);

		// Each place replaces the tokens it knows and leaves the Framework's as written.
		Assert.That(bound.Field("Name").Value, Is.EqualTo(written));
		Assert.That(bound.Sections[0].Description, Is.EqualTo(written));
		Assert.That(bound.Field("Name").RequiredMessage, Is.EqualTo("Name: " + written));
		Assert.That(bound.Field("Name").Rules.Single().Message, Is.EqualTo("Name 3: " + written));
		Assert.That(bound.Field("Row0").Label, Is.EqualTo("Alpha: " + written));
	}

	/// <summary>A <c>url</c> source puts the values of fields into its address, and the Framework's own tokens stay as written.</summary>
	[Test]
	public void AnAddressHoldsOnlyTheFormsTokens() {
		// An address that names a field and two tokens the built-in resolver knows.
		var declaration = new DataSource { Name = "States", Provider = DataSource.UrlProvider, Source = "https://example.test/{Country}/{StartPath}/{CurrentYear}" };
		var source = (UrlFormOptionDataSource)new UrlFormDataSourceProvider().CreateDataSource(declaration, new FormValues { ["Country"] = "a u" });

		// The field's value is encoded into the address and the other tokens are left as written.
		Assert.That(source.Address, Is.EqualTo("https://example.test/a%20u/{StartPath}/{CurrentYear}"));
	}

	/// <summary>A form to fill in keeps the value of a hidden field and leaves out what else is hidden.</summary>
	[TestCase(FormMode.New)]
	[TestCase(FormMode.Edit)]
	public async Task AFormToFillInKeepsHiddenFieldsAsHiddenValues(FormMode mode) {
		// Bind the form of display policies for filling in.
		using var services = CreateServices();
		var context = new FormBindContext { Mode = mode, Values = new FormValues { ["Filled"] = "f", ["InFilled"] = "x" } };
		var bound = await services.GetRequiredService<FormBinder>().BindAsync(FormMarkup.ReadJson(DisplayForm), context);
		var secret = bound.Field("Secret");

		// The hidden label and section are gone, the hidden text box is a hidden field with its value, and what hides when empty stays to be filled in.
		Assert.That(
			bound.GetAllBlocks().Select(control => control.Id),
			Is.EqualTo(new[] {
				"Shown", "Secret", "Optional", "Filled", "Page", "EmptyGroup", "InEmpty", "FilledGroup", "Row", "InFilled", "EmptySection", "InEmptySection"
			})
		);
		Assert.That(secret, Is.TypeOf<HiddenField>());
		Assert.That(secret.Value, Is.EqualTo("s3"));
		Assert.That(bound.Field("Page"), Is.TypeOf<HiddenField>());
		Assert.That(bound.GetAllBlocks().Select(DisplayOf), Is.All.EqualTo(FormDisplayPolicy.Always));
	}

	/// <summary>A read-only view leaves out what is hidden and what hides when it has no value.</summary>
	[Test]
	public async Task AViewLeavesOutWhatIsHiddenOrEmpty() {
		// Bind the form of display policies for reading.
		using var services = CreateServices();
		var context = new FormBindContext { Mode = FormMode.View, Values = new FormValues { ["Filled"] = "f", ["InFilled"] = "x" } };
		var bound = await services.GetRequiredService<FormBinder>().BindAsync(FormMarkup.ReadJson(DisplayForm), context);

		// Only what has something to show is left. A section stays for a value anywhere inside it.
		Assert.That(bound.GetAllBlocks().Select(control => control.Id), Is.EqualTo(new[] { "Shown", "Filled", "FilledGroup", "Row", "InFilled" }));
		Assert.That(bound.GetAllBlocks().Select(DisplayOf), Is.All.EqualTo(FormDisplayPolicy.Always));
	}

	/// <summary>A definition with a mistake is not bound, and the mistake is named before any source is asked for its rows.</summary>
	[Test]
	public async Task ADefinitionWithAMistakeIsNotBound() {
		// A field without an identifier, beside a repeater whose source would be fetched first.
		var provider = new RecordingFormDataSourceProvider(new Option("a", "Alpha"));
		using var services = FormFixtures.CreateServices(collection => collection.AddNamedSingleton<IFormDataSourceProvider>("counting", _ => provider));
		var definition = FormFixtures.Form(
			new FieldRepeater { DataSource = "Rows", Children = [new TextBox { Id = "Row{@}" }] },
			new TextBox { Label = "Name" }
		) with { DataSources = [new DataSource { Name = "Rows", Provider = "counting" }] };

		// Binding names the mistake and fetches nothing.
		await Assert.ThatAsync(async () => await services.GetRequiredService<FormBinder>().BindAsync(definition),
			Throws.InvalidOperationException.With.Message.Contains("labelled 'Name' has no id"));
		Assert.That(provider.Declarations, Is.Empty);
	}

	/// <summary>The caller's cancellation reaches the fetching of the sources.</summary>
	[Test]
	public async Task ACancelledBindFetchesNothing() {
		// A token that is already cancelled.
		using var services = CreateServices();
		using var cancellation = new CancellationTokenSource();
		cancellation.Cancel();

		// The bind ends as cancelled.
		await Assert.ThatAsync(
			async () => await services.GetRequiredService<FormBinder>().BindAsync(FormFixtures.Read("Everything.xml"), null, cancellation.Token),
			Throws.InstanceOf<OperationCanceledException>()
		);
	}

	/// <summary>Binding synchronously gives the form that binding asynchronously gives, nested repeaters and their sources included.</summary>
	[Test]
	public async Task BindingSynchronouslyGivesTheSameForm() {
		using var services = FormFixtures.CreateServices(collection => {
			collection.AddFormDataSource("Crews", _ => new ListDataSource<Option>([new Option("red", "Red"), new Option("blue", "Blue")]));
			collection.AddFormDataSource("Members-red", _ => new ListDataSource<Option>([new Option("ann", "Ann"), new Option("bob", "Bob")]));
			collection.AddFormDataSource("Members-blue", _ => new ListDataSource<Option>([new Option("cy", "Cy")]));
			collection.AddFormDataSource("Countries", _ => new ListDataSource<Option>([new Option("AU", "Australia")]));
		});
		var binder = services.GetRequiredService<FormBinder>();
		var repeaters = FormMarkup.ReadJson("""
			{ "sections": [ { "fields": [
				{ "type": "fieldRepeater", "dataSource": "Crews", "fields": [
					{ "type": "dropDownList", "id": "Lead-{Value}", "label": "Lead of {Text}", "dataSource": "Members-{Value}" },
					{ "type": "fieldRepeater", "dataSource": "Members-{Value}", "fields": [
						{ "type": "textBox", "id": "Role-{Value}-{{Value}}", "label": "{{Text}} of {Text}" } ] } ] } ] } ] }
			""");

		// Each fixture and the nested repeaters bind to the same JSON both ways, in every mode.
		foreach (var definition in FormFixtures.PairedForms.Select(name => FormFixtures.Read(name + ".json")).Append(repeaters))
			foreach (var mode in new[] { FormMode.New, FormMode.Edit, FormMode.View }) {
				var context = new FormBindContext { Mode = mode, Values = new FormValues { ["FullName"] = "Ada" } };
				Assert.That(FormMarkup.WriteJson(binder.Bind(definition, context)), Is.EqualTo(FormMarkup.WriteJson(await binder.BindAsync(definition, context))));
			}
	}

	/// <summary>Every SH2 definition binds in every mode once a host supplies the sources that replaced its SQL.</summary>
	[TestCaseSource(typeof(FormFixtures), nameof(FormFixtures.LegacyForms))]
	public async Task ALegacyFormBindsInEveryMode(string name) {
		// A binder of a host without a container, which answers every source with the same two rows.
		using var services = CreateServices();
		var binder = new AnySourceFormBinder(services);
		var filled = await binder.BindAsync(FormFixtures.Read(name));

		// For filling in, every repeater is expanded, every source has delivered its rows and the result is a sound form.
		Assert.That(filled.GetAllBlocks().OfType<FieldRepeater>(), Is.Empty);
		Assert.That(filled.Validate().ErrorMessages, Is.Empty);
		Assert.That(filled.GetAllFields().OfType<ChoiceField>().Where(choice => choice.DataSource != null).Select(choice => choice.Options.Length),
			Is.All.GreaterThanOrEqualTo(2));
		Assert.That(filled.GetAllFields().OfType<ChoiceField>().SelectMany(choice => choice.Options).Select(option => option.Value), Is.All.Not.Null);

		// The other modes bind as well.
		foreach (var mode in new[] { FormMode.Edit, FormMode.View })
			Assert.That((await binder.BindAsync(FormFixtures.Read(name), new FormBindContext { Mode = mode })).Validate().ErrorMessages, Is.Empty);
	}

	// The services of a host that has the country list the fixtures name, and optionally its own way of fetching an address.
	private static ServiceProvider CreateServices(IFormDataSourceProvider urlProvider = null)
		=> FormFixtures.CreateServices(collection => {
			collection.AddFormDataSource("Countries", _ => new ListDataSource<Option>([new Option("au", "Australia"), new Option("nz", "New Zealand")]));
			if (urlProvider != null)
				collection.AddNamedSingleton(DataSource.UrlProvider, _ => urlProvider);
		});

	// The options of a choice field as lines of value and text.
	private static string[] ListOptions(Form form, string id)
		=> ((ChoiceField)form.Field(id)).Options.Select(option => $"{option.Value}={option.Text}").ToArray();

	#region Inner Types

	/// <summary>A binder that answers every data source with the same rows, as a host without named registrations would by overriding.</summary>
	private sealed class AnySourceFormBinder : FormBinder {
		private readonly RecordingFormDataSourceProvider _provider = new(
			new Option("a", "Alpha") { Data = new Dictionary<string, string> { ["Name"] = "Alpha", ["Display"] = "Alpha Display" } },
			new Option("b", "Beta") { Data = new Dictionary<string, string> { ["Name"] = "Beta", ["Display"] = "Beta Display" } }
		);

		/// <summary>Creates the binder.</summary>
		/// <param name="services">The services the base class asks for, which this binder does not use for sources.</param>
		public AnySourceFormBinder(IServiceProvider services)
			: base(services, new FormMessages()) {
		}

		/// <summary>Answers every provider name with the one provider.</summary>
		/// <param name="name">The provider's name, which is not looked at.</param>
		protected override IFormDataSourceProvider GetDataSourceProvider(string name) => _provider;
	}

	#endregion

	// The display of a block that has one, and Always for one that has none.
	private static FormDisplayPolicy DisplayOf(Block block)
		=> block switch {
			Field field => field.Display,
			Section section => section.Display,
			FieldRepeater repeater => repeater.Display,
			Label label => label.Display,
			HtmlBox link => link.Display,
			_ => FormDisplayPolicy.Always
		};
}
