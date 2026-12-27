// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using NUnit.Framework;
using Sphere10.Framework.Web.VisualRenderer;

namespace Sphere10.Framework.Windows.Forms.VisualRenderer.Tests;

/// <summary>
/// The view in a window off the desktop: what it shows through the real browser engine, what it refuses, what it says when the engine
/// cannot start and how it ends. The tests that need the engine are ignored on a machine without the Microsoft Edge WebView2 Runtime.
/// </summary>
[TestFixture, NonParallelizable, Apartment(ApartmentState.STA)]
public class VisualRendererViewTests {
	private static readonly byte[] OnePixelPng = Convert.FromBase64String(
		"iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNkYPhfDwAChwGA60e6kgAAAABJRU5ErkJggg=="
	);

	/// <summary>The availability check agrees with itself: a version comes with a yes, and none with a no.</summary>
	[Test]
	public void TheAvailabilityCheckReturnsAVersionWhenTheRuntimeIsInstalled() {
		// The check starts nothing, so it needs no message loop
		var installed = VisualRendererView.TryGetEngineVersion(out var version);
		Assert.That(string.IsNullOrEmpty(version), Is.EqualTo(!installed));
	}

	/// <summary>A page of the renderer is shown with its theme files from memory, and the awaited call returns once it has loaded.</summary>
	[Test]
	public void ShowsARenderedPageAndCompletesWhenItHasLoaded() => VisualRendererTestHost.RunWithEngine(async owner => {
		// A page with a title and a paragraph, drawn with the themes that ship with the renderer
		using var view = CreateView<VisualRendererView>(owner);
		var page = (PageBase)VisualMarkup.Read("""<Page title="Run Sheet"><Paragraph>Loaded from memory</Paragraph></Page>""").Root;
		await view.ShowAsync(page, null, VisualRendererTestHost.CreateThemes());

		// The engine has the page and has applied every stylesheet of the theme, each of which came from the document's assets
		Assert.That(view.EngineState, Is.EqualTo(VisualRendererEngineState.Ready));
		Assert.That(view.Document.Assets, Is.Not.Empty);
		Assert.That(await view.ExecuteScriptAsync("document.title"), Does.Contain("Run Sheet"));
		Assert.That(await view.ExecuteScriptAsync("document.body.innerText"), Does.Contain("Loaded from memory"));
		Assert.That(await view.ExecuteScriptAsync("location.href"), Is.EqualTo($"\"{VisualRendererDocument.Url}\""));
		Assert.That(
			await view.ExecuteScriptAsync("Array.from(document.querySelectorAll('link[rel=stylesheet]')).every(link => link.sheet !== null)"),
			Is.EqualTo("true")
		);
		Assert.That(
			await view.ExecuteScriptAsync("Array.from(document.querySelectorAll('link[rel=stylesheet]')).some(link => link.sheet.cssRules.length > 100)"),
			Is.EqualTo("true")
		);
	});

	/// <summary>An asset of the document and a file of the host's provider are served to the page, and a file neither has is not found.</summary>
	[Test]
	public void ServesAssetsAndTheProvidersFilesFromMemory() => VisualRendererTestHost.RunWithEngine(async owner => {
		// The page refers to a stylesheet among its assets, to a picture the host has and to one nobody has
		using var view = CreateView<VisualRendererView>(owner);
		var resources = new RecordingResources { ["images/dot one.png"] = OnePixelPng };
		var html = """
			<!DOCTYPE html><html><head><title>Assets</title><link rel="stylesheet" href="assets/site.css"></head>
			<body><img id="dot" src="images/dot%20one.png"><img id="missing" src="images/missing.png"></body></html>
			""";
		var stylesheet = new RenderAsset("assets/site.css", "text/css", Encoding.UTF8.GetBytes("body { color: rgb(1, 2, 3); }"));
		await view.ShowAsync(new VisualRendererDocument(html, [stylesheet], resources));

		// The stylesheet applies, the picture has its one pixel and the other picture is broken
		Assert.That(await view.ExecuteScriptAsync("getComputedStyle(document.body).color"), Is.EqualTo("\"rgb(1, 2, 3)\""));
		Assert.That(await view.ExecuteScriptAsync("document.getElementById('dot').naturalWidth"), Is.EqualTo("1"));
		Assert.That(await view.ExecuteScriptAsync("document.getElementById('missing').naturalWidth"), Is.EqualTo("0"));
		Assert.That(resources.Asked, Is.SupersetOf(new[] { "images/dot one.png", "images/missing.png" }));
		Assert.That(resources.Asked, Has.None.EqualTo("assets/site.css"));
	});

