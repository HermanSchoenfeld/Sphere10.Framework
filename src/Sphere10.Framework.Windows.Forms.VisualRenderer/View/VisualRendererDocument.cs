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
using System.Threading;
using System.Threading.Tasks;
using Sphere10.Framework.Web.VisualRenderer;

namespace Sphere10.Framework.Windows.Forms.VisualRenderer;

/// <summary>
/// One page a <see cref="VisualRendererView"/> shows, with everything the page refers to: its HTML, the assets of its render result, which
/// are held in memory, and the host's provider of any other file. It answers the browser's requests for the addresses of one private
/// origin, so nothing is written to disk and nothing is fetched from a network.
/// </summary>
/// <remarks>
/// The page is served at <see cref="Url"/>. A relative address in it resolves below <see cref="BaseUrl"/>, where an asset answers at its
/// <see cref="RenderAsset.RelativePath"/> and every other path is asked of <see cref="Resources"/>. A document is immutable and has no
/// tie to a browser, so it is made and answered on any thread.
/// </remarks>
public sealed class VisualRendererDocument {

	/// <summary>The host name of the private origin. The <c>.invalid</c> top-level domain is reserved and never resolves on a network.</summary>
	public const string Host = "visualrenderer.invalid";

	/// <summary>The address that the relative addresses of a page resolve against.</summary>
	public const string BaseUrl = "https://" + Host + "/";

	/// <summary>The path of the page below <see cref="BaseUrl"/>.</summary>
	public const string DocumentPath = "index.html";

	/// <summary>The address the page is served at.</summary>
	public const string Url = BaseUrl + DocumentPath;

	private const string HtmlContentType = "text/html; charset=utf-8";
	private const string UnknownContentType = "application/octet-stream";
	private readonly RenderAsset[] _assets;
	private readonly Dictionary<string, RenderAsset> _assetsByPath;
	private readonly byte[] _page;

	/// <summary>Creates a document from plain HTML that has no assets of its own.</summary>
	/// <param name="html">The whole page.</param>
	/// <param name="resources">Supplies the files the page refers to by relative address, or null when it refers to none.</param>
	public VisualRendererDocument(string html, IVisualResourceProvider resources = null)
		: this(html, Array.Empty<RenderAsset>(), resources) {
	}

	/// <summary>Creates a document from what a renderer returned.</summary>
	/// <param name="result">The page and the assets it refers to, rendered with <see cref="RenderEnvironment.Offline"/> and no asset base address.</param>
	/// <param name="resources">Supplies the other files the page refers to by relative address, or null when it refers to none.</param>
	public VisualRendererDocument(HtmlRenderResult result, IVisualResourceProvider resources = null)
		: this((result ?? throw new ArgumentNullException(nameof(result))).Html, result.Assets, resources) {
	}

	/// <summary>Creates a document from a page and the assets it refers to.</summary>
	/// <param name="html">The whole page.</param>
	/// <param name="assets">The files held in memory, each answering at its relative path.</param>
	/// <param name="resources">Supplies the other files the page refers to by relative address, or null when it refers to none.</param>
	public VisualRendererDocument(string html, IEnumerable<RenderAsset> assets, IVisualResourceProvider resources = null) {
		// The page is encoded once, since the browser asks for it again on every reload
		Guard.ArgumentNotNull(html, nameof(html));
		Guard.ArgumentNotNull(assets, nameof(assets));
		Html = html;
		_page = Encoding.UTF8.GetBytes(html);
		Resources = resources;

		// A renderer names each asset once. Should a host pass two with one path, the later one answers.
		_assets = assets.ToArray();
		_assetsByPath = new Dictionary<string, RenderAsset>(StringComparer.Ordinal);
		foreach (var asset in _assets) {
			Guard.Argument(asset != null, nameof(assets), "An asset is missing.");
			_assetsByPath[asset.RelativePath] = asset;
		}
	}

	/// <summary>The whole page.</summary>
	public string Html { get; }

	/// <summary>The files held in memory. The array is a copy, so changing it does not change what the document answers.</summary>
	public RenderAsset[] Assets => (RenderAsset[])_assets.Clone();

	/// <summary>Supplies the files that are neither the page nor one of <see cref="Assets"/>, or null when there are none.</summary>
	public IVisualResourceProvider Resources { get; }

	/// <summary>Takes what the page posts to an address below the document, or null for a document that refuses every post.</summary>
	public IVisualPostReceiver PostReceiver { get; private set; }

