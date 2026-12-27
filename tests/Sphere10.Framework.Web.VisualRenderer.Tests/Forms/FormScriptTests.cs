// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using AngleSharp.Html.Parser;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Sphere10.Framework.Data.Forms;
using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Web.VisualRenderer.Tests;

/// <summary>
/// Runs the forms script's checks over the shared validation cases that <c>FormValidatorTests</c> runs through the server's validator.
/// Each case is bound, built and rendered as a page would be, the specification of each field is read back from the HTML, and Node runs
/// the script's own checks with the bound values. Every case must yield exactly the messages the server yields, so that the two sides
/// cannot drift apart unnoticed. The script is also run in a page of two forms to show where the captcha's token comes from. The fixture
/// is ignored on a machine without Node.
/// </summary>
[TestFixture]
public class FormScriptTests {

	private static Dictionary<string, Dictionary<string, string>> _results;

	private static string _unavailable;

	private static string _node;

	private static string _folder;

	/// <summary>The shared cases, each named by what it shows.</summary>
	public static IEnumerable<TestCaseData> SharedCases
		=> ReadCases().Select(item => new TestCaseData((string)item["name"], item["messages"].ToJsonString()).SetArgDisplayNames((string)item["name"]));

	/// <summary>Prepares every case and runs the script over them once.</summary>
	[OneTimeSetUp]
	public async Task RunTheScriptOverTheCases() {
		_node = FindNode();
		if (_node == null) {
			_unavailable = "Node is not on the PATH, so the forms script cannot be run.";
			return;
		}

		// Each case becomes the specifications its rendered page carries, the bound values and its uploads.
		var prepared = new JsonArray();
		using var services = FormTestData.CreateServices();
		var preparer = services.GetRequiredService<FormPreparer>();
		foreach (var item in ReadCases()) {
			var definition = FormMarkup.ReadJson(item["form"].ToJsonString());
			var context = new FormBindContext { Values = new FormValues(item["values"].AsObject().ToDictionary(pair => pair.Key, pair => (string)pair.Value)),
				ResolveAllSources = true };
			var form = await preparer.PrepareAsync(definition, context, new FormViewOptions { Action = FormTestData.Action });
			var html = new HtmlRenderer().RenderSnippet(form).Html;
			var specifications = new HtmlParser().ParseDocument(html).QuerySelectorAll("[data-ln-form-spec]")
				.Select(element => JsonNode.Parse(element.GetAttribute("data-ln-form-spec")))
				.ToArray();
			var values = new JsonObject();
			foreach (var field in Descendants(form).OfType<FieldView>())
				values[field.Name] = field.Value ?? string.Empty;
			prepared.Add(new JsonObject {
				["name"] = (string)item["name"],
				["specs"] = new JsonArray(specifications),
				["values"] = values,
				["uploads"] = item["uploads"]?.DeepClone() ?? new JsonArray()
			});
		}

		// The script reads the prepared cases and writes the messages of each.
		_folder = Path.Combine(TestContext.CurrentContext.WorkDirectory, "forms-script");
		Directory.CreateDirectory(_folder);
		await System.IO.File.WriteAllBytesAsync(Path.Combine(_folder, "forms.js"), new BuiltInThemeProvider().ReadTheme(".forms")["resources/forms/forms.js"]);
		var cases = Path.Combine(_folder, "cases.json");
		await System.IO.File.WriteAllTextAsync(cases, prepared.ToJsonString());
		_results = (await RunHarnessAsync("forms-script-harness.js", cases, Path.Combine(_folder, "results.json"))).AsArray().ToDictionary(
			result => (string)result["name"],
			result => result["messages"].AsObject().ToDictionary(pair => pair.Key, pair => (string)pair.Value)
		);
	}

	/// <summary>The script yields exactly the messages the case states, which are those the server's validator yields.</summary>
	/// <param name="name">The case's name.</param>
	/// <param name="messages">The messages the case expects, by field.</param>
	[TestCaseSource(nameof(SharedCases))]
	public void TheScriptYieldsTheMessagesOfACase(string name, string messages) {
		if (_unavailable != null)
			Assert.Ignore(_unavailable);
		var expected = JsonNode.Parse(messages).AsObject().ToDictionary(pair => pair.Key, pair => (string)pair.Value);
		Assert.That(_results[name], Is.EqualTo(expected));
	}

