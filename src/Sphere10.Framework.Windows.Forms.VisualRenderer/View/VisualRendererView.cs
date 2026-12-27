// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.Core;
using Sphere10.Framework.Web.VisualRenderer;

namespace Sphere10.Framework.Windows.Forms.VisualRenderer;

/// <summary>
/// Shows a rendered page in the Microsoft Edge WebView2 browser engine. The page, its assets and the files of the host's provider are
/// served from memory at a private origin, so nothing is written to disk and, unless the host allows it, nothing is fetched from a
/// network. A host awaits <see cref="ShowAsync(VisualRendererDocument, CancellationToken)"/>, then prints, saves a PDF or captures an image.
/// </summary>
/// <remarks>
/// The engine starts with the first document. When it is missing or cannot start, the view shows what is missing in place of the page
/// and every awaited call fails with a <see cref="VisualRendererEngineException"/> whose message is fit to show. The page cannot leave
/// the document: a link the user follows to the web opens in the default browser, and every other navigation, new window, download
/// and permission request is refused. Every member is used on the thread of the view's window, which must run a message loop.
/// Disposing the view ends the calls that are still awaited with <see cref="OperationCanceledException"/>.
/// </remarks>
public partial class VisualRendererView : UserControlEx {

	/// <summary>Raised after <see cref="EngineState"/> changed.</summary>
	public event EventHandlerEx EngineStateChanged;

	/// <summary>Raised after <see cref="ZoomFactor"/> changed, by the host or by the user.</summary>
	public event EventHandlerEx ZoomFactorChanged;

	/// <summary>
	/// The default of <see cref="UserDataFolder"/>, a folder of its own below the product's data folder for the signed-in user. Its tokens
	/// are those of <c>Tools.Text.FormatEx</c>, which a started Sphere10 Framework resolves.
	/// </summary>
	public const string DefaultUserDataFolder = @"{UserDataDir}\{ProductName}\WebView2";

	/// <summary>Where the Microsoft Edge WebView2 Runtime is downloaded from, which the view names when the runtime is missing.</summary>
	public const string RuntimeDownloadUrl = "https://developer.microsoft.com/microsoft-edge/webview2";

	/// <summary>The default of <see cref="MaxPostSize"/>.</summary>
	public const long DefaultMaxPostSize = 32 * 1024 * 1024;

	private const string ContentSecurityPolicy = "default-src 'self' data: blob: 'unsafe-inline' 'unsafe-eval'; form-action 'self'";
	private readonly AsyncSynchronizedGate _gate = new();
	private readonly CancellationTokenSource _lifetime = new();
	private Task<CoreWebView2> _engine;

	/// <summary>Creates a view whose engine starts with the first document.</summary>
	public VisualRendererView() {
		// The token source that ends awaited calls is released with the view
		InitializeComponent();
		Disposables.Add(_lifetime);
	}

	/// <summary>The document that is shown or being loaded, or null before the first one.</summary>
	[Browsable(false)]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public VisualRendererDocument Document { get; private set; }

	/// <summary>Where the engine is in its life.</summary>
	[Browsable(false)]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public VisualRendererEngineState EngineState { get; private set; }

	/// <summary>What is missing, in words for the user, while <see cref="EngineState"/> is <see cref="VisualRendererEngineState.Unavailable"/>. Null otherwise.</summary>
	[Browsable(false)]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public string EngineProblem { get; private set; }

	/// <summary>
	/// The folder the engine keeps its profile and cache in, read when the engine starts. It may hold <c>Tools.Text.FormatEx</c> tokens
	/// and must resolve to a full path. Views that share a folder share one browser process.
	/// </summary>
	[Category("Behavior")]
	[DefaultValue(DefaultUserDataFolder)]
	public string UserDataFolder { get; set; } = DefaultUserDataFolder;

	/// <summary>
	/// Whether a link to an <c>http</c> or <c>https</c> address that the user follows opens in the default browser. When false such a link
	/// does nothing. The view itself never goes there either way.
	/// </summary>
	[Category("Behavior")]
	[DefaultValue(true)]
	public bool OpenExternalLinks { get; set; } = true;