	/// <summary>A provider that throws answers as a server that fails, and the view goes on working.</summary>
	[Test]
	public void AProviderThatFailsBreaksItsFileOnly() => VisualRendererTestHost.RunWithEngine(async owner => {
		// The page loads although its picture cannot be read
		using var view = CreateView<VisualRendererView>(owner);
		await view.ShowHtmlAsync(
			"""<!DOCTYPE html><html><head><title>Survives</title></head><body><img id="picture" src="picture.png"></body></html>""",
			new FailingResources()
		);
		Assert.That(await view.ExecuteScriptAsync("document.title"), Is.EqualTo("\"Survives\""));
		Assert.That(await view.ExecuteScriptAsync("document.getElementById('picture').naturalWidth"), Is.EqualTo("0"));
	});

	/// <summary>A second document takes the place of the first, also when it is shown while the first still loads.</summary>
	[Test]
	public void ALaterDocumentReplacesAnEarlierOne() => VisualRendererTestHost.RunWithEngine(async owner => {
		// Two documents are shown without waiting for the first
		using var view = CreateView<VisualRendererView>(owner);
		var second = new VisualRendererDocument("<!DOCTYPE html><html><head><title>Second</title></head><body>two</body></html>");
		var showingFirst = view.ShowHtmlAsync("<!DOCTYPE html><html><head><title>First</title></head><body>one</body></html>");
		var showingSecond = view.ShowAsync(second);
		await Task.WhenAll(showingFirst, showingSecond);
		Assert.That(await view.ExecuteScriptAsync("document.title"), Is.EqualTo("\"Second\""));
		Assert.That(view.Document, Is.SameAs(second));

		// A third document is shown after the second has loaded
		await view.ShowHtmlAsync("<!DOCTYPE html><html><head><title>Third</title></head><body>three</body></html>");
		Assert.That(await view.ExecuteScriptAsync("document.title"), Is.EqualTo("\"Third\""));
	});

	/// <summary>A file of a later document is asked for again, although an earlier document had another file at the same address.</summary>
	[Test]
	public void AFileOfALaterDocumentReplacesTheFileOfAnEarlierOneAtItsAddress() => VisualRendererTestHost.RunWithEngine(async owner => {
		// Two documents with the same page, whose stylesheets share an address and differ in content
		const string html = """<!DOCTYPE html><html><head><title>Styled</title><link rel="stylesheet" href="assets/site.css"></head><body>text</body></html>""";
		using var view = CreateView<VisualRendererView>(owner);
		await view.ShowAsync(new VisualRendererDocument(html, [new RenderAsset("assets/site.css", "text/css", Encoding.UTF8.GetBytes("body { color: rgb(1, 2, 3); }"))]));
		Assert.That(await view.ExecuteScriptAsync("getComputedStyle(document.body).color"), Is.EqualTo("\"rgb(1, 2, 3)\""));
		await view.ShowAsync(new VisualRendererDocument(html, [new RenderAsset("assets/site.css", "text/css", Encoding.UTF8.GetBytes("body { color: rgb(4, 5, 6); }"))]));
		Assert.That(await view.ExecuteScriptAsync("getComputedStyle(document.body).color"), Is.EqualTo("\"rgb(4, 5, 6)\""));
	});

