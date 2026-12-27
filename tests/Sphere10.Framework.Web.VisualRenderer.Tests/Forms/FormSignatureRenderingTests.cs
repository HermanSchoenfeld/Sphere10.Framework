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
using NUnit.Framework;
using Sphere10.Framework.Data.Forms;
using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Web.VisualRenderer.Tests;

/// <summary>
/// A signature is drawn as a box to sign in with a mouse, a finger or a pen, with buttons to redo it, to finish it and to type a name instead,
/// and a line under it for the moment it was finished; a form drawn as answers shows the stored drawing and when it was signed.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class FormSignatureRenderingTests {

	private const string Json = """
		{ "name": "job", "version": "1", "sections": [ { "fields": [
		  { "type": "textBox", "id": "Name", "label": "Name" },
		  { "type": "signatureBox", "id": "Signature", "label": "Customer signature", "required": true, "help": "Sign as the customer" } ] } ] }
		""";

	/// <summary>
	/// A signature to fill in is a box with a canvas and the hint, the hidden line for the moment it was finished, Redo, Finish, Type instead and
	/// the hidden typed name, and it makes the form multipart.
	/// </summary>
	[Test]
	public async Task ASignatureIsABoxToSignIn() {
		var page = Render(await FormTestData.BuildAsync(Json));
		var field = page.QuerySelector("[data-ln-form-field='Signature']");
		var box = field.QuerySelector("[data-ln-form-pad]");

		// The field is of the signature kind, which the forms script checks and posts as an attachment that is required, limited to 256 KB and
		// reads no accepted types.
		Assert.That(field.GetAttribute("data-ln-form-kind"), Is.EqualTo("signature"));
		var spec = JsonNode.Parse(field.GetAttribute("data-ln-form-spec"));
		Assert.That(((string)spec["kind"], (bool)spec["signature"], (bool)spec["required"]), Is.EqualTo(("attachment", true, true)));
		var rule = spec["rules"].AsArray().Single();
		Assert.That(((string)rule["type"], (long)rule["maxBytes"], rule["accept"]), Is.EqualTo(("file", 262144L, (JsonNode)null)));
		Assert.That(page.QuerySelector("form.ln-form-body").GetAttribute("enctype"), Is.EqualTo("multipart/form-data"));

		// The box is a labelled group a keyboard reaches, which says it is required and what describes it, and holds a canvas and the hint.
		var label = field.QuerySelector(".form-label");
		Assert.That(box.GetAttribute("tabindex"), Is.EqualTo("0"));
		Assert.That(box.GetAttribute("role"), Is.EqualTo("group"));
		Assert.That(box.GetAttribute("aria-labelledby"), Is.EqualTo(label.Id));
		Assert.That(label.TextContent, Does.StartWith("Customer signature"));
		Assert.That(box.GetAttribute("aria-required"), Is.EqualTo("true"));
		Assert.That(box.HasAttribute("required"), Is.False);
		Assert.That(box.GetAttribute("aria-describedby"), Is.EqualTo(box.Id + "-help " + box.Id + "-message"));
		Assert.That(box.QuerySelector("canvas.ln-form-signature-canvas"), Is.Not.Null);
		Assert.That(box.QuerySelector(".ln-form-signature-hint").TextContent, Is.EqualTo("Sign here"));
		Assert.That(box.QuerySelector("[data-ln-form-pad-status]").TextContent,
			Is.EqualTo("Not signed. Draw with a mouse, a finger or a pen, or choose Type instead, then Finish."));

		// Under the box, the line that shows when it was finished, hidden until then.
		var signed = field.QuerySelector("[data-ln-form-pad-signed]");
		Assert.That((signed.HasAttribute("hidden"), signed.PreviousElementSibling), Is.EqualTo((true, box)));

		// Redo, Finish, which has nothing to finish yet, Type instead and the typed name, which is hidden until asked for and names the visitor.
		Assert.That(field.QuerySelector("[data-ln-form-pad-redo]").TextContent, Is.EqualTo("Redo"));
		var finish = field.QuerySelector("[data-ln-form-pad-finish]");
		Assert.That((finish.TextContent, finish.HasAttribute("disabled")), Is.EqualTo(("Finish", true)));
		Assert.That(field.QuerySelector("[data-ln-form-pad-clear]"), Is.Null);
		Assert.That(field.QuerySelectorAll(".ln-form-signature-tools button").Select(button => button.TextContent), Is.EqualTo(new[] { "Redo", "Finish", "Type instead" }));
		var type = field.QuerySelector("[data-ln-form-pad-type]");
		var typed = field.QuerySelector("[data-ln-form-pad-typed]");
		Assert.That((type.TextContent, type.GetAttribute("aria-controls"), type.GetAttribute("aria-expanded")), Is.EqualTo(("Type instead", typed.Id, "false")));
		Assert.That((typed.GetAttribute("type"), typed.HasAttribute("hidden"), typed.GetAttribute("autocomplete")), Is.EqualTo(("text", true, "name")));
		Assert.That(field.QuerySelectorAll("button").All(button => button.GetAttribute("type") == "button"), Is.True);

		// A screen reader hears the buttons and the typed name with the field's label, so that the boxes of a page are told apart.
		Assert.That(field.QuerySelectorAll(".ln-form-signature-tools button, [data-ln-form-pad-typed]").Select(control => control.GetAttribute("aria-describedby")),
			Is.EqualTo(Enumerable.Repeat(label.Id, 4)));

		// The drawing goes in a file input out of sight, which comes first so that the forms script posts it, and the moment in a hidden value
		// of the same name. Neither is required of the browser, which cannot fill them.
		var file = box.QuerySelector("input[type=file]");
		Assert.That(field.QuerySelector("input:not([type=hidden]), select, textarea"), Is.SameAs(file));
		Assert.That((file.GetAttribute("name"), file.GetAttribute("accept"), file.GetAttribute("tabindex"), file.GetAttribute("aria-hidden")), Is.EqualTo(("Signature", "image/png", "-1", "true")));
		Assert.That(file.HasAttribute("required"), Is.False);
		var moment = box.QuerySelector("input[type=hidden][data-ln-form-hidden]");
		Assert.That((moment.GetAttribute("name"), moment.GetAttribute("value")), Is.EqualTo(("Signature", "")));
	}

	/// <summary>A page loads the signature script and stylesheet once, beside the forms runtime, and only when a form asks for a signature.</summary>
	[Test]
	public async Task OnlyAPageWithASignatureLoadsItsScript() {
		const string Twice = """
			{ "name": "two", "sections": [ { "fields": [
			  { "type": "signatureBox", "id": "Customer", "label": "Customer" },
			  { "type": "signatureBox", "id": "Driver", "label": "Driver" } ] } ] }
			""";
		var result = new HtmlRenderer().Render(FormTestData.CreatePage(await FormTestData.BuildAsync(Twice)), new RenderOptions { Themes = ["default"], AssetBaseUrl = "assets" });
		var page = new HtmlParser().ParseDocument(result.Html);
		Assert.That(page.QuerySelectorAll("script[src$='/resources/forms/signature.js']").Length, Is.EqualTo(1));
		Assert.That(page.QuerySelectorAll("link[href$='/resources/forms/signature.css']").Length, Is.EqualTo(1));
		Assert.That(page.QuerySelectorAll("script[src$='/resources/forms/forms.js']").Length, Is.EqualTo(1));
		Assert.That(result.Assets.Select(asset => asset.RelativePath), Has.Some.EndsWith("resources/forms/signature.js").And.Some.EndsWith("resources/forms/forms.js"));
		Assert.That(result.Html, Does.Not.Contain("sphere10-forms-signature-runtime"));

		// A form without one loads only the forms runtime, which is the same as before signatures existed
		var plain = new HtmlRenderer().Render(FormTestData.CreatePage(await FormTestData.BuildAsync(FormTestData.GalleryJson)), new RenderOptions { Themes = ["default"], AssetBaseUrl = "assets" });
		Assert.That(plain.Html, Does.Not.Contain("signature.js").And.Not.Contain("signature.css"));
		Assert.That(plain.Assets.Select(asset => asset.RelativePath), Has.None.Contains("signature"));
	}

	/// <summary>A field's placeholder is the hint in the box, and a message of the server marks the box.</summary>
	[Test]
	public async Task AHintAndAMessageAreShownInTheBox() {
		var options = new FormViewOptions { Action = FormTestData.Action, Errors = [new FormFieldMessage("Signature", "Draw the signature again")] };
		var page = Render(await FormTestData.BuildAsync(Json.Replace("\"help\": \"Sign as the customer\"", "\"placeholder\": \"Customer signs here\""), options: options));
		var box = page.QuerySelector("[data-ln-form-pad]");
		Assert.That(box.QuerySelector(".ln-form-signature-hint").TextContent, Is.EqualTo("Customer signs here"));
		Assert.That(box.ClassList, Does.Contain("is-invalid"));
		Assert.That(box.GetAttribute("aria-invalid"), Is.EqualTo("true"));
		Assert.That(page.QuerySelector("[data-ln-form-field='Signature'] [data-ln-form-message]").TextContent, Is.EqualTo("Draw the signature again"));
	}

	/// <summary>
	/// A form drawn as answers shows the stored drawing when the host gives its address, and when it was signed: the moment of the stored
	/// file, or the moment that is the value of a host that keeps no file.
	/// </summary>
	[Test]
	public async Task AnAnsweredSignatureShowsTheDrawingAndWhenItWasSigned() {
		// A stored drawing with an address.
		var key = Guid.Parse("0f8fad5b-d9cb-469f-a165-70867728950e");
		var stored = new FormViewOptions {
			FileUrl = "https://forms.example.test/files/{Value}",
			Files = [new FormSubmissionFile { Field = "Signature", Key = key, FileName = "signature.png", SignedUtc = new DateTime(2026, 12, 24, 5, 30, 12, DateTimeKind.Utc) }]
		};
		var answered = new FormBindContext { Values = new FormValues { ["Name"] = "Ada", ["Signature"] = key.ToString() }, Mode = FormMode.View };
		var page = Render(await FormTestData.BuildAsync(Json, answered, stored));
		var answer = page.QuerySelector("[data-ln-form-field='Signature'] .ln-form-answer");
		Assert.That(answer.QuerySelector("img").GetAttribute("src"), Is.EqualTo("https://forms.example.test/files/" + key));
		Assert.That(answer.QuerySelector("img").GetAttribute("alt"), Is.EqualTo("Customer signature"));
		Assert.That(answer.TextContent, Is.EqualTo("Signed 24 Dec 2026 05:30:12 UTC"));
		Assert.That(page.QuerySelectorAll("canvas, button, input"), Is.Empty);

		// A host that keeps no file has the moment as the value, and shows it without a drawing.
		var moment = new FormBindContext { Values = new FormValues { ["Signature"] = "2026-12-24T05:30:12.345Z" }, Mode = FormMode.View };
		var unstored = Render(await FormTestData.BuildAsync(Json, moment));
		Assert.That(unstored.QuerySelector("[data-ln-form-field='Signature'] .ln-form-answer").TextContent, Is.EqualTo("Signed 24 Dec 2026 05:30:12 UTC"));
		Assert.That(unstored.QuerySelector("[data-ln-form-field='Signature'] img"), Is.Null);

		// The text output says the same, and an unsigned box is not answered.
		var view = await FormTestData.BuildAsync(Json, answered, stored);
		Assert.That(new TextRenderer().RenderSnippet(view), Does.Contain("Customer signature: Signed 24 Dec 2026 05:30:12 UTC" + Environment.NewLine));
		var unsigned = await FormTestData.BuildAsync(Json, new FormBindContext { Mode = FormMode.View });
		Assert.That(new TextRenderer().RenderSnippet(unsigned), Does.Contain("Customer signature: Not answered"));
		Assert.That(new TextRenderer().RenderSnippet(await FormTestData.BuildAsync(Json)), Does.Contain("Customer signature *" + Environment.NewLine));
	}

	/// <summary>
	/// A host that knows its reader's zone gives it, and a form drawn as answers states when it was signed in that zone, in the page and in
	/// the text output, for a stored drawing and for a moment that is the value.
	/// </summary>
	[Test]
	public async Task AnAnsweredSignatureIsStatedInTheZoneTheHostGives() {
		var zone = TimeZoneInfo.CreateCustomTimeZone("Reader", TimeSpan.FromHours(10), "Reader", "Reader");
		var key = Guid.Parse("0f8fad5b-d9cb-469f-a165-70867728950e");
		var stored = new FormViewOptions {
			FileUrl = "https://forms.example.test/files/{Value}",
			Files = [new FormSubmissionFile { Field = "Signature", Key = key, FileName = "signature.png", SignedUtc = new DateTime(2026, 12, 24, 5, 30, 12, DateTimeKind.Utc) }],
			TimeZone = zone
		};
		var answered = new FormBindContext { Values = new FormValues { ["Name"] = "Ada", ["Signature"] = key.ToString() }, Mode = FormMode.View };
		var view = await FormTestData.BuildAsync(Json, answered, stored);
		var answer = Render(view).QuerySelector("[data-ln-form-field='Signature'] .ln-form-answer");
		Assert.That(answer.QuerySelector("img").GetAttribute("src"), Is.EqualTo("https://forms.example.test/files/" + key));
		Assert.That(answer.TextContent, Is.EqualTo("Signed 24 Dec 2026 15:30:12 UTC+10:00"));
		Assert.That(new TextRenderer().RenderSnippet(view), Does.Contain("Customer signature: Signed 24 Dec 2026 15:30:12 UTC+10:00" + Environment.NewLine));

		var moment = new FormBindContext { Values = new FormValues { ["Signature"] = "2026-12-24T05:30:12.345Z" }, Mode = FormMode.View };
		var unstored = Render(await FormTestData.BuildAsync(Json, moment, new FormViewOptions { TimeZone = zone }));
		Assert.That(unstored.QuerySelector("[data-ln-form-field='Signature'] .ln-form-answer").TextContent, Is.EqualTo("Signed 24 Dec 2026 15:30:12 UTC+10:00"));
	}

	/// <summary>The content writer fills a signature's token with Signed and its moment, as a success message or an email body reads it.</summary>
	[Test]
	public void ASignaturesTokenReadsAsSigned() {
		var form = FormMarkup.ReadJson(Json);
		var bound = FormTree.Rewrite(form, block => [block is SignatureBox signature ? signature with { Value = "2026-12-24T05:30:12Z" } : block]);
		var answers = new FormContentWriter().GetAnswers(bound);
		Assert.That(answers["Signature"], Is.EqualTo("Signed 24 Dec 2026 05:30:12 UTC"));
	}

	/// <summary>
	/// The signature script draws with pointer events and their pressure, redoes, finishes and types in the box, and gives the field signature.png
	/// as its file, and the stylesheet shows a pen over the box until it is finished.
	/// </summary>
	[Test]
	public void TheScriptDrawsWithPointerEventsAndPostsAPng() {
		var theme = new BuiltInThemeProvider().ReadTheme(".forms-signature");
		var text = System.Text.Encoding.UTF8.GetString(theme["resources/forms/signature.js"]);
		Assert.That(text, Does.Contain("\"pointerdown\"").And.Contain("\"pointermove\"").And.Contain("\"pointerup\"").And.Contain("\"pointercancel\""));
		Assert.That(text, Does.Contain("setPointerCapture").And.Contain("devicePixelRatio").And.Contain("ResizeObserver"));
		Assert.That(text, Does.Contain("\"signature.png\"").And.Contain("toDataURL(\"image/png\")").And.Contain("new DataTransfer()"));
		Assert.That(text, Does.Contain(".pressure").And.Contain("quadraticCurveTo").And.Contain("Intl.DateTimeFormat").And.Contain("timeZoneName"));
		Assert.That(text, Does.Contain("[data-ln-form-pad-redo]").And.Contain("[data-ln-form-pad-finish]").And.Not.Contain("[data-ln-form-pad-clear]"));
		var css = System.Text.Encoding.UTF8.GetString(theme["resources/forms/signature.css"]);
		Assert.That(css, Does.Contain("touch-action: none").And.Contain("aspect-ratio: 3 / 1"));
		Assert.That(css, Does.Contain("cursor: url(\"data:image/svg+xml,").And.Contain(") 3 21, crosshair;"));
	}

	/// <summary>Renders a form on a page of its own and parses the page.</summary>
	/// <param name="form">The form.</param>
	private static IDocument Render(FormView form)
		=> new HtmlParser().ParseDocument(new HtmlRenderer()
			.Render(FormTestData.CreatePage(form), new RenderOptions { Themes = ["default"], AssetBaseUrl = "assets" }).Html);
}