	/// <summary>Makes a document with the same page, assets and resources whose posts go to a receiver. This document is left as it is.</summary>
	/// <param name="receiver">Takes what the page posts, or null for a document that refuses every post.</param>
	public VisualRendererDocument WithPostReceiver(IVisualPostReceiver receiver) {
		// The page and the assets are never changed, so the two documents share them
		var copy = (VisualRendererDocument)MemberwiseClone();
		copy.PostReceiver = receiver;
		return copy;
	}

	/// <summary>Answers one request of the browser.</summary>
	/// <param name="method">The HTTP method. Only <c>GET</c> and <c>HEAD</c> are answered with content.</param>
	/// <param name="url">The absolute address asked for.</param>
	/// <returns>
	/// The content with status 200, or an empty answer with status 403 for an address outside the document, 405 for a method that would
	/// change something and 404 for a path nothing holds.
	/// </returns>
	/// <remarks><see cref="Resources"/> is asked on the calling thread, so a view calls this on a thread-pool thread.</remarks>
	public VisualRendererResponse GetResponse(string method, string url) {
		// An address outside the document, or one that tries to leave it, is refused before anything is read
		Guard.ArgumentNotNull(method, nameof(method));
		if (!TryGetRelativePath(url, out var path))
			return new VisualRendererResponse(403, "Forbidden", null, default);
		if (!method.Equals("GET", StringComparison.OrdinalIgnoreCase) && !method.Equals("HEAD", StringComparison.OrdinalIgnoreCase))
			return new VisualRendererResponse(405, "Method Not Allowed", null, default);

		// The page and its own assets answer from memory, and never reach the host's provider
		if (path.Length == 0 || path == DocumentPath)
			return new VisualRendererResponse(200, "OK", HtmlContentType, _page);
		if (_assetsByPath.TryGetValue(path, out var asset))
			return new VisualRendererResponse(200, "OK", string.IsNullOrWhiteSpace(asset.ContentType) ? GetContentType(path) : asset.ContentType, asset.Content);

		// Everything else is the host's
		if (Resources != null && Resources.TryGetResource(path, out var content))
			return new VisualRendererResponse(200, "OK", GetContentType(path), content);
		return new VisualRendererResponse(404, "Not Found", null, default);
	}

	/// <summary>Answers one request of the browser, which may be a post that carries content.</summary>
	/// <param name="method">The HTTP method.</param>
	/// <param name="url">The absolute address asked for.</param>
	/// <param name="contentType">The content type of what was posted, or null when the request carries none.</param>
	/// <param name="content">What was posted. It is empty for a request without content.</param>
	/// <param name="cancellationToken">Ends the wait for the receiver.</param>
	/// <returns>
	/// For a <c>POST</c> to an address of a document that has a <see cref="PostReceiver"/>: the receiver's answer, status 404 for a path
	/// the receiver does not take, and status 403 for an address outside the document. For everything else what
	/// <see cref="GetResponse"/> answers, which refuses a post with status 405.
	/// </returns>
	/// <remarks>The receiver and <see cref="Resources"/> are asked on the calling thread, so a view calls this on a thread-pool thread.</remarks>
	public async Task<VisualRendererResponse> GetResponseAsync(string method, string url, string contentType, ReadOnlyMemory<byte> content, CancellationToken cancellationToken = default) {
		// Only a post is the receiver's, and only one to an address below the document
		Guard.ArgumentNotNull(method, nameof(method));
		if (PostReceiver == null || !method.Equals("POST", StringComparison.OrdinalIgnoreCase))
			return GetResponse(method, url);
		if (!TryGetRelativePath(url, out var path))
			return new VisualRendererResponse(403, "Forbidden", null, default);
		return await PostReceiver.ReceiveAsync(new VisualRendererPost(path, contentType, content), cancellationToken)
			?? new VisualRendererResponse(404, "Not Found", null, default);
	}

	/// <summary>Renders a page into a document, with the options that make every file of its themes an asset of the document.</summary>
	/// <param name="page">The page to draw.</param>
	/// <param name="options">The themes, the mode and the header and footer. Its environment and asset base address are replaced.</param>
	/// <param name="themes">The catalog the themes are read from, or null for the themes of the started Sphere10 Framework.</param>
	/// <param name="resources">Supplies the files the page refers to by relative address, or null when it refers to none.</param>
	/// <remarks>Rendering reads theme files and builds the whole page, so a caller on a UI thread schedules it on a worker.</remarks>
	public static VisualRendererDocument Render(PageBase page, RenderOptions options = null, ThemeCatalog themes = null, IVisualResourceProvider resources = null) {
		// An offline render without a base address emits each theme file as an asset and addresses it below the document
		Guard.ArgumentNotNull(page, nameof(page));
		var offline = (options ?? new RenderOptions()) with { Environment = RenderEnvironment.Offline, AssetBaseUrl = null };
		return new VisualRendererDocument(new HtmlRenderer(themes).Render(page, offline), resources);
	}