	/// <summary>
	/// A script of the page cannot leave the document: not to the web, not by posting a form, not to another address of the document's
	/// origin and not into a new window. Nothing is handed to the default browser, because no user followed a link.
	/// </summary>
	[TestCase("location.href = 'https://elsewhere.invalid/page'")]
	[TestCase("document.forms[0].submit()")]
	[TestCase("location.href = 'other.html'")]
	[TestCase("window.open('https://elsewhere.invalid/page')")]
	[TestCase("document.getElementById('link').click()")]
	public void AScriptOfThePageCannotLeaveTheDocument(string script) => VisualRendererTestHost.RunWithEngine(async owner => {
		// The page tries to go elsewhere once it has loaded, and is given the time a navigation would need to replace it
		using var view = CreateView<RecordingView>(owner);
		await view.ShowHtmlAsync($$"""
			<!DOCTYPE html><html><head><title>Stays</title></head><body>
			<form method="post" action="https://elsewhere.invalid/submit"><input name="answer" value="42"></form>
			<a id="link" href="https://elsewhere.invalid/page">elsewhere</a>
			<script>setTimeout(() => { window.attempted = true; {{script}}; }, 50);</script>
			</body></html>
			""");
		await Task.Delay(700);

		// A navigation that was let through would have replaced the page, here with the engine's error page for an address that does not exist
		Assert.That(await view.ExecuteScriptAsync("window.attempted === true"), Is.EqualTo("true"));
		Assert.That(await view.ExecuteScriptAsync("document.title"), Is.EqualTo("\"Stays\""));
		Assert.That(await view.ExecuteScriptAsync("location.href"), Is.EqualTo($"\"{VisualRendererDocument.Url}\""));
		Assert.That(view.Opened, Is.Empty);
	});

	/// <summary>
	/// A web address the user follows out of the document is handed to the default browser, unless the host turned that off, and the
	/// view stays where it is. A script the host runs counts as the user to the engine, which is how the test follows the link.
	/// </summary>
	[TestCase(true)]
	[TestCase(false)]
	public void AFollowedWebLinkIsHandedToTheDefaultBrowser(bool open) => VisualRendererTestHost.RunWithEngine(async owner => {
		// The link is followed in the page, and a form that posts to the web is sent
		using var view = CreateView<RecordingView>(owner);
		view.OpenExternalLinks = open;
		await view.ShowHtmlAsync("""
			<!DOCTYPE html><html><head><title>Stays</title></head><body>
			<form method="post" action="https://elsewhere.invalid/submit"><input name="answer" value="42"></form>
			<a id="link" href="https://elsewhere.invalid/page?x=1">elsewhere</a>
			</body></html>
			""");
		await view.ExecuteScriptAsync("document.getElementById('link').click()");
		await Task.Delay(500);
		await view.ExecuteScriptAsync("document.forms[0].submit()");
		await Task.Delay(500);

		// The link went to the default browser once, the form went nowhere and the view shows its document
		Assert.That(view.Opened.Select(address => address.AbsoluteUri), open ? Is.EqualTo(new[] { "https://elsewhere.invalid/page?x=1" }) : Is.Empty);
		Assert.That(await view.ExecuteScriptAsync("document.title"), Is.EqualTo("\"Stays\""));
	});

	/// <summary>
	/// A form that posts to the web is never handed to the default browser, also when the host allows resources from outside, so that the
	/// page's policy lets the form be sent. The other program would get the address without what the user entered.
	/// </summary>
	[Test]
	public void APostedFormIsNotHandedToTheDefaultBrowser() => VisualRendererTestHost.RunWithEngine(async owner => {
		// The host sends the form, which counts as the user to the engine
		using var view = CreateView<RecordingView>(owner);
		view.AllowExternalResources = true;
		await view.ShowHtmlAsync("""
			<!DOCTYPE html><html><head><title>Stays</title></head><body>
			<form method="post" action="https://elsewhere.invalid/submit"><input name="answer" value="42"><button id="send">Send</button></form>
			</body></html>
			""");
		await view.ExecuteScriptAsync("document.getElementById('send').click()");
		await Task.Delay(500);

		// The form went nowhere and the view shows its document
		Assert.That(view.Opened, Is.Empty);
		Assert.That(await view.ExecuteScriptAsync("document.title"), Is.EqualTo("\"Stays\""));
	});

