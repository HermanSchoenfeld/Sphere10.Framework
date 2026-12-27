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
using System.Text;
using NUnit.Framework;
using Sphere10.Framework.Web.VisualRenderer;

namespace Sphere10.Framework.Windows.Forms.VisualRenderer.Tests;

/// <summary>What a shown document answers to the browser's requests, and which addresses the view may follow, without a browser.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class VisualRendererDocumentTests {
	private const string Html = "<!DOCTYPE html><html><head><title>Run sheet</title></head><body><p>Caf\u00e9 \u2713</p></body></html>";

	/// <summary>The document's own address answers with the page as UTF-8 HTML.</summary>
	[TestCase(VisualRendererDocument.Url)]
	[TestCase(VisualRendererDocument.BaseUrl)]
	[TestCase(VisualRendererDocument.Url + "?again=1#top")]
	public void TheDocumentAddressAnswersWithThePageAsUtf8(string url) {
		// The page is asked for as the browser asks
		var document = new VisualRendererDocument(Html);
		var response = document.GetResponse("GET", url);

		// The answer is the text that was given
		Assert.That(response.StatusCode, Is.EqualTo(200));
		Assert.That(response.IsSuccess, Is.True);
		Assert.That(response.ContentType, Is.EqualTo("text/html; charset=utf-8"));
		Assert.That(Encoding.UTF8.GetString(response.Content.Span), Is.EqualTo(Html));
	}

	/// <summary>An asset of the render result answers from memory with the content type the renderer gave it, at its escaped address.</summary>
	[Test]
	public void AnAssetAnswersFromMemoryWithItsOwnContentType() {
		// A render result with a stylesheet whose path needs escaping
		var bytes = Encoding.UTF8.GetBytes("body { color: red }");
		var result = new HtmlRenderResult(Html, [new RenderAsset("assets/0a1b/resources/my theme/site.css", "text/css; charset=utf-8", bytes)]);
		var document = new VisualRendererDocument(result);

		// The browser asks with the escaped path and a query
		var response = document.GetResponse("GET", VisualRendererDocument.BaseUrl + "assets/0a1b/resources/my%20theme/site.css?v=2");
		Assert.That(response.StatusCode, Is.EqualTo(200));
		Assert.That(response.ContentType, Is.EqualTo("text/css; charset=utf-8"));
		Assert.That(response.Content.ToArray(), Is.EqualTo(bytes));
	}

	/// <summary>
	/// A document answers a post only when it was given a receiver, which gets the path, the content type and the bytes, and whose answer
	/// is the document's. Everything else is answered as before.
	/// </summary>
	[Test]
	public async System.Threading.Tasks.Task APostGoesToTheReceiverOfTheDocument() {
		// Without a receiver a post changes nothing and is refused
		var plain = new VisualRendererDocument(Html);
		Assert.That(plain.PostReceiver, Is.Null);
		Assert.That((await plain.GetResponseAsync("POST", VisualRendererDocument.BaseUrl + "submit", "application/json", new byte[] { 1 })).StatusCode, Is.EqualTo(405));

		// With one, the post is the receiver's to answer
		var receiver = new RecordingReceiver();
		var document = plain.WithPostReceiver(receiver);
		Assert.That(document, Is.Not.SameAs(plain));
		Assert.That(plain.PostReceiver, Is.Null, "The document it was made from is unchanged.");
		var response = await document.GetResponseAsync("POST", VisualRendererDocument.BaseUrl + "forms/submit%20here?x=1", "application/json", new byte[] { 1, 2, 3 });
		Assert.That(response.StatusCode, Is.EqualTo(200));
		Assert.That(Encoding.UTF8.GetString(response.Content.Span), Is.EqualTo("taken"));
		Assert.That(receiver.Posts, Has.Count.EqualTo(1));
		Assert.That((receiver.Posts[0].RelativePath, receiver.Posts[0].ContentType), Is.EqualTo(("forms/submit here", "application/json")));
		Assert.That(receiver.Posts[0].Content.ToArray(), Is.EqualTo(new byte[] { 1, 2, 3 }));

		// A path the receiver does not take is not found, an address outside the document never reaches it, and the page is served as ever
		Assert.That((await document.GetResponseAsync("POST", VisualRendererDocument.BaseUrl + "unknown", null, default)).StatusCode, Is.EqualTo(404));
		Assert.That((await document.GetResponseAsync("POST", "https://example.com/forms/submit", null, default)).StatusCode, Is.EqualTo(403));
		Assert.That(receiver.Posts, Has.Count.EqualTo(2));

		// The receiver is given the path the address resolves to, never one with steps to a parent in it
		Assert.That((await document.GetResponseAsync("POST", VisualRendererDocument.BaseUrl + "forms/../forms/a/./b", null, default)).StatusCode, Is.EqualTo(200));
		Assert.That(receiver.Posts[2].RelativePath, Is.EqualTo("forms/a/b"));
		var page = await document.GetResponseAsync("GET", VisualRendererDocument.Url, null, default);
		Assert.That(Encoding.UTF8.GetString(page.Content.Span), Is.EqualTo(Html));
		Assert.That(document.Html, Is.EqualTo(Html));
	}

	// A receiver that takes posts below forms/ and keeps every post it was asked about.
	private sealed class RecordingReceiver : IVisualPostReceiver {
		public System.Collections.Generic.List<VisualRendererPost> Posts { get; } = [];

		public System.Threading.Tasks.Task<VisualRendererResponse> ReceiveAsync(VisualRendererPost post, System.Threading.CancellationToken cancellationToken) {
			Posts.Add(post);
			return System.Threading.Tasks.Task.FromResult(
				post.RelativePath.StartsWith("forms/", StringComparison.Ordinal) ? new VisualRendererResponse(200, "OK", "text/plain", Encoding.UTF8.GetBytes("taken")) : null
			);
		}
	}

	/// <summary>An asset without a content type is told by its extension.</summary>
	[Test]
	public void AnAssetWithoutAContentTypeIsToldByItsExtension() {
		// The asset names no content type
		var document = new VisualRendererDocument(Html, [new RenderAsset("assets/app.js", null, new byte[] { 1 })]);
		var response = document.GetResponse("GET", VisualRendererDocument.BaseUrl + "assets/app.js");
		Assert.That(response.StatusCode, Is.EqualTo(200));
		Assert.That(response.ContentType, Does.Contain("javascript"));
	}

	/// <summary>A relative address the render result does not hold is read from the host's provider, with the content type of its extension.</summary>
	[TestCase("images/logo.png", "image/png")]
	[TestCase("images/plan.svg", "image/svg+xml")]
	[TestCase("print.css", "text/css")]
	[TestCase("data/blob.unknownkind", "application/octet-stream")]
	[TestCase("data/noextension", "application/octet-stream")]
	public void OtherAddressesAreReadFromTheProviderWithTheContentTypeOfTheirExtension(string path, string contentType) {
		// The host keeps one file
		var bytes = new byte[] { 1, 2, 3, 4 };
		var resources = new RecordingResources { [path] = bytes };
		var document = new VisualRendererDocument(Html, resources);

		// The file answers with the type of its extension
		var response = document.GetResponse("GET", VisualRendererDocument.BaseUrl + path);
		Assert.That(response.StatusCode, Is.EqualTo(200));
		Assert.That(response.ContentType, Is.EqualTo(contentType));
		Assert.That(response.Content.ToArray(), Is.EqualTo(bytes));
		Assert.That(resources.Asked, Is.EqualTo(new[] { path }));
	}

	/// <summary>The provider is asked with the unescaped path.</summary>
	[Test]
	public void TheProviderIsAskedWithTheUnescapedPath() {
		// The browser escapes the space and the accent
		var resources = new RecordingResources { ["images/caf\u00e9 logo.png"] = new byte[] { 9 } };
		var document = new VisualRendererDocument(Html, resources);
		var response = document.GetResponse("GET", VisualRendererDocument.BaseUrl + "images/caf%C3%A9%20logo.png");
		Assert.That(response.StatusCode, Is.EqualTo(200));
		Assert.That(resources.Asked, Is.EqualTo(new[] { "images/caf\u00e9 logo.png" }));
	}

	/// <summary>The render result's own assets and the page are never asked of the provider.</summary>
	[Test]
	public void ThePageAndItsAssetsAreNotAskedOfTheProvider() {
		// The provider would answer the same paths with other bytes
		var resources = new RecordingResources { ["assets/site.css"] = new byte[] { 7 }, [VisualRendererDocument.DocumentPath] = new byte[] { 7 } };
		var document = new VisualRendererDocument(Html, [new RenderAsset("assets/site.css", "text/css", new byte[] { 1 })], resources);

		// Both answer from the document
		Assert.That(document.GetResponse("GET", VisualRendererDocument.BaseUrl + "assets/site.css").Content.ToArray(), Is.EqualTo(new byte[] { 1 }));
		Assert.That(Encoding.UTF8.GetString(document.GetResponse("GET", VisualRendererDocument.Url).Content.Span), Is.EqualTo(Html));
		Assert.That(resources.Asked, Is.Empty);
	}

	/// <summary>An address that nothing answers is not found, with or without a provider.</summary>
	[TestCase(true)]
	[TestCase(false)]
	public void AnAddressNothingAnswersIsNotFound(bool withProvider) {
		// Nothing holds the picture
		var document = new VisualRendererDocument(Html, withProvider ? new RecordingResources() : null);
		var response = document.GetResponse("GET", VisualRendererDocument.BaseUrl + "images/missing.png");
		Assert.That(response.StatusCode, Is.EqualTo(404));
		Assert.That(response.IsSuccess, Is.False);
		Assert.That(response.Content.IsEmpty, Is.True);
	}

	/// <summary>Only reads are answered, so a form of the page can post nothing to the document.</summary>
	[TestCase("GET", 200)]
	[TestCase("get", 200)]
	[TestCase("HEAD", 200)]
	[TestCase("POST", 405)]
	[TestCase("PUT", 405)]
	[TestCase("DELETE", 405)]
	public void OnlyReadsAreAnswered(string method, int status)
		=> Assert.That(new VisualRendererDocument(Html).GetResponse(method, VisualRendererDocument.Url).StatusCode, Is.EqualTo(status));

	/// <summary>An address outside the document's origin, or one whose path could leave the host's folder, is refused and never reaches the provider.</summary>
	[TestCase("https://example.com/images/logo.png")]
	[TestCase("http://visualrenderer.invalid/images/logo.png")]
	[TestCase("https://visualrenderer.invalid:8443/images/logo.png")]
	[TestCase("https://visualrenderer.invalid/images%5Clogo.png")]
	[TestCase("https://visualrenderer.invalid/C%3A/Windows/win.ini")]
	[TestCase("https://visualrenderer.invalid/images//logo.png")]
	[TestCase("https://visualrenderer.invalid/images/%2E%2E%2Fsecret.txt")]
	[TestCase("file:///C:/Windows/win.ini")]
	[TestCase("not an address")]
	[TestCase("")]
	[TestCase(null)]
	public void AnAddressOutsideTheDocumentIsRefused(string url) {
		// The provider would answer anything
		var resources = new RecordingResources { AnswerAll = true };
		var document = new VisualRendererDocument(Html, resources);

		// The address has no path below the document, and the provider is not asked
		Assert.That(VisualRendererDocument.TryGetRelativePath(url, out var path), Is.False);
		Assert.That(path, Is.Null);
		Assert.That(document.GetResponse("GET", url).StatusCode, Is.EqualTo(403));
		Assert.That(resources.Asked, Is.Empty);
	}

	/// <summary>
	/// A post is the page's own when its origin is the document's and the engine does not say that another site sent it. A post
	/// without an origin, from another origin or from a frame without one is not.
	/// </summary>
	[TestCase("https://visualrenderer.invalid", null, true)]
	[TestCase("https://visualrenderer.invalid", "same-origin", true)]
	[TestCase("HTTPS://VISUALRENDERER.INVALID", "Same-Origin", true)]
	[TestCase("https://visualrenderer.invalid", "cross-site", false)]
	[TestCase("https://visualrenderer.invalid", "same-site", false)]
	[TestCase("https://visualrenderer.invalid", "none", false)]
	[TestCase("http://visualrenderer.invalid", "same-origin", false)]
	[TestCase("https://visualrenderer.invalid:8443", null, false)]
	[TestCase("https://visualrenderer.invalid/page", null, false)]
	[TestCase("https://example.com", null, false)]
	[TestCase("https://visualrenderer.invalid.example.com", null, false)]
	[TestCase("null", null, false)]
	[TestCase("", null, false)]
	[TestCase(null, null, false)]
	[TestCase(null, "same-origin", false)]
	public void APostIsThePagesOwnByItsOriginAndItsSite(string origin, string fetchSite, bool expected)
		=> Assert.That(VisualRendererDocument.IsPostFromDocument(origin, fetchSite), Is.EqualTo(expected));

	/// <summary>Dot segments never reach the provider, however they are written.</summary>
	[TestCase("https://visualrenderer.invalid/images/../secret.txt")]
	[TestCase("https://visualrenderer.invalid/images/%2E%2E/secret.txt")]
	[TestCase("https://visualrenderer.invalid/./images/./logo.png")]
	public void DotSegmentsNeverReachTheProvider(string url) {
		// The provider records what it is asked
		var resources = new RecordingResources { AnswerAll = true };
		var response = new VisualRendererDocument(Html, resources).GetResponse("GET", url);

		// Whatever the answer, no asked path holds a dot segment
		Assert.That(response.StatusCode, Is.AnyOf(200, 403));
		Assert.That(resources.Asked.SelectMany(path => path.Split('/')), Has.None.EqualTo("..").And.None.EqualTo("."));
	}

	/// <summary>The path below the document is the unescaped path, without the query and the anchor.</summary>
	[TestCase(VisualRendererDocument.Url, "index.html")]
	[TestCase(VisualRendererDocument.BaseUrl, "")]
	[TestCase("https://VISUALRENDERER.invalid/Images/Logo.png", "Images/Logo.png")]
	[TestCase("https://visualrenderer.invalid/assets/0a/my%20file.css?v=1#x", "assets/0a/my file.css")]
	public void TheRelativePathIsTheUnescapedPath(string url, string expected) {
		// The address is one of the document's origin
		Assert.That(VisualRendererDocument.TryGetRelativePath(url, out var path), Is.True);
		Assert.That(path, Is.EqualTo(expected));
	}

	/// <summary>The view follows the document's own address, offers web addresses to the default browser and refuses everything else.</summary>
	[TestCase(VisualRendererDocument.Url, VisualRendererLinkKind.Document)]
	[TestCase(VisualRendererDocument.Url + "#section-2", VisualRendererLinkKind.Document)]
	[TestCase(VisualRendererDocument.BaseUrl, VisualRendererLinkKind.Document)]
	[TestCase("https://example.com/", VisualRendererLinkKind.External)]
	[TestCase("http://example.com/a?b=c", VisualRendererLinkKind.External)]
	[TestCase("HTTPS://EXAMPLE.COM/", VisualRendererLinkKind.External)]
	[TestCase(VisualRendererDocument.BaseUrl + "other.html", VisualRendererLinkKind.Refused)]
	[TestCase(VisualRendererDocument.BaseUrl + "submit", VisualRendererLinkKind.Refused)]
	[TestCase("http://visualrenderer.invalid/index.html", VisualRendererLinkKind.Refused)]
	[TestCase("file:///C:/Windows/win.ini", VisualRendererLinkKind.Refused)]
	[TestCase("javascript:alert(1)", VisualRendererLinkKind.Refused)]
	[TestCase("data:text/html,<p>x</p>", VisualRendererLinkKind.Refused)]
	[TestCase("mailto:someone@example.com", VisualRendererLinkKind.Refused)]
	[TestCase("ms-settings:display", VisualRendererLinkKind.Refused)]
	[TestCase("about:blank", VisualRendererLinkKind.Refused)]
	[TestCase("relative/page.html", VisualRendererLinkKind.Refused)]
	[TestCase("", VisualRendererLinkKind.Refused)]
	[TestCase(null, VisualRendererLinkKind.Refused)]
	public void LinksAreClassified(string url, VisualRendererLinkKind expected)
		=> Assert.That(VisualRendererDocument.ClassifyLink(url), Is.EqualTo(expected));

	/// <summary>The document keeps what it was given, and its assets cannot be changed through the array it hands out.</summary>
	[Test]
	public void TheDocumentKeepsWhatItWasGiven() {
		// A document made from a render result and a provider
		var resources = new RecordingResources();
		var assets = new[] { new RenderAsset("assets/a.css", "text/css", new byte[] { 1 }), new RenderAsset("assets/b.js", "text/javascript", new byte[] { 2 }) };
		var document = new VisualRendererDocument(new HtmlRenderResult(Html, assets), resources);

		// It exposes them
		Assert.That(document.Html, Is.EqualTo(Html));
		Assert.That(document.Resources, Is.SameAs(resources));
		Assert.That(document.Assets, Is.EqualTo(assets));

		// Clearing the array it hands out changes nothing it answers
		Array.Clear(document.Assets);
		Assert.That(document.GetResponse("GET", VisualRendererDocument.BaseUrl + "assets/a.css").StatusCode, Is.EqualTo(200));
		Assert.That(document.Assets, Is.EqualTo(assets));
	}

	/// <summary>A document needs its page.</summary>
	[Test]
	public void ADocumentNeedsItsPage() {
		// Neither the text nor the render result may be missing
		Assert.That(() => new VisualRendererDocument((string)null), Throws.ArgumentNullException);
		Assert.That(() => new VisualRendererDocument((HtmlRenderResult)null), Throws.ArgumentNullException);
		Assert.That(() => new VisualRendererDocument(Html, (IEnumerable<RenderAsset>)null), Throws.ArgumentNullException);
		Assert.That(() => new VisualRendererDocument(Html).GetResponse(null, VisualRendererDocument.Url), Throws.ArgumentNullException);
	}
}