	/// <summary>
	/// A captcha shown in a frame of the receiver gives the form its token by a message. The script takes the message only from the frame's
	/// own window and the receiver's origin, posts the latest token as the captcha, and loads the frame again after a submission that was
	/// not accepted, so that a token is never posted twice. A form with a site key alone still shows the captcha itself.
	/// </summary>
	[Test]
	public async Task ACaptchaInAFrameGivesItsTokenByMessage() {
		// Run the script in a page of two forms, one with a frame address and a site key and one with a site key alone.
		if (_unavailable != null)
			Assert.Ignore(_unavailable);
		var results = await RunHarnessAsync("forms-captcha-harness.js", Path.Combine(_folder, "captcha-results.json"));

		// The first form shows the frame of the address it was given, in its captcha holder, and the frame wins over its site key.
		Assert.That((string)results["frameAddress"], Is.EqualTo("https://forms.example.com/captcha?form=enquiry"));
		Assert.That((int)results["frames"], Is.EqualTo(1));
		Assert.That((bool)results["frameInHolder"], Is.True);
		Assert.That(results["rendered"].AsArray().Select(key => (string)key), Is.EqualTo(new[] { "inline-key" }));

		// Each step posts the form once. A token is taken only from the frame's own window, the receiver's origin and a message of the
		// right type. A refused or failed post drops the token and loads the frame again, and an accepted one leaves the frame alone.
		var steps = results["steps"].AsArray().Select(step => $"{(string)step["name"]}: {(string)step["captcha"] ?? "none"}, {(int)step["loads"]} loads");
		Assert.That(steps, Is.EqualTo(new[] {
			"nothing told: none, 2 loads",
			"told by another window: none, 3 loads",
			"told from another origin: none, 4 loads",
			"told something else: none, 5 loads",
			"told a token: token-1, 6 loads",
			"posted again: none, 7 loads",
			"told a token and then none: none, 8 loads",
			"told a token before a failed post: token-3, 9 loads",
			"told a token that is accepted: token-4, 9 loads"
		}));
		Assert.That((string)results["frameHeight"], Is.EqualTo("80px"));
		Assert.That((string)results["state"], Is.EqualTo("submitted"));

		// The form with a site key alone posts its own widget's response and resets the widget after a refusal, as before.
		Assert.That((string)results["inlineCaptcha"], Is.EqualTo("inline-token"));
		Assert.That(results["resets"].AsArray().Select(widget => (string)widget), Is.EqualTo(new[] { "widget-1" }));

		// A text the receiver gave the first form is posted back as it was given, and the second form posts nothing it did not post before.
		Assert.That((string)results["framedState"], Is.EqualTo("AQ+/=.sealed"));
		Assert.That(
			results["inlinePayload"].AsArray().Select(name => (string)name),
			Is.EqualTo(new[] { "values", "version", "hash", "page", "elapsed", "trap", "captcha" })
		);
	}

	/// <summary>
	/// An accepted submission shows the success message the receiver drew, as markup in the success panel. A reply without one shows its
	/// one-line message, and a reply with neither leaves the form's own message.
	/// </summary>
	[Test]
	public async Task TheReceiversSuccessMessageIsShown() {
		// Post three forms, each accepted with another reply.
		if (_unavailable != null)
			Assert.Ignore(_unavailable);
		var results = (await RunHarnessAsync("forms-success-harness.js", Path.Combine(_folder, "success-results.json"))).AsArray();

		// Every form is sent, its panel shown in place of its fields.
		Assert.That(results.Select(form => (string)form["state"]), Is.All.EqualTo("submitted"));
		Assert.That(results.Select(form => (bool)form["shown"] && (bool)form["bodyHidden"]), Is.All.True);

		// The first shows the receiver's markup, and the others show text: the reply's message, then the form's own.
		Assert.That((string)results[0]["markup"], Is.EqualTo("<h2>Thanks, Ada</h2><p>We will reply to <strong>ada@example.test</strong>.</p>"));
		Assert.That((bool)results[0]["success"], Is.True);
		Assert.That(results.Skip(1).Select(form => (string)form["markup"]), Is.All.Null);
		Assert.That(results.Skip(1).Select(form => (string)form["text"]), Is.EqualTo(new[] { "Sent", "Your message is on its way." }));
	}