	/// <summary>
	/// A picture at another address is refused by default, so that nothing leaves the machine, and is loaded once the host allows
	/// external resources. The other address is a listener of this test on the loopback interface.
	/// </summary>
	[TestCase(false)]
	[TestCase(true)]
	public void ResourcesOutsideTheDocumentAreLoadedOnlyWhenTheHostAllowsIt(bool allow) => VisualRendererTestHost.RunWithEngine(async owner => {
		// A web server of the test that serves one picture and records what it was asked for
		var probe = new TcpListener(IPAddress.Loopback, 0);
		probe.Start();
		var port = ((IPEndPoint)probe.LocalEndpoint).Port;
		probe.Stop();
		using var server = new HttpListener();
		server.Prefixes.Add($"http://127.0.0.1:{port}/");
		server.Start();
		var asked = new SynchronizedList<string>();
		var serving = Task.Run(async () => {
			while (true) {
				var context = await server.GetContextAsync();
				asked.Add(context.Request.Url.AbsolutePath);
				context.Response.ContentType = "image/png";
				context.Response.Close(OnePixelPng, false);
			}
		});

		// The page asks for the picture and notes how the request ended
		using var view = CreateView<VisualRendererView>(owner);
		view.AllowExternalResources = allow;
		await view.ShowHtmlAsync($$"""
			<!DOCTYPE html><html><head><title>Outside</title></head><body><script>
			document.addEventListener('securitypolicyviolation', () => window.violation = true);
			var picture = new Image();
			picture.onload = () => window.outcome = 'loaded';
			picture.onerror = () => window.outcome = 'refused';
			picture.src = 'http://127.0.0.1:{{port}}/dot.png';
			</script></body></html>
			""");
		var outcome = "null";
		for (var attempt = 0; attempt < 500 && outcome == "null"; attempt++) {
			await Task.Delay(20);
			outcome = await view.ExecuteScriptAsync("window.outcome || null");
		}

		// The server was reached only when the host allowed it
		server.Stop();
		_ = await Tools.Exceptions.ExecuteCapturingExceptionAsync<Exception>(() => serving);
		Assert.That(outcome, Is.EqualTo(allow ? "\"loaded\"" : "\"refused\""));
		Assert.That(await view.ExecuteScriptAsync("window.violation === true"), Is.EqualTo(allow ? "false" : "true"), "The page is told of the policy");
		string[] requests;
		using (asked.EnterReadScope())
			requests = asked.ToArray();
		Assert.That(requests, allow ? Is.EqualTo(new[] { "/dot.png" }) : Is.Empty);
	});

	/// <summary>A picture of the shown document holds what the engine drew, for the part in view and for the whole page.</summary>
	[Test]
	public void CapturesTheVisiblePartAndTheWholePage() => VisualRendererTestHost.RunWithEngine(async owner => {
		// A page of one colour that is three thousand pixels tall
		using var view = CreateView<VisualRendererView>(owner);
		await view.ShowHtmlAsync(
			"""<!DOCTYPE html><html><head><title>Blue</title></head><body style="margin:0;background:rgb(10,100,200)"><div style="height:3000px"></div></body></html>"""
		);
		using var visible = await view.CaptureAsync();
		using var whole = await view.CaptureAsync(true);
		visible.Save(Path.Combine(VisualRendererTestHost.OutputFolder, "view-visible.png"), ImageFormat.Png);
		whole.Save(Path.Combine(VisualRendererTestHost.OutputFolder, "view-whole.png"), ImageFormat.Png);

		// Both pictures show the page's colour, and the whole page is taller than the part in view
		Assert.That(visible.Width, Is.GreaterThan(100));
		Assert.That(visible.Height, Is.GreaterThan(100));
		Assert.That(visible.GetPixel(visible.Width / 2, visible.Height / 2).ToArgb(), Is.EqualTo(System.Drawing.Color.FromArgb(10, 100, 200).ToArgb()));
		Assert.That(whole.Height, Is.GreaterThan(visible.Height));
		Assert.That(whole.Height, Is.GreaterThanOrEqualTo(3000));
		Assert.That(whole.GetPixel(whole.Width / 2, whole.Height - 10).ToArgb(), Is.EqualTo(System.Drawing.Color.FromArgb(10, 100, 200).ToArgb()));
	});