	/// <summary>Whether an address is one of the private origin, whatever its path.</summary>
	/// <param name="url">An absolute address.</param>
	public static bool IsDocumentOrigin(string url) => Uri.TryCreate(url, UriKind.Absolute, out var address) && IsDocumentOrigin(address);

	/// <summary>
	/// Whether the headers of a post say that a page of the document sent it: its <c>Origin</c> is the document's, and its
	/// <c>Sec-Fetch-Site</c>, where the engine states one, is <c>same-origin</c>. A page that is allowed external content may hold a frame
	/// from elsewhere, and what that frame posts is not what the person filled in.
	/// </summary>
	/// <param name="origin">The request's <c>Origin</c> header, or null when it has none.</param>
	/// <param name="fetchSite">The request's <c>Sec-Fetch-Site</c> header, or null when it has none.</param>
	public static bool IsPostFromDocument(string origin, string fetchSite)
		=> origin != null
			&& Uri.TryCreate(origin, UriKind.Absolute, out var address)
			&& IsDocumentOrigin(address)
			&& address.AbsolutePath == "/"
			&& (fetchSite == null || fetchSite.Equals("same-origin", StringComparison.OrdinalIgnoreCase));

	/// <summary>Reads the path below <see cref="BaseUrl"/> that an address of the private origin names.</summary>
	/// <param name="url">An absolute address.</param>
	/// <param name="relativePath">
	/// The unescaped path with forward slashes and no leading slash, without the query and the anchor. It is empty for
	/// <see cref="BaseUrl"/> itself, and null when the address is refused.
	/// </param>
	/// <returns>
	/// False for an address of another origin, and for a path with an empty, <c>.</c> or <c>..</c> segment, a backslash or a colon, none of
	/// which may reach a provider that maps paths to files.
	/// </returns>
	public static bool TryGetRelativePath(string url, out string relativePath) {
		// Only the private origin has paths below the document
		relativePath = null;
		if (!Uri.TryCreate(url, UriKind.Absolute, out var address) || !IsDocumentOrigin(address))
			return false;

		// The base address itself has the empty path
		var escaped = address.AbsolutePath.TrimStart('/');
		if (escaped.Length == 0) {
			relativePath = string.Empty;
			return true;
		}

		// Each segment is unescaped on its own, so an escaped separator cannot add a segment or leave the folder
		var segments = escaped.Split('/');
		for (var index = 0; index < segments.Length; index++) {
			var segment = Uri.UnescapeDataString(segments[index]);
			if (segment.Length == 0 || segment == "." || segment == ".." || segment.IndexOfAny(['/', '\\', ':']) >= 0)
				return false;
			segments[index] = segment;
		}
		relativePath = string.Join('/', segments);
		return true;
	}

	/// <summary>Decides whether a view may go to an address the page asks for.</summary>
	/// <param name="url">The address of a link, a script's navigation or a new window.</param>
	/// <returns>
	/// <see cref="VisualRendererLinkKind.Document"/> for the page itself with any query or anchor, <see cref="VisualRendererLinkKind.External"/>
	/// for an <c>http</c> or <c>https</c> address of another host, and <see cref="VisualRendererLinkKind.Refused"/> for everything else.
	/// </returns>
	public static VisualRendererLinkKind ClassifyLink(string url) {
		// A relative or unreadable address leads nowhere
		if (!Uri.TryCreate(url, UriKind.Absolute, out var address))
			return VisualRendererLinkKind.Refused;

		// Of the private host only the page itself is a destination, and its name is never handed to another program
		if (address.Host.Equals(Host, StringComparison.OrdinalIgnoreCase))
			return IsDocumentOrigin(address) && address.AbsolutePath is "/" or "/" + DocumentPath ? VisualRendererLinkKind.Document : VisualRendererLinkKind.Refused;
		return address.Scheme == Uri.UriSchemeHttp || address.Scheme == Uri.UriSchemeHttps ? VisualRendererLinkKind.External : VisualRendererLinkKind.Refused;
	}

	// The private origin is the host over https at the default port.
	private static bool IsDocumentOrigin(Uri address)
		=> address.Scheme == Uri.UriSchemeHttps && address.IsDefaultPort && address.Host.Equals(Host, StringComparison.OrdinalIgnoreCase);

	// The content type of a path's extension, which is the type of unknown bytes when the extension is missing or not known.
	private static string GetContentType(string path)
		=> Tools.FileSystem.TryGetMimeType(path, out var contentType) && !string.IsNullOrWhiteSpace(contentType) ? contentType : UnknownContentType;
}