	/// <summary>
	/// Whether the page may load images, scripts, frames and data from addresses outside the document. When false, which is the default,
	/// every such request is refused and nothing leaves the machine.
	/// </summary>
	[Category("Behavior")]
	[DefaultValue(false)]
	public bool AllowExternalResources { get; set; }

	/// <summary>
	/// The largest content, in bytes, the page may post to a document that has a <see cref="VisualRendererDocument.PostReceiver"/>. A
	/// larger post is refused with status 413 before it reaches the receiver. The default is 32 MB.
	/// </summary>
	/// <exception cref="ArgumentOutOfRangeException">The size is not above zero.</exception>
	[Category("Behavior")]
	[DefaultValue(DefaultMaxPostSize)]
	public long MaxPostSize {
		get;
		set {
			ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value);
			field = value;
		}
	} = DefaultMaxPostSize;

	/// <summary>Whether the user may open the engine's developer tools.</summary>
	[Category("Behavior")]
	[DefaultValue(false)]
	public bool AllowDevTools {
		get;
		set {
			// An engine that has not started yet reads the value when it starts
			field = value;
			if (_browser.CoreWebView2 != null)
				_browser.CoreWebView2.Settings.AreDevToolsEnabled = value;
		}
	}

	/// <summary>Whether a right-click shows the engine's own context menu.</summary>
	[Category("Behavior")]
	[DefaultValue(false)]
	public bool AllowContextMenu {
		get;
		set {
			// An engine that has not started yet reads the value when it starts
			field = value;
			if (_browser.CoreWebView2 != null)
				_browser.CoreWebView2.Settings.AreDefaultContextMenusEnabled = value;
		}
	}

	/// <summary>The magnification of the page, where 1 is its actual size.</summary>
	[Browsable(false)]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public double ZoomFactor {
		get => _browser.ZoomFactor;
		set {
			// The engine reports only a change the user made in the page, so a change the host makes is reported here
			if (_browser.ZoomFactor == value)
				return;
			_browser.ZoomFactor = value;
			NotifyZoomFactorChanged();
		}
	}

	/// <summary>Whether the Microsoft Edge WebView2 Runtime is installed on this machine, without starting it.</summary>
	/// <param name="version">The version of the installed runtime, or null when there is none.</param>
	public static bool TryGetEngineVersion(out string version) {
		// The loader throws when no runtime is installed, and also when the loader itself is missing
		try {
			version = CoreWebView2Environment.GetAvailableBrowserVersionString();
		} catch (Exception) {
			version = null;
		}
		return !string.IsNullOrEmpty(version);
	}

	/// <summary>Starts the engine before the first document, so that a host learns early whether it is available.</summary>
	/// <param name="cancellationToken">Ends the wait. The engine goes on starting.</param>
	/// <exception cref="VisualRendererEngineException">The engine is missing or could not start.</exception>
	public async Task StartEngineAsync(CancellationToken cancellationToken = default) {
		// Disposal of the view ends the wait, as the caller's token does
		using var cancellation = LinkToLifetime(cancellationToken);
		await EnsureEngineAsync().WaitAsync(cancellation.Token);
	}

	/// <summary>Shows a document and completes when the engine has loaded it.</summary>
	/// <param name="document">The page with its assets and the host's provider.</param>
	/// <param name="cancellationToken">Ends the wait. A document whose loading has begun stays the shown one.</param>
	/// <exception cref="VisualRendererEngineException">The engine is missing or could not start, or the page could not be loaded.</exception>
	public async Task ShowAsync(VisualRendererDocument document, CancellationToken cancellationToken = default) {
		// One engine operation runs at a time, and disposal of the view ends the wait as the caller's token does
		Guard.ArgumentNotNull(document, nameof(document));
		using var cancellation = LinkToLifetime(cancellationToken);
		using var admission = await _gate.EnterScopeAsync(cancellation.Token);
		var engine = await EnsureEngineAsync().WaitAsync(cancellation.Token);

		// The load this call starts is the first load of the document's address to begin from here on, and it ends under the same number.
		// The engine's word on who began a load is not used, since it reports a load the host asks for as begun by the user.
		var loaded = new TaskCompletionSource<CoreWebView2NavigationCompletedEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
		ulong? navigation = null;
		EventHandler<CoreWebView2NavigationStartingEventArgs> started = (_, args) => {
			if (navigation == null && !args.Cancel && string.Equals(args.Uri, VisualRendererDocument.Url, StringComparison.OrdinalIgnoreCase))
				navigation = args.NavigationId;
		};
		EventHandler<CoreWebView2NavigationCompletedEventArgs> completed = (_, args) => {
			if (args.NavigationId == navigation)
				loaded.TrySetResult(args);
		};
		engine.NavigationStarting += started;
		engine.NavigationCompleted += completed;
		using var subscriptions = Tools.Scope.ExecuteOnDispose(() => {
			engine.NavigationStarting -= started;
			engine.NavigationCompleted -= completed;
		});

		// The engine asks for the page and everything it refers to, which the new document answers
		Document = document;
		engine.Navigate(VisualRendererDocument.Url);
		var result = await loaded.Task.WaitAsync(cancellation.Token);
		if (!result.IsSuccess)
			throw new VisualRendererEngineException($"The page could not be shown ({result.WebErrorStatus}).");
	}

	/// <summary>Shows what a renderer returned and completes when the engine has loaded it.</summary>
	/// <param name="result">The page and its assets, rendered with <see cref="RenderEnvironment.Offline"/> and no asset base address.</param>
	/// <param name="resources">Supplies the other files the page refers to by relative address, or null when it refers to none.</param>
	/// <param name="cancellationToken">Ends the wait.</param>
	public Task ShowAsync(HtmlRenderResult result, IVisualResourceProvider resources = null, CancellationToken cancellationToken = default)
		=> ShowAsync(new VisualRendererDocument(result, resources), cancellationToken);

	/// <summary>Renders a page on a worker thread, shows it and completes when the engine has loaded it.</summary>
	/// <param name="page">The page to draw.</param>
	/// <param name="options">The themes, the mode and the header and footer. Its environment and asset base address are replaced.</param>
	/// <param name="themes">The catalog the themes are read from, or null for the themes of the started Sphere10 Framework.</param>
	/// <param name="resources">Supplies the files the page refers to by relative address, or null when it refers to none.</param>
	/// <param name="cancellationToken">Ends the wait.</param>
	public async Task ShowAsync(PageBase page, RenderOptions options = null, ThemeCatalog themes = null, IVisualResourceProvider resources = null,
		CancellationToken cancellationToken = default) {
		// Rendering reads theme files and builds the whole page, so it stays off the UI thread
		Guard.ArgumentNotNull(page, nameof(page));
		var document = await Task.Run(() => VisualRendererDocument.Render(page, options, themes, resources), cancellationToken);
		await ShowAsync(document, cancellationToken);
	}

	/// <summary>Shows plain HTML and completes when the engine has loaded it.</summary>
	/// <param name="html">The whole page.</param>
	/// <param name="resources">Supplies the files the page refers to by relative address, or null when it refers to none.</param>
	/// <param name="cancellationToken">Ends the wait.</param>
	public Task ShowHtmlAsync(string html, IVisualResourceProvider resources = null, CancellationToken cancellationToken = default)
		=> ShowAsync(new VisualRendererDocument(html, resources), cancellationToken);

	/// <summary>Opens the print dialog for the shown document and completes when the dialog is open. The user prints or cancels there.</summary>
	/// <param name="useSystemDialog">Whether the print dialog of Windows opens in place of the engine's own, which previews the pages.</param>
	/// <param name="cancellationToken">Ends the wait.</param>
	/// <exception cref="InvalidOperationException">No document is shown.</exception>
	public async Task PrintAsync(bool useSystemDialog = false, CancellationToken cancellationToken = default) {
		// The dialog opens over the document that has finished loading
		using var cancellation = LinkToLifetime(cancellationToken);
		using var admission = await _gate.EnterScopeAsync(cancellation.Token);
		var engine = await GetEngineOfDocumentAsync(cancellation.Token);
		engine.ShowPrintUI(useSystemDialog ? CoreWebView2PrintDialogKind.System : CoreWebView2PrintDialogKind.Browser);
	}

	/// <summary>Writes the shown document to a PDF file as the engine prints it, with its background colours, replacing an existing file.</summary>
	/// <param name="path">The file to write.</param>
	/// <param name="landscape">Whether the pages lie on their side.</param>
	/// <param name="cancellationToken">Ends the wait.</param>
	/// <exception cref="InvalidOperationException">No document is shown.</exception>
	/// <exception cref="VisualRendererEngineException">The engine could not write the file.</exception>
	public async Task SavePdfAsync(string path, bool landscape = false, CancellationToken cancellationToken = default) {
		// The file is written from the document that has finished loading
		Guard.ArgumentNotNullOrEmpty(path, nameof(path));
		using var cancellation = LinkToLifetime(cancellationToken);
		using var admission = await _gate.EnterScopeAsync(cancellation.Token);
		var engine = await GetEngineOfDocumentAsync(cancellation.Token);

		// A theme's colours are part of the page, so backgrounds are printed
		var settings = engine.Environment.CreatePrintSettings();
		settings.Orientation = landscape ? CoreWebView2PrintOrientation.Landscape : CoreWebView2PrintOrientation.Portrait;
		settings.ShouldPrintBackgrounds = true;
		if (!await engine.PrintToPdfAsync(Path.GetFullPath(path), settings).WaitAsync(cancellation.Token))
			throw new VisualRendererEngineException(
				$"The page could not be saved as '{path}'. Check that the folder exists and that the file is not open in another program."
			);
	}

	/// <summary>Takes a picture of the shown document as the engine drew it, such as for an automated review of a screen.</summary>
	/// <param name="fullPage">Whether the picture holds the whole page. When false it holds the part the view has room for.</param>
	/// <param name="cancellationToken">Ends the wait.</param>
	/// <returns>A bitmap the caller disposes.</returns>
	/// <exception cref="InvalidOperationException">No document is shown.</exception>
	public async Task<Bitmap> CaptureAsync(bool fullPage = false, CancellationToken cancellationToken = default) {
		// The picture is taken of the document that has finished loading
		using var cancellation = LinkToLifetime(cancellationToken);
		using var admission = await _gate.EnterScopeAsync(cancellation.Token);
		var engine = await GetEngineOfDocumentAsync(cancellation.Token);

		// The whole page comes from the engine's protocol as Base64 in JSON, and the visible part from its preview capture
		using var image = new MemoryStream();
		if (fullPage) {
			var reply = await engine
				.CallDevToolsProtocolMethodAsync("Page.captureScreenshot", "{\"format\":\"png\",\"captureBeyondViewport\":true}")
				.WaitAsync(cancellation.Token);
			using var json = JsonDocument.Parse(reply);
			image.Write(json.RootElement.GetProperty("data").GetBytesFromBase64());
		} else
			await engine.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, image).WaitAsync(cancellation.Token);

		// A bitmap read from a stream needs that stream for as long as it lives, so the caller gets a copy that stands alone
		image.Position = 0;
		using var decoded = new Bitmap(image);
		return new Bitmap(decoded);
	}

	/// <summary>Runs JavaScript in the shown document.</summary>
	/// <param name="script">
	/// The script. The value of its last expression is the result. The engine treats what it does as done by the user, so a web address
	/// it navigates to opens in the default browser as a followed link does.
	/// </param>
	/// <param name="cancellationToken">Ends the wait.</param>
	/// <returns>The result as JSON, so a string comes back in quotes and nothing comes back as <c>null</c>.</returns>
	/// <exception cref="InvalidOperationException">No document is shown.</exception>
	public async Task<string> ExecuteScriptAsync(string script, CancellationToken cancellationToken = default) {
		// The script runs in the document that has finished loading
		Guard.ArgumentNotNull(script, nameof(script));
		using var cancellation = LinkToLifetime(cancellationToken);
		using var admission = await _gate.EnterScopeAsync(cancellation.Token);
		var engine = await GetEngineOfDocumentAsync(cancellation.Token);
		return await engine.ExecuteScriptAsync(script).WaitAsync(cancellation.Token);
	}

	/// <summary>Calls <see cref="OnEngineStateChanged"/> and then raises <see cref="EngineStateChanged"/>.</summary>
	protected void NotifyEngineStateChanged() {
		// The hook runs before the observers
		OnEngineStateChanged();
		EngineStateChanged?.Invoke();
	}

	/// <summary>Lets a derived view react to a change of <see cref="EngineState"/> before the observers.</summary>
	protected virtual void OnEngineStateChanged() {
	}

	/// <summary>Calls <see cref="OnZoomFactorChanged"/> and then raises <see cref="ZoomFactorChanged"/>.</summary>
	protected void NotifyZoomFactorChanged() {
		// The hook runs before the observers
		OnZoomFactorChanged();
		ZoomFactorChanged?.Invoke();
	}

	/// <summary>Lets a derived view react to a change of <see cref="ZoomFactor"/> before the observers.</summary>
	protected virtual void OnZoomFactorChanged() {
	}

	/// <summary>Resolves <see cref="UserDataFolder"/> to the full path the engine is started with.</summary>
	/// <exception cref="VisualRendererEngineException">
	/// The folder does not resolve to a full path, as when its tokens have no started Framework to resolve them.
	/// </exception>
	protected virtual string ResolveUserDataFolder() {
		// A token that nothing resolves stays as written, which leaves a relative path
		var folder = Tools.Text.FormatEx(UserDataFolder ?? string.Empty);
		if (!Path.IsPathFullyQualified(folder))
			throw new VisualRendererEngineException(
				$"The browser engine has no data folder, because '{UserDataFolder}' does not name a full path. "
				+ "Start the Sphere10 Framework so that its tokens resolve, or set the folder."
			);
		return folder;
	}

	/// <summary>Opens a web address the user followed out of the document. The default hands it to the program Windows opens web addresses with.</summary>
	/// <param name="address">An <c>http</c> or <c>https</c> address.</param>
	protected virtual void OpenExternalLink(Uri address) => Tools.Windows.Shell.OpenUri(address);

	// Starts the engine once. The task is kept, so every later call awaits the same start or fails with the same reason.
	private Task<CoreWebView2> EnsureEngineAsync() => _engine ??= CreateEngineAsync();

	// Starts the browser process and configures the engine. A method of its own, because the task it returns is what is kept.
	private async Task<CoreWebView2> CreateEngineAsync() {
		// The view says that it is starting until the engine runs or has failed
		SetEngineState(VisualRendererEngineState.Starting, null);
		try {
			// The engine keeps its profile in the product's data folder, never beside the executable
			var environment = await CoreWebView2Environment.CreateAsync(null, ResolveUserDataFolder(), new CoreWebView2EnvironmentOptions());
			await _browser.EnsureCoreWebView2Async(environment);
			var engine = _browser.CoreWebView2;

			// Script runs, since forms and themes need it, and what serves a browser but not a document is off
			var settings = engine.Settings;
			settings.IsScriptEnabled = true;
			settings.AreDevToolsEnabled = AllowDevTools;
			settings.AreDefaultContextMenusEnabled = AllowContextMenu;
			settings.IsStatusBarEnabled = false;
			settings.IsWebMessageEnabled = false;
			settings.AreHostObjectsAllowed = false;
			settings.IsGeneralAutofillEnabled = false;
			settings.IsPasswordAutosaveEnabled = false;
			settings.IsReputationCheckingRequired = false;
			settings.IsSwipeNavigationEnabled = false;

			// Every request is answered here, and every way out of the document is decided here
			engine.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All);
			engine.WebResourceRequested += EngineWebResourceRequested;
			engine.NavigationStarting += EngineNavigationStarting;
			engine.NewWindowRequested += EngineNewWindowRequested;
			engine.DownloadStarting += (_, args) => args.Cancel = true;
			engine.PermissionRequested += (_, args) => args.State = CoreWebView2PermissionState.Deny;
			engine.ProcessFailed += EngineProcessFailed;
			SetEngineState(VisualRendererEngineState.Ready, null);
			return engine;
		} catch (Exception error) {
			// A view that was disposed while its engine started has no page to show a reason in, and its callers were told of the disposal
			if (IsDisposed || Disposing)
				throw new OperationCanceledException("The view was disposed while its browser engine started.", error);

			// The reason is shown in place of the page and given to every caller, now and later
			var problem = error switch {
				VisualRendererEngineException => error.ToUserMessage(),
				WebView2RuntimeNotFoundException
					=> $"The Microsoft Edge WebView2 Runtime is not installed, and this page needs it. Install it from {RuntimeDownloadUrl} and open this screen again.",
				DllNotFoundException => "A file of the browser engine (WebView2Loader.dll) is missing from the application's folder. Install the application again.",
				_ => $"The browser engine could not start. {error.ToUserMessage()}"
			};
			SetEngineState(VisualRendererEngineState.Unavailable, problem);
			throw new VisualRendererEngineException(problem, error);
		}
	}

	// The started engine, for an operation that needs a shown document.
	private async Task<CoreWebView2> GetEngineOfDocumentAsync(CancellationToken cancellationToken) {
		// Printing, saving, capturing and scripting act on a document
		Guard.Ensure(Document != null, "No document is shown.");
		return await EnsureEngineAsync().WaitAsync(cancellationToken);
	}

	// Joins a caller's token with the life of the view, and refuses a call on a view that is gone or from another thread.
	private CancellationTokenSource LinkToLifetime(CancellationToken cancellationToken) {
		// The engine belongs to the thread that made the view's window
		ObjectDisposedException.ThrowIf(IsDisposed || Disposing, this);
		Guard.Ensure(!InvokeRequired, "A view is used on the thread of its window.");
		return CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _lifetime.Token);
	}

	// Records the engine's state, shows a problem in place of the page and tells the observers.
	private void SetEngineState(VisualRendererEngineState state, string problem) {
		// A view that is going away keeps the state and touches no control
		EngineState = state;
		EngineProblem = problem;
		if (IsDisposed || Disposing)
			return;

		// The problem takes the place of the page
		_problemLabel.Text = problem ?? string.Empty;
		_problemLabel.Visible = state == VisualRendererEngineState.Unavailable;
		_browser.Visible = state != VisualRendererEngineState.Unavailable;
		NotifyEngineStateChanged();
	}

	// Ends every awaited call. The designer's Dispose calls it before the browser control releases the engine.
	private void ReleaseEngine() {
		// A view may be disposed twice, as a design surface does with a view inside another control, and the token source is gone the second time
		if (!IsDisposed)
			_lifetime.Cancel();
	}

	// Answers a request of the page from the shown document, and refuses one to anywhere else unless the host allows it.
	private async void EngineWebResourceRequested(object sender, CoreWebView2WebResourceRequestedEventArgs args) {
		// A request the handler leaves alone goes to the network
		var environment = ((CoreWebView2)sender).Environment;
		var url = args.Request.Uri;
		if (!VisualRendererDocument.IsDocumentOrigin(url)) {
			if (!AllowExternalResources)
				args.Response = environment.CreateWebResourceResponse(null, 403, "Forbidden", string.Empty);
			return;
		}

		// The document answers on a worker, because the host's provider may read a file and its receiver may store what was posted. A
		// provider or a receiver that fails answers as a server that fails, and so does a request whose content cannot be read.
		var document = Document;
		var method = args.Request.Method;
		using var deferral = Tools.Scope.ExecuteOnDispose(args.GetDeferral().Complete);
		VisualRendererResponse response;
		try {
			var lifetime = _lifetime.Token;
			if (document.PostReceiver == null || !method.Equals("POST", StringComparison.OrdinalIgnoreCase))
				response = await Task.Run(() => document.GetResponseAsync(method, url, null, default, lifetime));
			else if (args.ResourceContext is not (CoreWebView2WebResourceContext.Fetch or CoreWebView2WebResourceContext.XmlHttpRequest))
				// A form that is posted by navigation is refused, as a document without a receiver refuses it
				response = new VisualRendererResponse(405, "Method Not Allowed", null, default);
			else if (!VisualRendererDocument.IsPostFromDocument(GetHeader(args.Request, "Origin"), GetHeader(args.Request, "Sec-Fetch-Site")))
				// A frame from elsewhere, which a page with external content may hold, posts nothing to the receiver
				response = new VisualRendererResponse(403, "Forbidden", null, default);
			else if (!TryReadPost(args.Request.Content, MaxPostSize, out var posted))
				response = new VisualRendererResponse(413, "Content Too Large", null, default);
			else {
				// What the page posts was read here, on the engine's thread
				var postedType = GetHeader(args.Request, "Content-Type");
				response = await Task.Run(() => document.GetResponseAsync(method, url, postedType, posted, lifetime));
			}
		} catch (Exception) {
			response = new VisualRendererResponse(500, "Internal Server Error", null, default);
		}
		if (IsDisposed || Disposing)
			return;

		// Nothing is cached, so the next document's files are asked for again. While the network is closed the page is told so as well.
		var headers = "Cache-Control: no-store";
		if (response.ContentType != null)
			headers += "\nContent-Type: " + response.ContentType;
		if (!AllowExternalResources)
			headers += "\nContent-Security-Policy: " + ContentSecurityPolicy;
		var content = response.Content.IsEmpty || method.Equals("HEAD", StringComparison.OrdinalIgnoreCase)
			? null
			: MemoryMarshal.TryGetArray(response.Content, out var bytes)
				? new MemoryStream(bytes.Array, bytes.Offset, bytes.Count, false)
				: new MemoryStream(response.Content.ToArray(), false);
		args.Response = environment.CreateWebResourceResponse(content, response.StatusCode, response.ReasonPhrase, headers);
	}

	// A header of a request, or null when the request has none of that name.
	private static string GetHeader(CoreWebView2WebResourceRequest request, string name)
		=> request.Headers.Contains(name) ? request.Headers.GetHeader(name) : null;

	// Reads what a request carries, up to a limit. False when it carries more, in which case nothing is kept.
	private static bool TryReadPost(Stream content, long limit, out ReadOnlyMemory<byte> posted) {
		// A post without content is an empty one
		posted = default;
		if (content == null)
			return true;

		// The engine's stream does not say how long it is, so it is read in pieces until it ends or passes the limit
		using var kept = new MemoryStream();
		var buffer = new byte[81920];
		int read;
		while ((read = content.Read(buffer, 0, buffer.Length)) > 0) {
			if (kept.Length + read > limit)
				return false;
			kept.Write(buffer, 0, read);
		}
		posted = kept.ToArray();
		return true;
	}

	// Lets the page go nowhere but to itself. A link the user follows to the web is handed to the default browser.
	private async void EngineNavigationStarting(object sender, CoreWebView2NavigationStartingEventArgs args) {
		// The decision is made before anything is awaited, since the engine reads it when the handler returns
		var kind = VisualRendererDocument.ClassifyLink(args.Uri);
		if (kind == VisualRendererLinkKind.Document)
			return;
		args.Cancel = true;

		// A form that posts is not handed on, since the other program would get its address without what the user entered
		if (kind == VisualRendererLinkKind.External && args.IsUserInitiated && !args.RequestHeaders.Contains("Content-Type"))
			await FollowExternalLinkAsync(args.Uri);
	}

	// Opens no window. A link the user follows to the web is handed to the default browser.
	private async void EngineNewWindowRequested(object sender, CoreWebView2NewWindowRequestedEventArgs args) {
		// The request is marked as handled before anything is awaited, since the engine reads it when the handler returns
		args.Handled = true;
		if (VisualRendererDocument.ClassifyLink(args.Uri) == VisualRendererLinkKind.External && args.IsUserInitiated)
			await FollowExternalLinkAsync(args.Uri);
	}

	// Hands a web address to the default browser when the host allows it, and tells the user when Windows cannot open it.
	private async Task FollowExternalLinkAsync(string url) {
		// A failure to open the address is the user's to know, and never reaches the message loop
		if (!OpenExternalLinks)
			return;
		try {
			OpenExternalLink(new Uri(url));
		} catch (Exception error) {
			await DialogEx.ShowAsync(this, SystemIconType.Error, "Open Link", error.ToUserMessage(), "OK");
		}
	}

	// The engine recovers from the loss of a page's own process by itself. The loss of the browser process ends it.
	private void EngineProcessFailed(object sender, CoreWebView2ProcessFailedEventArgs args) {
		// Every later call fails with the reason the view shows
		if (args.ProcessFailedKind != CoreWebView2ProcessFailedKind.BrowserProcessExited)
			return;
		var problem = "The browser engine stopped unexpectedly. Open this screen again.";
		_engine = Task.FromException<CoreWebView2>(new VisualRendererEngineException(problem));
		SetEngineState(VisualRendererEngineState.Unavailable, problem);
	}

	// The user changed the magnification in the page, or the host set it.
	private void BrowserZoomFactorChanged(object sender, EventArgs args) => NotifyZoomFactorChanged();
}