	/// <summary>The shown document is written to a PDF file, upright or on its side.</summary>
	[TestCase(false)]
	[TestCase(true)]
	public void SavesTheDocumentAsAPdfFile(bool landscape) => VisualRendererTestHost.RunWithEngine(async owner => {
		// The engine prints the page into the file
		using var view = CreateView<VisualRendererView>(owner);
		var path = Path.Combine(VisualRendererTestHost.OutputFolder, landscape ? "view-landscape.pdf" : "view-portrait.pdf");
		await view.ShowHtmlAsync("<!DOCTYPE html><html><head><title>Printed</title></head><body><h1>Printed page</h1></body></html>");
		await view.SavePdfAsync(path, landscape);

		// The file is a PDF whose page lies as asked
		var bytes = System.IO.File.ReadAllBytes(path);
		var text = Encoding.Latin1.GetString(bytes);
		Assert.That(text, Does.StartWith("%PDF"));
		var box = Regex.Match(text, @"/MediaBox\s*\[\s*0\s+0\s+(?<width>[\d.]+)\s+(?<height>[\d.]+)\s*\]");
		Assert.That(box.Success, Is.True, "The file names the size of its page.");
		Assert.That(double.Parse(box.Groups["width"].Value) > double.Parse(box.Groups["height"].Value), Is.EqualTo(landscape));
	});

	/// <summary>A file that cannot be written fails with a message for the user.</summary>
	[Test]
	public void APdfThatCannotBeWrittenFailsWithAPresentableMessage() => VisualRendererTestHost.RunWithEngine(async owner => {
		// The folder of the file does not exist
		using var view = CreateView<VisualRendererView>(owner);
		var path = Path.Combine(VisualRendererTestHost.OutputFolder, "no such folder", "page.pdf");
		await view.ShowHtmlAsync("<!DOCTYPE html><html><head><title>Printed</title></head><body>page</body></html>");
		await Assert.ThatAsync(() => view.SavePdfAsync(path), Throws.TypeOf<VisualRendererEngineException>().With.Message.Contains("could not be saved"));
	});

	/// <summary>The magnification the host sets is the engine's, and the view tells its observers.</summary>
	[Test]
	public void TheHostSetsTheMagnification() => VisualRendererTestHost.RunWithEngine(async owner => {
		// The engine applies the factor and reports it back
		using var view = CreateView<VisualRendererView>(owner);
		var changes = 0;
		view.ZoomFactorChanged += () => changes++;
		await view.ShowHtmlAsync("<!DOCTYPE html><html><head><title>Zoom</title></head><body>page</body></html>");
		view.ZoomFactor = 1.5;
		await VisualRendererTestHost.WaitUntilAsync(() => changes > 0, "the view reported the new magnification");
		Assert.That(view.ZoomFactor, Is.EqualTo(1.5).Within(0.001));
	});

	/// <summary>Printing, saving, capturing and scripting need a shown document, and say so without starting the engine.</summary>
	[Test]
	public void AnOperationWithoutADocumentIsRefused() => VisualRendererTestHost.Run(async owner => {
		// Nothing was shown
		using var view = CreateView<VisualRendererView>(owner);
		var path = Path.Combine(VisualRendererTestHost.OutputFolder, "never.pdf");
		await Assert.ThatAsync(() => view.PrintAsync(), Throws.InvalidOperationException);
		await Assert.ThatAsync(() => view.SavePdfAsync(path), Throws.InvalidOperationException);
		await Assert.ThatAsync(() => view.CaptureAsync(), Throws.InvalidOperationException);
		await Assert.ThatAsync(() => view.ExecuteScriptAsync("1"), Throws.InvalidOperationException);
		Assert.That(view.EngineState, Is.EqualTo(VisualRendererEngineState.NotStarted));
		Assert.That(System.IO.File.Exists(path), Is.False);
	});

