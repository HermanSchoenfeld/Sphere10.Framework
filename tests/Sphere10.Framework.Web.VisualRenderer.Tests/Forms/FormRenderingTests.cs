// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Sphere10.Framework.Data.Forms;
using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Web.VisualRenderer.Tests;

/// <summary>
/// Verifies that the renderer draws a bound form completely: a real form with its native constraints and the specification the forms
/// script checks values with, its columns as the renderer's columns, the server's messages in their slots, the answers of a submission
/// read-only, and the text output.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class FormRenderingTests {

	/// <summary>A form to fill in is a real form that posts to its action with its version, its hash and the spam trap.</summary>
	[Test]
	public async Task AFormToFillInIsARealForm() {
		var form = await FormTestData.BuildAsync(FormTestData.GalleryJson);
		var page = Render(form);
		var body = page.QuerySelector("form.ln-form-body");

		// The form names itself and its definition, and the hash is that of the definition as it was written.
		Assert.That(body.GetAttribute("action"), Is.EqualTo(FormTestData.Action));
		Assert.That(body.GetAttribute("method"), Is.EqualTo("post"));
		Assert.That(body.GetAttribute("data-ln-form-name"), Is.EqualTo("gallery"));
		Assert.That(body.GetAttribute("data-ln-form-version"), Is.EqualTo("1"));
		Assert.That(body.GetAttribute("data-ln-form-hash"), Is.EqualTo(FormMarkup.ReadJson(FormTestData.GalleryJson).GetHash()).And.Length.EqualTo(64));
		Assert.That(body.HasAttribute("data-ln-form-keep-draft"), Is.True);
		Assert.That(body.GetAttribute("data-ln-form-submitted-message"), Is.EqualTo("Thank you. We will be in touch."));

		// A file field makes the form a multipart one, and the trap is an empty text input out of the tab order.
		Assert.That(body.GetAttribute("enctype"), Is.EqualTo("multipart/form-data"));
		var trap = body.QuerySelector("input[name='ln-trap']");
		Assert.That(trap.GetAttribute("tabindex"), Is.EqualTo("-1"));
		Assert.That(trap.GetAttribute("value"), Is.Empty);
		Assert.That(body.QuerySelector("button[type=submit]").TextContent.Trim(), Is.EqualTo("Send enquiry"));
		Assert.That(body.QuerySelector("button[type=submit]").HasAttribute("disabled"), Is.False);

		// Nothing failed, so the summary and the form's error are hidden.
		Assert.That(page.QuerySelector("[data-ln-form-summary]").HasAttribute("hidden"), Is.True);
		Assert.That(page.QuerySelector("[data-ln-form-error]").HasAttribute("hidden"), Is.True);
		Assert.That(page.QuerySelector("[data-ln-form-submitted]").HasAttribute("hidden"), Is.True);
	}

	/// <summary>A form without an action is drawn as a preview, whose submit button is disabled.</summary>
	[Test]
	public async Task AFormWithoutAnActionIsAPreview() {
		var form = await FormTestData.BuildAsync(FormTestData.GalleryJson, options: new FormViewOptions());
		var body = Render(form).QuerySelector("form.ln-form-body");
		Assert.That(body.HasAttribute("data-ln-form-preview"), Is.True);
		Assert.That(body.QuerySelector("button[type=submit]").HasAttribute("disabled"), Is.True);
	}

	/// <summary>Each kind of field draws the control of its kind, with the native constraints of its rules.</summary>
	[Test]
	public async Task EachFieldDrawsItsNativeControl() {
		var page = Render(await FormTestData.BuildAsync(FormTestData.GalleryJson));
		IElement Control(string name)
			=> page.QuerySelector($"[data-ln-form-field='{name}'] input, [data-ln-form-field='{name}'] select, [data-ln-form-field='{name}'] textarea");

		// Text takes the strictest lengths of its rules, and a shared rule set counts as its own.
		var firstName = Control("FirstName");
		Assert.That(firstName.GetAttribute("type"), Is.EqualTo("text"));
		Assert.That(firstName.HasAttribute("required"), Is.True);
		Assert.That(firstName.GetAttribute("minlength"), Is.EqualTo("2"));
		Assert.That(firstName.GetAttribute("maxlength"), Is.EqualTo("80"));
		Assert.That(firstName.GetAttribute("pattern"), Is.EqualTo("[A-Za-z '\\-]+"));

		// The typed inputs take the types of HTML.
		Assert.That(Control("Email").GetAttribute("type"), Is.EqualTo("email"));
		Assert.That(Control("Phone").GetAttribute("type"), Is.EqualTo("tel"));
		Assert.That(Control("Phone").GetAttribute("pattern"), Is.EqualTo(PhoneBox.Pattern));
		Assert.That(Control("Website").GetAttribute("type"), Is.EqualTo("url"));
		Assert.That(Control("Website").GetAttribute("placeholder"), Is.EqualTo("https://"));
		Assert.That(Control("Seats").GetAttribute("type"), Is.EqualTo("number"));
		Assert.That(Control("Seats").GetAttribute("min"), Is.EqualTo("1"));
		Assert.That(Control("Seats").GetAttribute("max"), Is.EqualTo("500"));
		Assert.That(Control("Start").GetAttribute("type"), Is.EqualTo("date"));
		Assert.That(Control("Start").GetAttribute("min"), Is.EqualTo("2026-01-01"));
		Assert.That(Control("CallTime").GetAttribute("type"), Is.EqualTo("time"));
		Assert.That(Control("Meeting").GetAttribute("type"), Is.EqualTo("datetime-local"));
		Assert.That(Control("Question").LocalName, Is.EqualTo("textarea"));
		Assert.That(Control("Brief").GetAttribute("type"), Is.EqualTo("file"));
		Assert.That(Control("Brief").GetAttribute("accept"), Is.EqualTo(".pdf, .docx"));
		Assert.That(Control("Photo").GetAttribute("accept"), Is.EqualTo("image/*"));
		Assert.That(Control("Video").GetAttribute("accept"), Is.EqualTo("video/*"));
		Assert.That(Control("Consent").GetAttribute("type"), Is.EqualTo("checkbox"));
		Assert.That(Control("Consent").GetAttribute("value"), Is.EqualTo("1"));

		// A drop-down starts with the empty choice, which shows its placeholder.
		var country = Control("Country");
		Assert.That(country.LocalName, Is.EqualTo("select"));
		Assert.That(country.QuerySelectorAll("option").Select(option => option.GetAttribute("value")), Is.EqualTo(new[] { "", "AU", "NZ" }));
		Assert.That(country.QuerySelector("option").TextContent, Is.EqualTo("Choose a country"));

		// A radio list is required through each of its buttons, and a check list is a group of boxes.
		var budget = page.QuerySelectorAll("[data-ln-form-field='Budget'] input[type=radio]");
		Assert.That(budget.Select(radio => radio.GetAttribute("value")), Is.EqualTo(new[] { "under-10k", "over-10k" }));
		Assert.That(budget.All(radio => radio.HasAttribute("required")), Is.True);
		Assert.That(page.QuerySelector("[data-ln-form-field='Budget'] [role=radiogroup]").HasAttribute("required"), Is.False);
		Assert.That(page.QuerySelectorAll("[data-ln-form-field='Interests'] input[type=checkbox]").Length, Is.EqualTo(3));

		// A hidden field is posted without a frame, and keeps the token the page replaces.
		var hidden = page.QuerySelector("input[type=hidden][name='Source']");
		Assert.That(hidden.HasAttribute("data-ln-form-hidden"), Is.True);
		Assert.That(hidden.GetAttribute("value"), Is.EqualTo("{PageUrl}"));
		Assert.That(page.QuerySelector("[data-ln-form-field='Source']"), Is.Null);
	}

	/// <summary>A label names its control, and a field's help and message slot describe it.</summary>
	[Test]
	public async Task AFieldIsLabelledAndDescribed() {
		var page = Render(await FormTestData.BuildAsync(FormTestData.GalleryJson));
		var question = page.QuerySelector("[data-ln-form-field='Question']");
		var control = question.QuerySelector("textarea");
		Assert.That(question.QuerySelector("label").GetAttribute("for"), Is.EqualTo(control.Id));
		Assert.That(question.QuerySelector("label .ln-form-required"), Is.Not.Null);
		Assert.That(control.GetAttribute("aria-describedby"), Is.EqualTo($"{control.Id}-help {control.Id}-message"));
		Assert.That(page.GetElementById(control.Id + "-help").TextContent, Is.EqualTo("At least 20 characters."));
		Assert.That(page.GetElementById(control.Id + "-message").HasAttribute("data-ln-form-message"), Is.True);

		// A group is named by its label, which is not a label of one control.
		var budget = page.QuerySelector("[data-ln-form-field='Budget']");
		var group = budget.QuerySelector("[role=radiogroup]");
		Assert.That(page.GetElementById(group.GetAttribute("aria-labelledby")).TextContent, Does.StartWith("Estimated budget"));
		Assert.That(budget.QuerySelector("label.form-label"), Is.Null);
	}

	/// <summary>The specification of a field carries what the script checks: its kind, its messages, its rules and its options.</summary>
	[Test]
	public async Task AFieldCarriesTheSpecificationTheScriptChecksWith() {
		var page = Render(await FormTestData.BuildAsync(FormTestData.GalleryJson));
		JsonObject Specification(string name) => JsonNode.Parse(page.QuerySelector($"[data-ln-form-field='{name}']").GetAttribute("data-ln-form-spec")).AsObject();

		// The shared rules come first and every message is resolved, so the page holds no message table of its own.
		var firstName = Specification("FirstName");
		Assert.That((string)firstName["kind"], Is.EqualTo("text"));
		Assert.That((bool)firstName["required"], Is.True);
		Assert.That((string)firstName["requiredMessage"], Is.EqualTo("First name is required"));
		Assert.That(firstName["rules"].AsArray().Select(rule => (string)rule["type"]), Is.EqualTo(new[] { "length", "pattern" }));
		Assert.That((string)firstName["rules"][0]["message"], Is.EqualTo("First name must be between 2 and 80 characters"));
		Assert.That((string)firstName["rules"][1]["message"], Is.EqualTo("First name may contain letters, spaces, hyphens and apostrophes only"));

		// The control's own check has its message, and a choice carries the values of its options.
		Assert.That((string)Specification("Email")["invalidMessage"], Is.EqualTo("Enter a valid email address"));
		Assert.That((string)Specification("Phone")["pattern"], Is.EqualTo(PhoneBox.Pattern));
		Assert.That(Specification("Country")["options"].AsArray().Select(value => (string)value), Is.EqualTo(new[] { "AU", "NZ" }));
		Assert.That((string)Specification("ConfirmEmail")["rules"][0]["field"], Is.EqualTo("Email"));

		// A file rule's size is in bytes, and its message reads the size for a person.
		var brief = Specification("Brief")["rules"][0];
		Assert.That((long)brief["maxBytes"], Is.EqualTo(5L << 20));
		Assert.That((string)brief["message"], Is.EqualTo("Brief must be a .pdf or .docx file no larger than 5 MB"));
	}

	/// <summary>A list that depends on another field carries the address it is fetched from and the fields it depends on.</summary>
	[Test]
	public async Task ADependentListCarriesItsSource() {
		var page = Render(await FormTestData.BuildAsync(FormTestData.GalleryJson));
		var source = JsonNode.Parse(page.QuerySelector("[data-ln-form-field='State'] select").GetAttribute("data-ln-form-source"));
		Assert.That((string)source["url"], Is.EqualTo("/api/forms/v1/gallery/sources/States?country={Country}"));
		Assert.That((string)source["valueField"], Is.EqualTo("code"));
		Assert.That((string)source["textField"], Is.EqualTo("name"));
		Assert.That(source["dependsOn"].AsArray().Select(value => (string)value), Is.EqualTo(new[] { "Country" }));

		// A list written into the page has no source to fetch.
		Assert.That(page.QuerySelector("[data-ln-form-field='Country'] select").HasAttribute("data-ln-form-source"), Is.False);
	}

	/// <summary>A host source that the page fetches for itself is fetched from the receiver's address of named sources.</summary>
	[Test]
	public async Task AHostSourceIsFetchedFromTheReceiver() {
		const string json = """
			{ "name": "f", "dataSources": [ { "name": "Regions", "resolve": "load" } ],
			  "sections": [ { "fields": [
			    { "type": "textBox", "id": "Country", "label": "Country" },
			    { "type": "dropDownList", "id": "Region", "label": "Region", "dataSource": "Regions" } ] } ] }
			""";
		var options = new FormViewOptions { Action = FormTestData.Action, SourceUrl = "https://forms.example.test/api/forms/v1/f/sources/{Name}" };
		var page = Render(await FormTestData.BuildAsync(json, options: options));
		var source = JsonNode.Parse(page.QuerySelector("[data-ln-form-field='Region'] select").GetAttribute("data-ln-form-source"));
		Assert.That((string)source["url"], Is.EqualTo("https://forms.example.test/api/forms/v1/f/sources/Regions"));
		Assert.That((string)source["valueField"], Is.EqualTo("value"));

		// Without the receiver's address the page keeps the options it was drawn with.
		var preview = Render(await FormTestData.BuildAsync(json));
		Assert.That(preview.QuerySelector("[data-ln-form-field='Region'] select").HasAttribute("data-ln-form-source"), Is.False);
	}

	/// <summary>
	/// A form's captcha shows itself from a site key, or in a frame of the receiver when the host gives the frame's address. The holder
	/// carries whichever the host gave, and with neither the form has no captcha.
	/// </summary>
	[TestCase(null, null)]
	[TestCase("site-key", null)]
	[TestCase(null, "https://forms.example.test/captcha?form=f&theme=\"dark\"")]
	[TestCase("site-key", "https://forms.example.test/captcha")]
	public async Task ACaptchaIsShownByThePageOrInAFrameOfTheReceiver(string siteKey, string frameUrl) {
		// Build a form with a captcha beside its button with what the host gave, and draw it to read and to edit.
		var options = new FormViewOptions { Action = FormTestData.Action, CaptchaSiteKey = siteKey, CaptchaFrameUrl = frameUrl };
		var form = await FormTestData.BuildAsync(CaptchaJson("\"submit\": \"send\""), options: options);
		var page = Render(form);
		var editing = new RenderOptions { Mode = RenderMode.Editable };
		var editable = new HtmlParser().ParseDocument(new HtmlRenderer().Render(FormTestData.CreatePage(form), editing).Html);

		// The view carries both, and the one holder carries both for the runtime, which uses the frame when it has an address.
		(string, string)[] expected = siteKey == null && frameUrl == null ? [] : [(siteKey ?? string.Empty, frameUrl ?? string.Empty)];
		Assert.That((form.SubmitCaptcha.SiteKey, form.SubmitCaptcha.FrameUrl), Is.EqualTo((siteKey, frameUrl)));
		Assert.That(
			page.QuerySelectorAll("form.ln-form-body [data-ln-form-captcha]").Select(holder => (holder.GetAttribute("data-sitekey"), holder.GetAttribute("data-frame"))),
			Is.EqualTo(expected)
		);
		Assert.That(
			editable.QuerySelectorAll(".ln-logical-form-captcha [data-ln-form-captcha]").Select(holder => (holder.GetAttribute("data-sitekey"), holder.GetAttribute("data-frame"))),
			Is.EqualTo(expected)
		);

		// The page draws no frame itself. The runtime does, so a page without scripts loads nothing from the receiver.
		Assert.That(page.QuerySelectorAll("iframe"), Is.Empty);
	}

	/// <summary>
	/// A captcha that names the submit button stands in the button's row, after the button, and one that names no button stands among the
	/// fields where it is written. Either way the form has one holder. One that names a button the form does not have is a mistake the binder
	/// refuses.
	/// </summary>
	[TestCase("\"submit\": \"send\"", true)]
	[TestCase("\"id\": \"Robot\"", false)]
	public async Task ACaptchaStandsBesideTheButtonItNamesOrWhereItIsWritten(string members, bool besideTheButton) {
		// Draw a form whose captcha is written after its one field.
		var options = new FormViewOptions { Action = FormTestData.Action, CaptchaFrameUrl = "https://forms.example.test/captcha" };
		var form = await FormTestData.BuildAsync(CaptchaJson(members), options: options);
		var page = Render(form);

		// The holder stands in the button's row right after the button, or in the section right after the field, never both.
		Assert.That(form.SubmitCaptcha != null, Is.EqualTo(besideTheButton));
		Assert.That(page.QuerySelectorAll("[data-ln-form-captcha]"), Has.Length.EqualTo(1));
		Assert.That(page.QuerySelectorAll(".ln-form-actions > .ln-form-submit + [data-ln-form-captcha]"), Has.Length.EqualTo(besideTheButton ? 1 : 0));
		Assert.That(page.QuerySelectorAll(".ln-form-section [data-ln-form-field='Name'] + [data-ln-form-captcha]"), Has.Length.EqualTo(besideTheButton ? 0 : 1));
	}

	/// <summary>A captcha that names the button and is written as a cell of a row of columns leaves no empty cell behind, and a cell written empty stays.</summary>
	[Test]
	public async Task ACaptchaBesideTheButtonLeavesNoCellInItsRow() {
		// A row of a field, the captcha and an empty column.
		var options = new FormViewOptions { Action = FormTestData.Action, CaptchaSiteKey = "site-key" };
		var form = await FormTestData.BuildAsync(
			"""{ "name": "f", "sections": [ { "fields": [ { "type": "columns", "fields": [ { "type": "textBox", "id": "Name" }, { "type": "captcha", "submit": "send" }, { "type": "column" } ] } ] } ], "submit": { "name": "send" } }""",
			options: options
		);

		// The row keeps the field's cell and the empty one, and the captcha stands beside the button.
		var row = form.Children.OfType<FormSectionView>().Single().Children.OfType<Columns>().Single();
		Assert.That(row.Children, Has.Length.EqualTo(2));
		Assert.That(((Column)row.Children[0]).Children.OfType<FieldView>().Single().Name, Is.EqualTo("Name"));
		Assert.That(((Column)row.Children[1]).Children, Is.Empty);
		Assert.That(form.SubmitCaptcha, Is.Not.Null);
	}

	/// <summary>A form without a captcha shows none, whatever captcha the host supplies, and a form drawn as answers shows none either.</summary>
	[Test]
	public async Task OnlyAFormToFillInWithACaptchaShowsOne() {
		// A form without a captcha and the answers of a form with one, both drawn with a captcha the host supplies.
		var options = new FormViewOptions { Action = FormTestData.Action, CaptchaSiteKey = "site-key", CaptchaFrameUrl = "https://forms.example.test/captcha" };
		var without = await FormTestData.BuildAsync("""{ "name": "f", "sections": [ { "fields": [ { "type": "textBox", "id": "Name" } ] } ] }""", options: options);
		var unlinked = await FormTestData.BuildAsync(CaptchaJson("\"id\": \"Robot\""), new FormBindContext { Mode = FormMode.View }, options);
		var linked = await FormTestData.BuildAsync(CaptchaJson("\"submit\": \"send\""), new FormBindContext { Mode = FormMode.View }, options);

		// None of them has a holder.
		Assert.That(without.SubmitCaptcha, Is.Null);
		Assert.That(Render(without).QuerySelectorAll("[data-ln-form-captcha]"), Is.Empty);
		Assert.That(Render(unlinked).QuerySelectorAll("[data-ln-form-captcha]"), Is.Empty);
		Assert.That(Render(linked).QuerySelectorAll("[data-ln-form-captcha]"), Is.Empty);
	}

	/// <summary>A form carries the receiver's own text as it was given, and a form without one has no trace of it.</summary>
	[TestCase(null)]
	[TestCase("AQGk3v/+Zx0=.\"quoted\" & <more>")]
	public async Task AFormCarriesTheTextOfItsReceiver(string state) {
		// Build the form with what the receiver gave, and draw it.
		var options = new FormViewOptions { Action = FormTestData.Action, ReceiverState = state };
		var form = await FormTestData.BuildAsync(FormTestData.GalleryJson, options: options);
		var body = Render(form).QuerySelector("form.ln-form-body");

		// The text is read back from the page unchanged, and its absence leaves the page as it was.
		Assert.That(form.ReceiverState, Is.EqualTo(state));
		Assert.That(body.GetAttribute("data-ln-form-receiver-state"), Is.EqualTo(state));
	}

	/// <summary>A form's columns are the renderer's own columns, with their authored shares of the row.</summary>
	[Test]
	public async Task ColumnsAreTheRenderersColumns() {
		var form = await FormTestData.BuildAsync(FormTestData.GalleryJson);
		var rows = form.Children.OfType<FormSectionView>().First().Children.OfType<Columns>().ToArray();
		Assert.That(rows.Select(row => row.Children.Length), Is.EqualTo(new[] { 2, 2, 2, 2 }));
		Assert.That(rows[3].Children.Cast<Column>().Select(column => column.Width), Is.EqualTo(new double?[] { 2, 1 }));
		Assert.That(((Column)rows[3].Children[1]).Children.OfType<FieldView>().Select(field => field.Name), Is.EqualTo(new[] { "State", "Postcode" }));

		// The weighted row carries its shares, and an even row leaves the layout to the theme.
		var page = Render(form);
		var weighted = page.QuerySelectorAll(".row[data-ln-column-weights]");
		Assert.That(weighted.Length, Is.EqualTo(1));
		Assert.That(weighted[0].GetAttribute("style"), Is.EqualTo("--ln-column-1:2;--ln-column-2:1"));
		Assert.That(weighted[0].QuerySelectorAll("[data-ln-form-field]").Length, Is.EqualTo(3));
	}

	/// <summary>A form drawn again with the server's messages shows them in their slots and its summary, without any script.</summary>
	[Test]
	public async Task TheServersMessagesAreShownWithoutAScript() {
		var options = new FormViewOptions {
			Action = FormTestData.Action,
			Errors = [new FormFieldMessage("Email", "Enter a valid email address"), new FormFieldMessage(null, "This form is closed")]
		};
		var context = new FormBindContext { Values = new FormValues { ["Email"] = "not-an-address" }, Mode = FormMode.Edit };
		var page = Render(await FormTestData.BuildAsync(FormTestData.GalleryJson, context, options));

		// The field shows its message under it, and its control is marked for the theme and for a screen reader.
		var field = page.QuerySelector("[data-ln-form-field='Email']");
		var control = field.QuerySelector("input");
		Assert.That(control.GetAttribute("value"), Is.EqualTo("not-an-address"));
		Assert.That(control.ClassList, Does.Contain("is-invalid"));
		Assert.That(control.GetAttribute("aria-invalid"), Is.EqualTo("true"));
		var message = field.QuerySelector("[data-ln-form-message]");
		Assert.That(message.TextContent, Is.EqualTo("Enter a valid email address"));
		Assert.That(message.ClassList, Does.Contain("d-block"));

		// The summary links to the field, and a message of the whole form stands above the submit button.
		var summary = page.QuerySelector("[data-ln-form-summary]");
		Assert.That(summary.HasAttribute("hidden"), Is.False);
		Assert.That(summary.QuerySelector("a").GetAttribute("href"), Is.EqualTo("#" + control.Id));
		Assert.That(summary.QuerySelector("a").TextContent, Is.EqualTo("Enter a valid email address"));
		var error = page.QuerySelector("[data-ln-form-error]");
		Assert.That(error.HasAttribute("hidden"), Is.False);
		Assert.That(error.TextContent, Is.EqualTo("This form is closed"));

		// Another field is drawn without a message.
		Assert.That(page.QuerySelector("[data-ln-form-field='FirstName'] input").ClassList, Does.Not.Contain("is-invalid"));
	}

	/// <summary>A form to edit is drawn with its values, its options chosen and its boxes ticked.</summary>
	[Test]
	public async Task AFormToEditIsDrawnWithItsValues() {
		var context = new FormBindContext { Values = FormTestData.CreateGalleryValues(), Mode = FormMode.Edit };
		var page = Render(await FormTestData.BuildAsync(FormTestData.GalleryJson, context));
		Assert.That(page.QuerySelector("[data-ln-form-field='FirstName'] input").GetAttribute("value"), Is.EqualTo("Ada"));
		Assert.That(page.QuerySelector("[data-ln-form-field='Country'] option[selected]").GetAttribute("value"), Is.EqualTo("AU"));
		Assert.That(page.QuerySelector("[data-ln-form-field='Budget'] input[checked]").GetAttribute("value"), Is.EqualTo("over-10k"));
		Assert.That(page.QuerySelectorAll("[data-ln-form-field='Interests'] input[checked]").Select(box => box.GetAttribute("value")),
			Is.EqualTo(new[] { "web", "apps" }));
		Assert.That(page.QuerySelector("[data-ln-form-field='Consent'] input").HasAttribute("checked"), Is.True);
		Assert.That(page.QuerySelector("[data-ln-form-field='Question'] textarea").TextContent, Is.EqualTo(FormTestData.CreateGalleryValues()["Question"]));
	}

	/// <summary>Text from an author or a visitor is encoded, so it can never become markup or end an attribute.</summary>
	[Test]
	public async Task TextIsEncoded() {
		const string json = """
			{ "name": "f", "title": "<script>alert(1)</script>",
			  "sections": [ { "title": "A & B", "fields": [
			    { "type": "textBox", "id": "Name", "label": "Name <b>bold</b>", "help": "\"quoted\"", "placeholder": "a\"b" } ] } ] }
			""";
		var context = new FormBindContext { Values = new FormValues { ["Name"] = "\"><img src=x onerror=alert(1)>" }, Mode = FormMode.Edit };
		var page = Render(await FormTestData.BuildAsync(json, context));
		Assert.That(page.QuerySelectorAll("script:not([src])").Length, Is.Zero);
		Assert.That(page.QuerySelectorAll("img, b").Length, Is.Zero);
		Assert.That(page.QuerySelector(".ln-form-title").TextContent, Is.EqualTo("<script>alert(1)</script>"));
		Assert.That(page.QuerySelector("[data-ln-form-field='Name'] label").TextContent, Does.StartWith("Name <b>bold</b>"));
		var input = page.QuerySelector("[data-ln-form-field='Name'] input");
		Assert.That(input.GetAttribute("value"), Is.EqualTo("\"><img src=x onerror=alert(1)>"));
		Assert.That(input.GetAttribute("placeholder"), Is.EqualTo("a\"b"));
		Assert.That((string)JsonNode.Parse(page.QuerySelector("[data-ln-form-field='Name']").GetAttribute("data-ln-form-spec"))["label"], Is.EqualTo("Name <b>bold</b>"));
	}

	/// <summary>A page loads the forms runtime once, however many forms it holds, and a page without a form to fill in does not load it.</summary>
	[Test]
	public async Task APageLoadsTheRuntimeOnce() {
		var form = await FormTestData.BuildAsync(FormTestData.GalleryJson);
		var document = FormTestData.CreatePage(form) with { Children = [form, form with { Id = "second" }] };
		var result = new HtmlRenderer().Render(document, new RenderOptions { Themes = ["default"], AssetBaseUrl = "assets" });
		var page = new HtmlParser().ParseDocument(result.Html);
		Assert.That(page.QuerySelectorAll("script[src$='.js']").Count(script => script.GetAttribute("src").Contains("/forms/forms")), Is.EqualTo(1));
		Assert.That(page.QuerySelectorAll("link[href*='/forms/forms']").Length, Is.EqualTo(1));
		Assert.That(result.Assets.Select(asset => asset.RelativePath), Has.Some.Contains("forms/forms").And.Some.EndsWith(".js"));
		Assert.That(result.Html, Does.Not.Contain("sphere10-forms-runtime"));

		// The identifiers of the two forms' controls differ.
		Assert.That(page.QuerySelectorAll("input[name='FirstName']").Select(input => input.Id).Distinct().Count(), Is.EqualTo(2));

		// A form drawn as answers needs no runtime.
		var view = await FormTestData.BuildAsync(FormTestData.GalleryJson, new FormBindContext { Values = FormTestData.CreateGalleryValues(), Mode = FormMode.View });
		var viewResult = new HtmlRenderer().Render(FormTestData.CreatePage(view), new RenderOptions { Themes = ["default"], AssetBaseUrl = "assets" });
		Assert.That(viewResult.Html, Does.Not.Contain("forms/forms"));
		Assert.That(viewResult.Assets.Select(asset => asset.RelativePath), Has.None.Contains("forms/forms"));
	}

	/// <summary>A form drawn as answers shows each answer read for a person under its label, and nothing a visitor could change.</summary>
	[Test]
	public async Task AFormDrawnAsAnswersShowsTheAnswers() {
		var values = FormTestData.CreateGalleryValues();
		values["Brief"] = "1d1c2b8e-6b7a-4c41-9d0e-2a2f0b8f5c11";
		var options = new FormViewOptions {
			FileUrl = "https://forms.example.test/files/{Value}",
			Files = [new FormSubmissionFile { Field = "Brief", Key = Guid.Parse(values["Brief"]), FileName = "brief.pdf" }]
		};
		var form = await FormTestData.BuildAsync(FormTestData.GalleryJson, new FormBindContext { Values = values, Mode = FormMode.View }, options);
		var page = Render(form);
		string Answer(string name) => page.QuerySelector($"[data-ln-form-field='{name}'] .ln-form-answer").TextContent;

		// There is no form and no control, only labels and answers.
		Assert.That(page.QuerySelectorAll("form, input, select, textarea, button").Length, Is.Zero);
		Assert.That(Answer("FirstName"), Is.EqualTo("Ada"));
		Assert.That(Answer("Country"), Is.EqualTo("Australia"));
		Assert.That(Answer("Budget"), Is.EqualTo("$10,000 and over"));
		Assert.That(page.QuerySelector("[data-ln-form-field='Interests'] .ln-form-answer").InnerHtml, Is.EqualTo("Websites<br>Applications"));
		Assert.That(Answer("Start"), Is.EqualTo("1 March 2026"));
		Assert.That(Answer("CallTime"), Is.EqualTo("10:30 AM"));
		Assert.That(Answer("Consent"), Is.EqualTo("Yes"));
		Assert.That(Answer("Phone"), Is.EqualTo("+61 7 3000 0000"));
		Assert.That(Answer("State"), Is.EqualTo("Not answered"));
		Assert.That(page.QuerySelector("[data-ln-form-field='Brief'] a").GetAttribute("href"), Is.EqualTo("https://forms.example.test/files/" + values["Brief"]));
		Assert.That(page.QuerySelector("[data-ln-form-field='Brief'] a").TextContent, Is.EqualTo("brief.pdf"));

		// A multiline answer keeps its lines, and the hidden field is left out.
		Assert.That(page.QuerySelector("[data-ln-form-field='Question'] .ln-form-answer br"), Is.Not.Null);
		Assert.That(page.QuerySelector("[data-ln-form-field='Source']"), Is.Null);
	}

	/// <summary>The text output lists the labels of a form to fill in, and each label with its answer for a submission.</summary>
	[Test]
	public async Task TheTextOutputListsLabelsOrAnswers() {
		var form = await FormTestData.BuildAsync(FormTestData.GalleryJson);
		var text = new TextRenderer().RenderSnippet(form);
		Assert.That(text, Does.Contain("Gallery" + Environment.NewLine));
		Assert.That(text, Does.Contain("About you" + Environment.NewLine));
		Assert.That(text, Does.Contain("First name *" + Environment.NewLine));
		Assert.That(text, Does.Contain("Phone number" + Environment.NewLine));
		Assert.That(text, Does.Not.Contain("{PageUrl}"));

		// A submission lists each answer after its label, and an empty one as not answered.
		var view = await FormTestData.BuildAsync(FormTestData.GalleryJson, new FormBindContext { Values = FormTestData.CreateGalleryValues(), Mode = FormMode.View });
		var answers = new TextRenderer().RenderSnippet(view);
		Assert.That(answers, Does.Contain("First name: Ada" + Environment.NewLine));
		Assert.That(answers, Does.Contain("Interested in: Websites, Applications" + Environment.NewLine));
		Assert.That(answers, Does.Contain("I agree to be contacted: Yes" + Environment.NewLine));
		Assert.That(answers, Does.Contain("State: Not answered"));
	}

	/// <summary>A form's label, link and image become the renderer's paragraph and media.</summary>
	[Test]
	public async Task StaticControlsBecomeTheRenderersBlocks() {
		const string json = """
			{ "name": "f", "sections": [ { "fields": [
			  { "type": "label", "id": "Intro", "text": "Hello" },
			  { "type": "htmlBox", "text": "Terms", "url": "https://example.test/terms" },
			  { "type": "image", "url": "https://example.test/logo.png", "alt": "Logo" } ] } ] }
			""";
		var form = await FormTestData.BuildAsync(json);
		var children = form.Children.OfType<FormSectionView>().Single().Children;
		Assert.That(children[0], Is.InstanceOf<Paragraph>());
		Assert.That(((Link)((Paragraph)children[1]).Content[0]).Url, Is.EqualTo("https://example.test/terms"));
		Assert.That(((Image)children[2]).Alt, Is.EqualTo("Logo"));
		var page = Render(form);
		Assert.That(page.QuerySelector("a[href='https://example.test/terms']").TextContent.Trim(), Is.EqualTo("Terms"));
		Assert.That(page.QuerySelector("img[src='https://example.test/logo.png']"), Is.Not.Null);
	}

	/// <summary>A form that the binder has not bound is refused, because its repeaters are not expanded.</summary>
	[Test]
	public void AnUnboundRepeaterIsRefused() {
		var definition = FormMarkup.ReadJson("""
			{ "name": "f", "dataSources": [ { "name": "Rows", "options": [ { "value": "1" } ] } ],
			  "sections": [ { "fields": [ { "type": "fieldRepeater", "id": "R", "dataSource": "Rows", "fields": [ { "type": "textBox", "id": "T{@}" } ] } ] } ] }
			""");
		using var services = FormTestData.CreateServices();
		Assert.That(() => services.GetRequiredService<FormPreparer>().Build(definition, FormMode.New), Throws.InvalidOperationException.With.Message.Contains("not expanded"));
	}

	// A form of one field and a captcha with the given members after it, and a submit button named send.
	private static string CaptchaJson(string members)
		=> $$"""{ "name": "f", "sections": [ { "fields": [ { "type": "textBox", "id": "Name" }, { "type": "captcha", {{members}} } ] } ], "submit": { "name": "send", "text": "Send" } }""";

	/// <summary>Renders a form on a page of its own and parses the page.</summary>
	/// <param name="form">The form.</param>
	private static IDocument Render(FormView form)
		=> new HtmlParser().ParseDocument(new HtmlRenderer()
			.Render(FormTestData.CreatePage(form), new RenderOptions { Themes = ["default"], AssetBaseUrl = "assets" }).Html);
}
