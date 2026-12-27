// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Playwright;
using NUnit.Framework;
using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Web.VisualRenderer.Tests;

/// <summary>
/// The signature box in a real browser, the installed Chrome or Edge without a window, as every host shows it: a page, FormFiddle's frame or
/// a desktop app's WebView2. A visitor draws with a mouse, a pen or a finger under a pen cursor, or types a name, and only Finish signs: it
/// locks the drawing, keeps the moment and shows it under the box in the visitor's own time and zone. Redo empties the box to start again.
/// The page and its assets come from the renderer through the browser's routing, and the form's post is caught there, so no server runs.
/// The fixture is explicit, as the Blazor browser tests are, and <c>scripts/test-renderer-browser.ps1</c> runs it. The run parameters (or
/// environment variables) <c>BrowserExecutablePath</c> (<c>SPHERE10_BROWSER_EXECUTABLE</c>) name another browser and
/// <c>ScreenshotDirectory</c> (<c>SPHERE10_BROWSER_SHOTS</c>) a folder for pictures; it is ignored on a machine without a browser.
/// </summary>
[TestFixture]
[Explicit("Runs a real browser: scripts/test-renderer-browser.ps1 runs it with the installed Chrome or Edge.")]
[NonParallelizable]
[Category("Browser")]
public class SignaturePadBrowserTests {
	private const string Site = "https://renderer.test/";

	private const string OneBox = """
		{ "name": "job", "version": "1", "sections": [ { "fields": [
		  { "type": "textBox", "id": "Name", "label": "Name" },
		  { "type": "signatureBox", "id": "Signature", "label": "Customer signature", "required": true } ] } ] }
		""";

	private const string TwoBoxes = """
		{ "name": "job", "version": "1", "sections": [ { "fields": [
		  { "type": "signatureBox", "id": "Signature", "label": "Customer signature", "required": true },
		  { "type": "signatureBox", "id": "Technician", "label": "Technician signature", "required": true } ] } ] }
		""";

	private const string OptionalBox = """
		{ "name": "job", "version": "1", "sections": [ { "fields": [
		  { "type": "textBox", "id": "Name", "label": "Name" },
		  { "type": "signatureBox", "id": "Signature", "label": "Customer signature" } ] } ] }
		""";

	private const string PressFinish = "Press Finish to sign, or Redo to clear";

	private const string NotSigned = "Not signed. Draw with a mouse, a finger or a pen, or choose Type instead, then Finish.";

	private const string NotFinished = "Not finished. Choose Finish to sign, or Redo to start again.";

	// Counts the pixels of a box's canvas with ink, which is all the box draws on its transparent canvas.
	private const string InkScript = """
		canvas => {
		    const data = canvas.getContext('2d').getImageData(0, 0, canvas.width, canvas.height).data;
		    let ink = 0;
		    for (let i = 3; i < data.length; i += 4) if (data[i] > 0) ink++;
		    return ink;
		}
		""";

	private IPlaywright _playwright;
	private IBrowser _browser;
	private string _unavailable;
	private readonly List<string> _errors = [];