	/// <summary>
	/// An engine that cannot start is shown in place of the page, in words for the user, and every awaited call fails with those words.
	/// Here the data folder names no full path, as the default folder does while no framework is started to resolve its tokens.
	/// </summary>
	[TestCase(@"relative\folder")]
	[TestCase(VisualRendererView.DefaultUserDataFolder)]
	public void AnEngineThatCannotStartIsShownInPlaceOfThePage(string folder) => VisualRendererTestHost.Run(async owner => {
		// The first document starts the engine, which fails before anything is created
		using var view = CreateView<VisualRendererView>(owner);
		view.UserDataFolder = folder;
		var states = new List<VisualRendererEngineState>();
		view.EngineStateChanged += () => states.Add(view.EngineState);
		await Assert.ThatAsync(() => view.ShowHtmlAsync("<p>never shown</p>"), Throws.TypeOf<VisualRendererEngineException>().With.Message.Contains("data folder"));

		// The view says what is missing where the page would be
		var label = view.Controls.OfType<Label>().Single();
		Assert.That(view.EngineState, Is.EqualTo(VisualRendererEngineState.Unavailable));
		Assert.That(view.EngineProblem, Does.Contain(folder));
		Assert.That(label.Visible, Is.True);
		Assert.That(label.Text, Is.EqualTo(view.EngineProblem));
		Assert.That(states, Is.EqualTo(new[] { VisualRendererEngineState.Starting, VisualRendererEngineState.Unavailable }));

		// Every later call fails for the same reason, without another attempt
		await Assert.ThatAsync(() => view.StartEngineAsync(), Throws.TypeOf<VisualRendererEngineException>().With.Message.EqualTo(view.EngineProblem));
		await Assert.ThatAsync(() => view.ShowHtmlAsync("<p>again</p>"), Throws.TypeOf<VisualRendererEngineException>());
		Assert.That(states, Has.Count.EqualTo(2));
	});

	/// <summary>Disposing the view ends a call that is still awaited, and a disposed view refuses new calls.</summary>
	[Test]
	public void DisposingTheViewEndsAnAwaitedCall() => VisualRendererTestHost.RunWithEngine(async owner => {
		// The engine has only begun to start when the view goes away
		var view = CreateView<VisualRendererView>(owner);
		var showing = view.ShowHtmlAsync("<p>never shown</p>");
		Assert.That(showing.IsCompleted, Is.False);
		view.Dispose();
		await Assert.ThatAsync(() => showing, Throws.InstanceOf<OperationCanceledException>());
		await Assert.ThatAsync(() => view.ShowHtmlAsync("<p>too late</p>"), Throws.TypeOf<ObjectDisposedException>());
	});

	/// <summary>Disposing the view ends a call that waits for its document, which a running engine would otherwise never answer.</summary>
	[Test]
	public void DisposingTheViewEndsACallThatWaitsForItsDocument() => VisualRendererTestHost.RunWithEngine(async owner => {
		// The engine runs, and the document has only begun to load when the view goes away
		var view = CreateView<VisualRendererView>(owner);
		await view.StartEngineAsync();
		var showing = view.ShowHtmlAsync("<p>never shown</p>");
		Assert.That(showing.IsCompleted, Is.False);
		view.Dispose();
		await VisualRendererTestHost.WaitUntilAsync(() => showing.IsCompleted, "the call ended with the view");
		await Assert.ThatAsync(() => showing, Throws.InstanceOf<OperationCanceledException>());
	});