	/// <summary>
	/// After an accepted submission the script sends the visitor to the form's address only when it is a web address or a path of the page's
	/// own site. A path that a browser reads as another site's address, such as <c>//host</c> or <c>/\host</c>, or one with a tab or a line
	/// break that a browser drops before reading it, leaves the visitor on the page with the success message.
	/// </summary>
	[Test]
	public async Task OnlyAWebAddressOrAPathOfTheSiteIsFollowed() {
		// Post one form for each address, each accepted with a reply that names no address of its own.
		if (_unavailable != null)
			Assert.Ignore(_unavailable);
		var results = (await RunHarnessAsync("forms-redirect-harness.js", Path.Combine(_folder, "redirect-results.json"))).AsArray()
			.ToDictionary(result => (string)result["redirect"], result => (string)result["sentTo"]);

		// Web addresses and the site's own paths are followed as they were given, and nothing else is followed at all.
		Assert.That(results["https://example.org/thanks"], Is.EqualTo("https://example.org/thanks"));
		Assert.That(results["HTTP://EXAMPLE.ORG/THANKS"], Is.EqualTo("HTTP://EXAMPLE.ORG/THANKS"));
		Assert.That(results["/thanks"], Is.EqualTo("/thanks"));
		Assert.That(results["/"], Is.EqualTo("/"));
		Assert.That(results["//attacker.example/thanks"], Is.Null);
		Assert.That(results["/\\attacker.example/thanks"], Is.Null);
		Assert.That(results["/\t/attacker.example/thanks"], Is.Null);
		Assert.That(results["/\n/attacker.example/thanks"], Is.Null);
		Assert.That(results["javascript:alert(1)"], Is.Null);
		Assert.That(results["thanks"], Is.Null);
	}

	/// <summary>Runs a harness of this folder with Node, giving it the script and the paths it works with, and reads the results it writes.</summary>
	/// <param name="harness">The file name of the harness.</param>
	/// <param name="paths">The paths the harness takes after the script's, the last of which is the file it writes its results to.</param>
	private static async Task<JsonNode> RunHarnessAsync(string harness, params string[] paths) {
		// Start Node on the harness, without a window and with its errors kept for the failure message.
		var start = new ProcessStartInfo(_node) { RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true };
		foreach (var argument in paths.Prepend(Path.Combine(_folder, "forms.js")).Prepend(Path.Combine(AppContext.BaseDirectory, "Forms", harness)))
			start.ArgumentList.Add(argument);
		using var process = Process.Start(start);
		var errors = await process.StandardError.ReadToEndAsync();
		await process.WaitForExitAsync();

		// A harness that failed says why.
		Assert.That(process.ExitCode, Is.Zero, errors);
		return JsonNode.Parse(await System.IO.File.ReadAllTextAsync(paths[^1]));
	}

	/// <summary>The shared cases, from the server's test project.</summary>
	private static JsonObject[] ReadCases()
		=> JsonNode.Parse(System.IO.File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Forms", "validation-cases.json"))).AsArray().Select(item => item.AsObject()).ToArray();

	/// <summary>Every node of a form, its fields among them.</summary>
	private static IEnumerable<Node> Descendants(Node node) {
		yield return node;
		var children = node switch {
			Container container => container.Children,
			_ => Array.Empty<Block>()
		};
		foreach (var descendant in children.SelectMany(Descendants))
			yield return descendant;
	}

	/// <summary>Finds Node on the PATH, or returns null.</summary>
	private static string FindNode()
		=> (Environment.GetEnvironmentVariable("PATH") ?? string.Empty).Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
			.SelectMany(folder => new[] { Path.Combine(folder, "node.exe"), Path.Combine(folder, "node") })
			.FirstOrDefault(System.IO.File.Exists);
}