	/// <summary>Starts the browser, or notes why there is none.</summary>
	[OneTimeSetUp]
	public async Task StartTheBrowser() {
		var named = Setting("BrowserExecutablePath", "SPHERE10_BROWSER_EXECUTABLE");
		var executable = named ?? new[] {
			@"C:\Program Files\Google\Chrome\Application\chrome.exe", @"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe",
			@"C:\Program Files\Microsoft\Edge\Application\msedge.exe", "/usr/bin/google-chrome", "/usr/bin/chromium", "/usr/bin/microsoft-edge"
		}.FirstOrDefault(System.IO.File.Exists);
		if (executable == null) {
			_unavailable = "No Chrome or Edge is installed, so the signature box cannot be tried in a browser.";
			return;
		}
		_playwright = await Playwright.CreateAsync();
		_browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true, ExecutablePath = executable });
	}

	/// <summary>Closes the browser.</summary>
	[OneTimeTearDown]
	public async Task StopTheBrowser() {
		if (_browser != null)
			await _browser.CloseAsync();
		_playwright?.Dispose();
	}

	/// <summary>Skips a test without a browser, and forgets the errors of the last one.</summary>
	[SetUp]
	public void SetUp() {
		if (_unavailable != null)
			Assert.Ignore(_unavailable);
		_errors.Clear();
	}

	/// <summary>No script of the page failed.</summary>
	[TearDown]
	public void NoScriptFailed() {
		if (_unavailable == null)
			Assert.That(_errors, Is.Empty);
	}

	/// <summary>
	/// The mouse draws under a pen cursor, and a drawing is not yet a signature: the form refuses it as unsigned, with the banner, until Finish
	/// signs it. Finish keeps the moment, shows it under the box in the visitor's time and zone, says it, and locks the box, which then draws
	/// nothing more under the plain cursor. The form posts the drawing as a PNG with the Finish moment.
	/// </summary>
	[Test]
	public async Task TheMouseDraws_AndOnlyFinishSigns() {
		await using var context = await DesktopAsync("Australia/Sydney", "en-AU");
		var visitor = await OpenAsync(context);

		// Over the box the cursor is a pen, a picture the browser can draw, with the crosshair after it
		var cursor = await visitor.Canvas.EvaluateAsync<string>("canvas => getComputedStyle(canvas).cursor");
		Assert.That(cursor, Does.StartWith("url(\"data:image/svg+xml,").And.EndWith(", crosshair"));
		var picture = Regex.Match(cursor, "^url\\(\"(?<uri>[^\"]+)\"\\)").Groups["uri"].Value;
		var size = await visitor.Page.EvaluateAsync<int[]>("uri => new Promise((done, fail) => { const image = new Image(); image.onload = () => done([image.width, image.height]); image.onerror = fail; image.src = uri; })", picture);
		Assert.That(size, Is.EqualTo(new[] { 24, 24 }));
		Assert.That(await visitor.Finish.IsDisabledAsync(), Is.True);

		// A stroke draws, but leaves the box unsigned, with nothing to post
		await StrokeWithMouseAsync(visitor);
		Assert.That(await InkAsync(visitor), Is.GreaterThan(0));
		await Assertions.Expect(visitor.Status).ToHaveTextAsync(NotFinished);
		await Assertions.Expect(visitor.Pad).ToHaveClassAsync(new Regex("ln-form-signature-drawn"));
		await Assertions.Expect(visitor.Pad).Not.ToHaveClassAsync(new Regex("ln-form-signature-signed"));
		await Assertions.Expect(visitor.Pad.Locator(".ln-form-signature-hint")).ToBeHiddenAsync();
		await Assertions.Expect(visitor.SignedAt).ToBeHiddenAsync();
		await Assertions.Expect(visitor.Finish).ToBeEnabledAsync();
		Assert.That(await MomentAsync(visitor), Is.Empty);
		Assert.That(await FileCountAsync(visitor), Is.Zero);
		await CaptureAsync(visitor.Page, "signature-drawn-desktop");

		// Sent unfinished, the form is not sent: the box says to press Finish, is marked, is listed in the banner and has the focus
		await visitor.Submit.ClickAsync();
		await Assertions.Expect(visitor.Message).ToHaveTextAsync(PressFinish);
		await Assertions.Expect(visitor.Message).ToBeVisibleAsync();
		await Assertions.Expect(visitor.Page.Locator("[data-ln-form-summary] .ln-form-summary-list li")).ToHaveTextAsync(new[] { "Customer signature: " + PressFinish });
		await Assertions.Expect(visitor.Pad).ToHaveAttributeAsync("aria-invalid", "true");
		await Assertions.Expect(visitor.Pad).ToHaveClassAsync(new Regex("is-invalid"));
		await Assertions.Expect(visitor.Pad).ToBeFocusedAsync();
		Assert.That(visitor.Sent(), Is.Empty);
		await CaptureAsync(visitor.Page, "signature-press-finish-desktop");

		// Finish signs: the moment, shown under the box in the visitor's time and zone, the words a screen reader hears, and the drawing
		var before = DateTime.UtcNow.AddSeconds(-1);
		await visitor.Finish.ClickAsync();
		var after = DateTime.UtcNow.AddSeconds(1);
		await Assertions.Expect(visitor.Pad).ToHaveClassAsync(new Regex("ln-form-signature-signed"));
		var moment = ReadMoment(await MomentAsync(visitor));
		Assert.That(moment, Is.InRange(before, after));
		await Assertions.Expect(visitor.SignedAt).ToBeVisibleAsync();
		await Assertions.Expect(visitor.SignedAt).ToHaveTextAsync(await ShownPatternAsync(visitor.Page, moment, "Australia/Sydney"));
		await Assertions.Expect(visitor.SignedAt.Locator("time")).ToHaveAttributeAsync("datetime", await MomentAsync(visitor));
		await Assertions.Expect(visitor.Status).ToHaveTextAsync("Signed at " + await visitor.SignedAt.Locator("time").TextContentAsync() + ".");
		Assert.That(await FileCountAsync(visitor), Is.EqualTo(1));
		await Assertions.Expect(visitor.Message).ToBeEmptyAsync();
		await Assertions.Expect(visitor.Page.Locator("[data-ln-form-summary]")).ToBeHiddenAsync();
		await Assertions.Expect(visitor.Pad).ToBeFocusedAsync();
		await CaptureAsync(visitor.Page, "signature-finished-desktop");

		// Finished, the box is locked until Redo: the cursor is plain, a stroke draws nothing, and Finish and Type instead are off
		var ink = await InkAsync(visitor);
		Assert.That(await visitor.Canvas.EvaluateAsync<string>("canvas => getComputedStyle(canvas).cursor"), Is.EqualTo("default"));
		await StrokeWithMouseAsync(visitor, 0.3);
		Assert.That(await InkAsync(visitor), Is.EqualTo(ink));
		Assert.That(ReadMoment(await MomentAsync(visitor)), Is.EqualTo(moment));
		Assert.That(await visitor.Finish.IsDisabledAsync(), Is.True);
		Assert.That(await visitor.Type.IsDisabledAsync(), Is.True);

		// Sent, the drawing goes as a PNG and the value is the Finish moment
		await visitor.Submit.ClickAsync();
		await Assertions.Expect(visitor.Page.Locator("[data-ln-form-submitted]")).ToBeVisibleAsync();
		var post = visitor.Sent().Single();
		Assert.That(ReadMoment((string)ReadPayload(post)["values"]["Signature"]), Is.EqualTo(moment));
		Assert.That(Encoding.Latin1.GetString(post), Does.Contain("\u0089PNG\r\n\u001a\n"));
	}

	/// <summary>
	/// The moment under the box names the zone as it is at that moment, in January and in July, on both sides of the world: the page's clock
	/// is set to each, and the zone's name, which differs between them, is the one the browser gives for that moment.
	/// </summary>
	[TestCase("Australia/Sydney", "en-AU")]
	[TestCase("America/New_York", "en-US")]
	public async Task TheMoment_NamesTheZoneOfItsSeason(string zone, string locale) {
		var names = new List<string>();
		foreach (var moment in new[] { new DateTime(2026, 1, 15, 2, 0, 0, DateTimeKind.Utc), new DateTime(2026, 7, 15, 2, 0, 0, DateTimeKind.Utc) }) {
			await using var context = await DesktopAsync(zone, locale);
			var visitor = await OpenAsync(context);
			await visitor.Page.Clock.SetFixedTimeAsync(moment);
			await StrokeWithMouseAsync(visitor);
			await visitor.Finish.ClickAsync();
			Assert.That(ReadMoment(await MomentAsync(visitor)), Is.EqualTo(moment));
			await Assertions.Expect(visitor.SignedAt).ToHaveTextAsync(await ShownPatternAsync(visitor.Page, moment, zone));
			names.Add(await ZoneNameAsync(visitor.Page, moment));
		}
		Assert.That(names, Is.Unique);
	}

	/// <summary>
	/// An unfinished drawing in a box that is not required stops the form too, so that no drawing is dropped unseen: the box says to press
	/// Finish. Redo back to an empty box, which a box that is not required may be, clears it, and the form is sent without a signature.
	/// </summary>
	[Test]
	public async Task AnUnfinishedDrawing_InABoxThatIsNotRequired_StopsTheForm_UntilRedoEmptiesIt() {
		await using var context = await DesktopAsync("Australia/Sydney", "en-AU");
		var visitor = await OpenAsync(context, OptionalBox);
		await StrokeWithMouseAsync(visitor);
		await visitor.Submit.ClickAsync();
		await Assertions.Expect(visitor.Message).ToHaveTextAsync(PressFinish);
		await Assertions.Expect(visitor.Page.Locator("[data-ln-form-summary] .ln-form-summary-list li")).ToHaveTextAsync(new[] { "Customer signature: " + PressFinish });
		await Assertions.Expect(visitor.Pad).ToBeFocusedAsync();
		Assert.That(visitor.Sent(), Is.Empty);

		await visitor.Redo.ClickAsync();
		await Assertions.Expect(visitor.Message).ToBeEmptyAsync();
		await Assertions.Expect(visitor.Pad).Not.ToHaveClassAsync(new Regex("is-invalid"));
		await Assertions.Expect(visitor.Page.Locator("[data-ln-form-summary]")).ToBeHiddenAsync();
		await visitor.Submit.ClickAsync();
		await Assertions.Expect(visitor.Page.Locator("[data-ln-form-submitted]")).ToBeVisibleAsync();
		Assert.That((string)ReadPayload(visitor.Sent().Single())["values"]["Signature"], Is.Empty);
	}

	/// <summary>
	/// A required box sent empty is required; once it has a drawing, it says to press Finish, at once, since its message is already showing;
	/// Redo back to empty makes it required again, and Finish clears it.
	/// </summary>
	[Test]
	public async Task ARequiredBox_SaysWhatItNeeds_AsItChanges() {
		await using var context = await DesktopAsync("Australia/Sydney", "en-AU");
		var visitor = await OpenAsync(context);
		await visitor.Submit.ClickAsync();
		await Assertions.Expect(visitor.Message).ToHaveTextAsync("Customer signature is required");

		await StrokeWithMouseAsync(visitor);
		await Assertions.Expect(visitor.Message).ToHaveTextAsync(PressFinish);
		await Assertions.Expect(visitor.Page.Locator("[data-ln-form-summary] .ln-form-summary-list li")).ToHaveTextAsync(new[] { "Customer signature: " + PressFinish });

		await visitor.Redo.ClickAsync();
		await Assertions.Expect(visitor.Message).ToHaveTextAsync("Customer signature is required");
		await Assertions.Expect(visitor.Page.Locator("[data-ln-form-summary] .ln-form-summary-list li")).ToHaveTextAsync(new[] { "Customer signature is required" });

		await StrokeWithMouseAsync(visitor, 0.4);
		await Assertions.Expect(visitor.Message).ToHaveTextAsync(PressFinish);
		await visitor.Finish.ClickAsync();
		await Assertions.Expect(visitor.Message).ToBeEmptyAsync();
		await Assertions.Expect(visitor.Pad).Not.ToHaveClassAsync(new Regex("is-invalid"));
		await Assertions.Expect(visitor.Page.Locator("[data-ln-form-summary]")).ToBeHiddenAsync();
	}

	/// <summary>
	/// A typed name that is left unfinished says to press Finish once the visitor leaves the box, as any field speaks when it is left, and not
	/// before.
	/// </summary>
	[Test]
	public async Task AnUnfinishedTypedName_SaysToPressFinish_WhenTheBoxIsLeft() {
		await using var context = await DesktopAsync("Australia/Sydney", "en-AU");
		var visitor = await OpenAsync(context, OptionalBox);
		await visitor.Pad.FocusAsync();
		await visitor.Page.Keyboard.PressAsync("Enter");
		await visitor.Page.Keyboard.TypeAsync("Katherine Johnson");
		await Assertions.Expect(visitor.Message).ToBeEmptyAsync();
		await visitor.Page.Locator("[name='Name']").FocusAsync();
		await Assertions.Expect(visitor.Message).ToHaveTextAsync(PressFinish);
		Assert.That(visitor.Sent(), Is.Empty);
	}

	/// <summary>
	/// Redo empties a finished box and starts it afresh: no drawing, moment, file or timestamp, the words of an unsigned box, a canvas fitted
	/// to the box again and the focus in it. It draws and signs again, later.
	/// </summary>
	[Test]
	public async Task Redo_EmptiesAFinishedBox_AndItSignsAgain() {
		await using var context = await DesktopAsync("Australia/Sydney", "en-AU");
		var visitor = await OpenAsync(context);
		await StrokeWithMouseAsync(visitor);
		await visitor.Finish.ClickAsync();
		await Assertions.Expect(visitor.Pad).ToHaveClassAsync(new Regex("ln-form-signature-signed"));
		var first = ReadMoment(await MomentAsync(visitor));

		await visitor.Redo.ClickAsync();
		await Assertions.Expect(visitor.Pad).Not.ToHaveClassAsync(new Regex("ln-form-signature-signed"));
		await Assertions.Expect(visitor.Pad).Not.ToHaveClassAsync(new Regex("ln-form-signature-drawn"));
		await Assertions.Expect(visitor.Status).ToHaveTextAsync(NotSigned);
		await Assertions.Expect(visitor.SignedAt).ToBeHiddenAsync();
		await Assertions.Expect(visitor.Pad.Locator(".ln-form-signature-hint")).ToBeVisibleAsync();
		await Assertions.Expect(visitor.Pad).ToBeFocusedAsync();
		Assert.That(await InkAsync(visitor), Is.Zero);
		Assert.That(await MomentAsync(visitor), Is.Empty);
		Assert.That(await FileCountAsync(visitor), Is.Zero);
		Assert.That(await visitor.Finish.IsDisabledAsync(), Is.True);
		Assert.That(await visitor.Type.IsEnabledAsync(), Is.True);
		var fitted = await visitor.Canvas.EvaluateAsync<double[]>("canvas => [canvas.width, canvas.getBoundingClientRect().width * Math.min(devicePixelRatio, 2)]");
		Assert.That(fitted[0], Is.EqualTo(Math.Round(fitted[1])).Within(1));
		await CaptureAsync(visitor.Page, "signature-redo-desktop");

		// It draws and signs again, at a later moment
		await StrokeWithMouseAsync(visitor, 0.4);
		await visitor.Finish.ClickAsync();
		await Assertions.Expect(visitor.Pad).ToHaveClassAsync(new Regex("ln-form-signature-signed"));
		Assert.That(ReadMoment(await MomentAsync(visitor)), Is.GreaterThan(first));
	}

	/// <summary>A pen that presses harder draws a thicker line, as a pen on paper does.</summary>
	[Test]
	public async Task APen_PressingHarder_DrawsAThickerLine() {
		await using var context = await DesktopAsync("Australia/Sydney", "en-AU");
		var visitor = await OpenAsync(context);
		var session = await context.NewCDPSessionAsync(visitor.Page);
		await StrokeWithPenAsync(visitor, session, 0.15);
		var light = await InkAsync(visitor);
		await visitor.Redo.ClickAsync();
		await StrokeWithPenAsync(visitor, session, 1.0);
		var heavy = await InkAsync(visitor);
		Assert.That(light, Is.GreaterThan(0));
		Assert.That(heavy, Is.GreaterThan(light * 1.3));
		await CaptureAsync(visitor.Page, "signature-pen-desktop");
	}

	/// <summary>
	/// A finger draws the plain line however hard its device says it presses, since some phones say every touch presses the most.
	/// </summary>
	[Test]
	public async Task AFinger_DrawsThePlainLine_HoweverHardItPresses() {
		await using var context = await PhoneAsync();
		var visitor = await OpenAsync(context);
		await visitor.Pad.ScrollIntoViewIfNeededAsync();
		var session = await context.NewCDPSessionAsync(visitor.Page);
		await StrokeWithFingerAsync(visitor, session, 0.1);
		var light = await InkAsync(visitor);
		await visitor.Redo.TapAsync();
		await StrokeWithFingerAsync(visitor, session, 1.0);
		var hard = await InkAsync(visitor);
		Assert.That(light, Is.GreaterThan(0));
		Assert.That(hard, Is.EqualTo(light));
	}

	/// <summary>
	/// At phone width a finger draws without scrolling the page, Finish is tapped, and the moment is shown in the phone's own time and zone.
	/// </summary>
	[Test]
	public async Task AFinger_SignsAtPhoneWidth() {
		await using var context = await PhoneAsync();
		var visitor = await OpenAsync(context);
		await visitor.Pad.ScrollIntoViewIfNeededAsync();
		var box = await visitor.Canvas.BoundingBoxAsync();
		Assert.That(box.X + box.Width, Is.LessThanOrEqualTo(375));

		// A finger draws, and the page does not scroll under it
		var scrolled = await visitor.Page.EvaluateAsync<double>("() => window.scrollY");
		var session = await context.NewCDPSessionAsync(visitor.Page);
		await StrokeWithFingerAsync(visitor, session, 1.0);
		await Assertions.Expect(visitor.Status).ToHaveTextAsync(NotFinished);
		Assert.That(await InkAsync(visitor), Is.GreaterThan(0));
		Assert.That(await visitor.Page.EvaluateAsync<double>("() => window.scrollY"), Is.EqualTo(scrolled));
		await CaptureAsync(visitor.Page, "signature-drawn-phone");

		// Finish is tapped, and the moment is in New York's time
		await visitor.Finish.TapAsync();
		await Assertions.Expect(visitor.Pad).ToHaveClassAsync(new Regex("ln-form-signature-signed"));
		var moment = ReadMoment(await MomentAsync(visitor));
		await Assertions.Expect(visitor.SignedAt).ToHaveTextAsync(await ShownPatternAsync(visitor.Page, moment, "America/New_York"));
		var line = await visitor.SignedAt.BoundingBoxAsync();
		Assert.That(line.X + line.Width, Is.LessThanOrEqualTo(375));
		await CaptureAsync(visitor.Page, "signature-finished-phone");
	}

	/// <summary>
	/// From the keyboard the box, Redo and Type instead come in order, with Finish only once there is something to sign. Enter in the box
	/// opens the typed name, the name is drawn but not yet signed, an Enter that only chooses what an input method is composing does not sign
	/// it, and Enter in the name finishes it without sending the form and puts the name away. Finished, the keyboard passes from the box to
	/// Redo and on out of the box.
	/// </summary>
	[Test]
	public async Task TheKeyboard_SignsWithATypedName() {
		await using var context = await DesktopAsync("Australia/Sydney", "en-AU");
		var visitor = await OpenAsync(context);
		var page = visitor.Page;

		// The name, the box, Redo, then Type instead: Finish has nothing to sign yet
		await page.Locator("[name='Name']").FocusAsync();
		await page.Keyboard.PressAsync("Tab");
		await Assertions.Expect(visitor.Pad).ToBeFocusedAsync();
		await page.Keyboard.PressAsync("Tab");
		await Assertions.Expect(visitor.Redo).ToBeFocusedAsync();
		await page.Keyboard.PressAsync("Tab");
		await Assertions.Expect(visitor.Type).ToBeFocusedAsync();

		// Enter in the box opens the typed name, and a typed name is drawn but not yet signed
		await visitor.Pad.FocusAsync();
		await page.Keyboard.PressAsync("Enter");
		await Assertions.Expect(visitor.Typed).ToBeFocusedAsync();
		await Assertions.Expect(visitor.Type).ToHaveAttributeAsync("aria-expanded", "true");
		await page.Keyboard.TypeAsync("Katherine Johnson");
		await Assertions.Expect(visitor.Status).ToHaveTextAsync(NotFinished);
		Assert.That(await InkAsync(visitor), Is.GreaterThan(0));
		Assert.That(await MomentAsync(visitor), Is.Empty);
		await Assertions.Expect(visitor.Finish).ToBeEnabledAsync();

		// An Enter that chooses what an input method is composing does not sign
		await visitor.Typed.DispatchEventAsync("keydown", new { key = "Enter", isComposing = true, bubbles = true, cancelable = true });
		await Assertions.Expect(visitor.Status).ToHaveTextAsync(NotFinished);
		await Assertions.Expect(visitor.Typed).ToBeVisibleAsync();
		Assert.That(await MomentAsync(visitor), Is.Empty);

		// Enter in the name finishes it, without sending the form, and the focus goes back to the box
		await page.Keyboard.PressAsync("Enter");
		await Assertions.Expect(visitor.Pad).ToHaveClassAsync(new Regex("ln-form-signature-signed"));
		var moment = ReadMoment(await MomentAsync(visitor));
		await Assertions.Expect(visitor.Status).ToHaveTextAsync(new Regex("^Signed at .+ " + Regex.Escape(await ZoneNameAsync(page, moment)) + "\\.$"));
		await Assertions.Expect(visitor.Pad).ToBeFocusedAsync();
		Assert.That(await visitor.Typed.EvaluateAsync<bool>("input => input.readOnly"), Is.True);
		await Assertions.Expect(visitor.Typed).ToBeHiddenAsync();
		await Assertions.Expect(visitor.Type).ToHaveAttributeAsync("aria-expanded", "false");
		Assert.That(visitor.Sent(), Is.Empty);
		await CaptureAsync(page, "signature-typed-finished-desktop");

		// Finished, the keyboard goes from the box to Redo and on to the button that sends the form
		await page.Keyboard.PressAsync("Tab");
		await Assertions.Expect(visitor.Redo).ToBeFocusedAsync();
		await page.Keyboard.PressAsync("Tab");
		await Assertions.Expect(visitor.Submit).ToBeFocusedAsync();

		// Sent from the keyboard, it posts the drawing of the name with the moment
		await page.Keyboard.PressAsync("Enter");
		await Assertions.Expect(page.Locator("[data-ln-form-submitted]")).ToBeVisibleAsync();
		Assert.That(ReadMoment((string)ReadPayload(visitor.Sent().Single())["values"]["Signature"]), Is.EqualTo(moment));
	}

	/// <summary>
	/// Two boxes on a page are signed apart, each with its own drawing, moment and words, and a screen reader tells their buttons apart by
	/// the label of their field. Both left unfinished, the banner names each. The form posts both, each with its own moment.
	/// </summary>
	[Test]
	public async Task TwoBoxes_AreSignedApart_AndToldApart() {
		await using var context = await DesktopAsync("Australia/Sydney", "en-AU");
		var customer = await OpenAsync(context, TwoBoxes);
		var technician = VisitorOf(customer.Page, "Technician", customer.Posts);

		// Each box's buttons and typed name are heard with their own field's label
		foreach (var (visitor, label) in new[] { (customer, "Customer signature"), (technician, "Technician signature") })
			foreach (var control in new[] { visitor.Redo, visitor.Finish, visitor.Type })
				await Assertions.Expect(control).ToHaveAccessibleDescriptionAsync(new Regex("^" + label));

		// Both drawn and left unfinished, the banner names each box, and each box says only what to do
		await StrokeWithMouseAsync(customer);
		await StrokeWithMouseAsync(technician);
		await customer.Submit.ClickAsync();
		await Assertions.Expect(customer.Page.Locator("[data-ln-form-summary] .ln-form-summary-list li"))
			.ToHaveTextAsync(new[] { "Customer signature: " + PressFinish, "Technician signature: " + PressFinish });
		await Assertions.Expect(customer.Message).ToHaveTextAsync(PressFinish);
		await Assertions.Expect(technician.Message).ToHaveTextAsync(PressFinish);
		await Assertions.Expect(customer.Pad).ToBeFocusedAsync();
		await CaptureAsync(customer.Page, "signature-two-unfinished-desktop");
		Assert.That(customer.Sent(), Is.Empty);
		await technician.Redo.ClickAsync();
		await customer.Redo.ClickAsync();

		// Signing one box leaves the other as it was
		await StrokeWithMouseAsync(customer);
		await customer.Finish.ClickAsync();
		await Assertions.Expect(customer.Pad).ToHaveClassAsync(new Regex("ln-form-signature-signed"));
		await Assertions.Expect(technician.Status).ToHaveTextAsync(NotSigned);
		await Assertions.Expect(technician.SignedAt).ToBeHiddenAsync();
		Assert.That(await InkAsync(technician), Is.Zero);
		Assert.That((await MomentAsync(technician), await FileCountAsync(technician)), Is.EqualTo((string.Empty, 0)));
		Assert.That(await technician.Finish.IsDisabledAsync(), Is.True);
		var signedFirst = ReadMoment(await MomentAsync(customer));

		// The other box signs on its own, and Redo there leaves the first as it was signed
		await StrokeWithMouseAsync(technician, 0.4);
		await technician.Finish.ClickAsync();
		await Assertions.Expect(technician.Pad).ToHaveClassAsync(new Regex("ln-form-signature-signed"));
		await technician.Redo.ClickAsync();
		await Assertions.Expect(technician.Status).ToHaveTextAsync(NotSigned);
		await Assertions.Expect(customer.Pad).ToHaveClassAsync(new Regex("ln-form-signature-signed"));
		Assert.That(ReadMoment(await MomentAsync(customer)), Is.EqualTo(signedFirst));
		await StrokeWithMouseAsync(technician, 0.5);
		await technician.Finish.ClickAsync();
		var signedSecond = ReadMoment(await MomentAsync(technician));
		Assert.That(signedSecond, Is.GreaterThan(signedFirst));
		await CaptureAsync(customer.Page, "signature-two-boxes-desktop");

		// Both are posted, each with its own moment
		await customer.Submit.ClickAsync();
		await Assertions.Expect(customer.Page.Locator("[data-ln-form-submitted]")).ToBeVisibleAsync();
		var values = ReadPayload(customer.Sent().Single())["values"];
		Assert.That((ReadMoment((string)values["Signature"]), ReadMoment((string)values["Technician"])), Is.EqualTo((signedFirst, signedSecond)));
	}

	/// <summary>A finished drawing stays as it was signed when the box changes size: the file and the moment are kept.</summary>
	[Test]
	public async Task AFinishedSignature_IsKept_WhenTheBoxIsResized() {
		await using var context = await DesktopAsync("Australia/Sydney", "en-AU");
		var visitor = await OpenAsync(context);
		await StrokeWithMouseAsync(visitor);
		await visitor.Finish.ClickAsync();
		await Assertions.Expect(visitor.Pad).ToHaveClassAsync(new Regex("ln-form-signature-signed"));
		var signed = (await MomentAsync(visitor), await FileSizeAsync(visitor));
		await visitor.Page.SetViewportSizeAsync(420, 800);
		await visitor.Page.WaitForFunctionAsync("() => document.querySelector('[data-ln-form-pad]').clientWidth < 400");
		Assert.That((await MomentAsync(visitor), await FileSizeAsync(visitor)), Is.EqualTo(signed));
		Assert.That(await InkAsync(visitor), Is.GreaterThan(0));
	}

	// A run parameter, or the environment variable in its place, or null.
	private static string Setting(string parameter, string variable) {
		var value = TestContext.Parameters.Get(parameter, string.Empty);
		if (string.IsNullOrWhiteSpace(value))
			value = Environment.GetEnvironmentVariable(variable);
		return string.IsNullOrWhiteSpace(value) ? null : value;
	}

	// A desktop window in a time zone and language.
	private Task<IBrowserContext> DesktopAsync(string zone, string locale)
		=> _browser.NewContextAsync(new BrowserNewContextOptions { ViewportSize = new ViewportSize { Width = 1280, Height = 800 }, TimezoneId = zone, Locale = locale });

	// A phone in New York.
	private Task<IBrowserContext> PhoneAsync()
		=> _browser.NewContextAsync(new BrowserNewContextOptions {
			ViewportSize = new ViewportSize { Width = 375, Height = 812 }, DeviceScaleFactor = 2, HasTouch = true, IsMobile = true,
			TimezoneId = "America/New_York", Locale = "en-US"
		});

	// Opens a rendered form, served from the renderer's output, catches what it posts, and gives its box of the field Signature.
	private async Task<Visitor> OpenAsync(IBrowserContext context, string json = OneBox) {
		var rendered = new HtmlRenderer().Render(FormTestData.CreatePage(await FormTestData.BuildAsync(json)), new RenderOptions { Themes = ["default"], AssetBaseUrl = "assets" });
		var posts = new List<byte[]>();
		await context.RouteAsync("**/*", async route => {
			var address = new Uri(route.Request.Url);
			if (address.Host == "renderer.test") {
				var path = address.AbsolutePath.TrimStart('/');
				var asset = rendered.Assets.FirstOrDefault(item => path == "assets/" + item.RelativePath.TrimStart('/'));
				if (path == "form.html")
					await route.FulfillAsync(new RouteFulfillOptions { Status = 200, ContentType = "text/html; charset=utf-8", Body = rendered.Html });
				else if (asset != null)
					await route.FulfillAsync(new RouteFulfillOptions { Status = 200, ContentType = asset.ContentType, BodyBytes = asset.Content.ToArray() });
				else
					await route.FulfillAsync(new RouteFulfillOptions { Status = 404 });
			} else if (address.Host == "forms.example.test") {
				lock (posts)
					posts.Add(route.Request.PostDataBuffer ?? []);
				await route.FulfillAsync(new RouteFulfillOptions {
					Status = 200, ContentType = "application/json", Headers = new Dictionary<string, string> { ["Access-Control-Allow-Origin"] = "*" },
					Body = "{\"accepted\":true,\"message\":\"Thank you\"}"
				});
			} else
				await route.ContinueAsync();
		});
		var page = await context.NewPageAsync();
		page.PageError += (_, error) => _errors.Add(error);
		await page.GotoAsync(Site + "form.html");
		await Assertions.Expect(page.Locator("[data-ln-form-pad] canvas").First).ToBeVisibleAsync();
		await page.WaitForFunctionAsync("() => window.Sphere10Signatures !== undefined");
		return VisitorOf(page, "Signature", posts);
	}

	// The parts of the box of a field.
	private static Visitor VisitorOf(IPage page, string id, List<byte[]> posts) {
		var field = page.Locator($"[data-ln-form-field='{id}']");
		var pad = field.Locator("[data-ln-form-pad]");
		return new Visitor(page, pad, pad.Locator("canvas"), pad.Locator("[data-ln-form-pad-status]"), field.Locator("[data-ln-form-pad-signed]"),
			field.GetByRole(AriaRole.Button, new() { Name = "Redo", Exact = true }), field.GetByRole(AriaRole.Button, new() { Name = "Finish", Exact = true }),
			field.GetByRole(AriaRole.Button, new() { Name = "Type instead", Exact = true }), field.Locator("[data-ln-form-pad-typed]"),
			field.Locator("[data-ln-form-message]"), page.Locator("button[type=submit]"), posts);
	}

	// Draws a stroke across the box with the mouse, at a height.
	private static async Task StrokeWithMouseAsync(Visitor visitor, double height = 0.6) {
		await visitor.Canvas.ScrollIntoViewIfNeededAsync();
		var box = await visitor.Canvas.BoundingBoxAsync();
		await visitor.Page.Mouse.MoveAsync((float)(box.X + box.Width * 0.1), (float)(box.Y + box.Height * height));
		await visitor.Page.Mouse.DownAsync();
		for (var step = 1; step <= 10; step++)
			await visitor.Page.Mouse.MoveAsync((float)(box.X + box.Width * (0.1 + step * 0.08)), (float)(box.Y + box.Height * (height - step % 3 * 0.12)));
		await visitor.Page.Mouse.UpAsync();
	}

	// Draws the same stroke with a pen that presses with a force, from 0 to 1.
	private static async Task StrokeWithPenAsync(Visitor visitor, ICDPSession session, double force) {
		var box = await visitor.Canvas.BoundingBoxAsync();
		Task Send(string type, int step, int buttons) => session.SendAsync("Input.dispatchMouseEvent", new Dictionary<string, object> {
			["type"] = type, ["x"] = box.X + box.Width * (0.1 + step * 0.08), ["y"] = box.Y + box.Height * (0.6 - step % 3 * 0.12),
			["button"] = "left", ["buttons"] = buttons, ["clickCount"] = 1, ["pointerType"] = "pen", ["force"] = force
		});
		await Send("mousePressed", 0, 1);
		for (var step = 1; step <= 10; step++)
			await Send("mouseMoved", step, 1);
		await Send("mouseReleased", 10, 0);
	}

	// Draws a stroke with a finger whose device says it presses with a force, from 0 to 1.
	private static async Task StrokeWithFingerAsync(Visitor visitor, ICDPSession session, double force) {
		var box = await visitor.Canvas.BoundingBoxAsync();
		var points = Enumerable.Range(0, 12).Select(step => (X: box.X + box.Width * (0.1 + step * 0.07), Y: box.Y + box.Height * (0.3 + step % 4 * 0.12))).ToArray();
		Dictionary<string, object> Touch((double X, double Y) point) => new() { ["x"] = point.X, ["y"] = point.Y, ["radiusX"] = 2, ["radiusY"] = 2, ["force"] = force, ["id"] = 1 };
		await session.SendAsync("Input.dispatchTouchEvent", new Dictionary<string, object> { ["type"] = "touchStart", ["touchPoints"] = new[] { Touch(points[0]) } });
		foreach (var point in points.Skip(1))
			await session.SendAsync("Input.dispatchTouchEvent", new Dictionary<string, object> { ["type"] = "touchMove", ["touchPoints"] = new[] { Touch(point) } });
		await session.SendAsync("Input.dispatchTouchEvent", new Dictionary<string, object> { ["type"] = "touchEnd", ["touchPoints"] = Array.Empty<object>() });
	}

	private static Task<int> InkAsync(Visitor visitor) => visitor.Canvas.EvaluateAsync<int>(InkScript);

	private static Task<string> MomentAsync(Visitor visitor) => visitor.Pad.Locator("[data-ln-form-pad-moment]").InputValueAsync();

	private static Task<int> FileCountAsync(Visitor visitor) => visitor.Pad.Locator("[data-ln-form-pad-file]").EvaluateAsync<int>("input => input.files.length");

	private static Task<int> FileSizeAsync(Visitor visitor) => visitor.Pad.Locator("[data-ln-form-pad-file]").EvaluateAsync<int>("input => input.files.length === 1 ? input.files[0].size : -1");

	// Reads a posted moment, which must be ISO 8601 universal time with milliseconds.
	private static DateTime ReadMoment(string text) {
		Assert.That(text, Does.Match("^\\d{4}-\\d{2}-\\d{2}T\\d{2}:\\d{2}:\\d{2}\\.\\d{3}Z$"));
		return DateTime.Parse(text, null, System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal);
	}

	// The short name of the page's zone at a moment, as the browser gives it in the page's language, such as AEDT in a Sydney summer.
	private static Task<string> ZoneNameAsync(IPage page, DateTime moment)
		=> page.EvaluateAsync<string>("at => new Intl.DateTimeFormat(undefined, { timeZoneName: 'short' }).formatToParts(new Date(at)).find(part => part.type === 'timeZoneName').value",
			new DateTimeOffset(moment).ToUnixTimeMilliseconds());

	// The line under a finished box for a moment in a zone: "Signed at", the day and the year, the hour, minute and second as a twelve-hour clock
	// with two digits shows them, which is how both test languages show them, and the zone's name at that moment.
	private static async Task<Regex> ShownPatternAsync(IPage page, DateTime moment, string zone) {
		var local = TimeZoneInfo.ConvertTimeFromUtc(moment, TimeZoneInfo.FindSystemTimeZoneById(zone));
		var shown = $"{(local.Hour % 12 == 0 ? 12 : local.Hour % 12):00}:{local:mm:ss}";
		return new Regex("^Signed at .*\\b" + local.Day + "\\b.*" + local.Year + ".*" + Regex.Escape(shown) + ".* " + Regex.Escape(await ZoneNameAsync(page, moment)) + "$");
	}

	// The payload of a post: the whole of a JSON post, which a form without a file sends, or the payload part of a multipart post.
	private static JsonNode ReadPayload(byte[] post) {
		var text = Encoding.UTF8.GetString(post);
		if (text.StartsWith('{'))
			return JsonNode.Parse(text);
		var match = Regex.Match(text, "name=\"payload\"\\r\\n(?:[^\\r\\n]+\\r\\n)*\\r\\n(?<json>.*?)\\r\\n--", RegexOptions.Singleline);
		Assert.That(match.Success, Is.True);
		return JsonNode.Parse(match.Groups["json"].Value);
	}

	// Keeps a picture of the page when the run asked for pictures.
	private static async Task CaptureAsync(IPage page, string name) {
		var folder = Setting("ScreenshotDirectory", "SPHERE10_BROWSER_SHOTS");
		if (folder == null)
			return;
		Directory.CreateDirectory(folder);
		await page.ScreenshotAsync(new PageScreenshotOptions { Path = Path.Combine(folder, name + ".png"), FullPage = true });
	}

	// The page and the parts of its signature box, with the posts the page made, which the browser's routing adds to under their lock.
	private sealed record Visitor(IPage Page, ILocator Pad, ILocator Canvas, ILocator Status, ILocator SignedAt, ILocator Redo, ILocator Finish, ILocator Type,
		ILocator Typed, ILocator Message, ILocator Submit, List<byte[]> Posts) {

		// The posts so far.
		public byte[][] Sent() {
			lock (Posts)
				return [.. Posts];
		}
	}
}