	/// <summary>
	/// What the page posts to an address below the document reaches the document's receiver with its bytes, files included, and the page
	/// gets the receiver's answer. A post larger than the view allows is refused before the receiver is asked.
	/// </summary>
	[Test]
	public void APostOfThePageReachesTheReceiverOfTheDocument() => VisualRendererTestHost.RunWithEngine(async owner => {
		using var view = CreateView<VisualRendererView>(owner);
		var receiver = new EchoReceiver();
		const string Page = """
			<!DOCTYPE html><html><head><title>Post</title></head><body><script>
			function navigate() {
				const form = document.createElement('form');
				form.method = 'post';
				form.action = 'index.html';
				document.body.appendChild(form);
				form.submit();
			}
			async function send(size) {
				const data = new FormData();
				data.append('payload', JSON.stringify({ values: { Name: 'Ada' } }));
				data.append('Photo', new Blob([new Uint8Array(size).fill(7)], { type: 'image/png' }), 'photo.png');
				const reply = await fetch('receive', { method: 'POST', body: data });
				window.answer = reply.status + ' ' + await reply.text();
			}
			</script></body></html>
			""";
		await view.ShowAsync(new VisualRendererDocument(Page).WithPostReceiver(receiver));

		Assert.That(await SendAsync(view, 1000), Is.EqualTo("\"200 got 1 post\""));
		Assert.That(receiver.Posts[0].RelativePath, Is.EqualTo("receive"));
		Assert.That(receiver.Posts[0].ContentType, Does.StartWith("multipart/form-data; boundary="));
		Assert.That(FormPostReader.TryRead(receiver.Posts[0], out var request), Is.True);
		Assert.That(request.Values["Name"], Is.EqualTo("Ada"));
		Assert.That((request.Files[0].FieldName, request.Files[0].FileName, request.Files[0].ContentType, request.Files[0].Length), Is.EqualTo(("Photo", "photo.png", "image/png", 1000L)));

		// A post over the limit is not read into memory and never reaches the receiver
		view.MaxPostSize = 2000;
		Assert.That(await SendAsync(view, 5000), Does.StartWith("\"413"));
		Assert.That(receiver.Posts, Has.Count.EqualTo(1));

		// A limit that lets nothing through is no limit
		Assert.That(() => view.MaxPostSize = 0, Throws.InstanceOf<ArgumentOutOfRangeException>());
		Assert.That(view.MaxPostSize, Is.EqualTo(2000));

		// A form that is posted by navigation, to the document's own address, is refused as before and never reaches the receiver
		await view.ExecuteScriptAsync("navigate(); 0");
		await Task.Delay(1500);
		Assert.That(receiver.Posts, Has.Count.EqualTo(1));
	});

	// Has the page post a file of a size, and waits for what the page was answered.
	private static async Task<string> SendAsync(VisualRendererView view, int size) {
		await view.ExecuteScriptAsync($"window.answer = null; send({size}); 0");
		var answer = "null";
		for (var attempt = 0; attempt < 200 && answer == "null"; attempt++) {
			await Task.Delay(50);
			answer = await view.ExecuteScriptAsync("window.answer");
		}
		return answer;
	}

	// A view that fills the owner window and keeps the engine's files in the folder of this test process.
	private static TView CreateView<TView>(Form owner)
		where TView : VisualRendererView, new() {
		// The view gets its window with the owner's
		var view = new TView { Dock = DockStyle.Fill, UserDataFolder = VisualRendererTestHost.UserDataFolder };
		owner.Controls.Add(view);
		return view;
	}

	#region Inner Types

	/// <summary>A receiver that keeps each post and answers with how many it has.</summary>
	private sealed class EchoReceiver : IVisualPostReceiver {
		public List<VisualRendererPost> Posts { get; } = [];

		public Task<VisualRendererResponse> ReceiveAsync(VisualRendererPost post, CancellationToken cancellationToken) {
			Posts.Add(post);
			return Task.FromResult(new VisualRendererResponse(200, "OK", "text/plain", System.Text.Encoding.UTF8.GetBytes($"got {Posts.Count} post")));
		}
	}

	/// <summary>A view that records the addresses it would hand to the default browser, and opens none.</summary>
	private sealed class RecordingView : VisualRendererView {

		/// <summary>The addresses the view was asked to open.</summary>
		public List<Uri> Opened { get; } = [];

		/// <summary>Records the address.</summary>
		protected override void OpenExternalLink(Uri address) => Opened.Add(address);
	}

	/// <summary>A provider whose every read fails, as a file that is locked or a database that is down.</summary>
	private sealed class FailingResources : IVisualResourceProvider {

		/// <inheritdoc />
		public bool TryGetResource(string relativePath, out ReadOnlyMemory<byte> content) => throw new IOException("The file cannot be read.");
	}

	#endregion
}
