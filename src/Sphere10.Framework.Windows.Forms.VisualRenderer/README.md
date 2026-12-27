<!-- Copyright (c) 2018-Present Herman Schoenfeld. All rights reserved. Author: Herman Schoenfeld (sphere10.com) -->

# Sphere10.Framework.Windows.Forms.VisualRenderer

`Sphere10.Framework.Windows.Forms.VisualRenderer` shows the output of the [visual renderer](../Sphere10.Framework.Web.VisualRenderer/README.md) inside a Windows Forms application. It provides `VisualRendererView`, a control that hosts the Microsoft Edge WebView2 browser engine and serves a rendered page from memory, `VisualPrintPreviewForm`, a window that prints the page and saves it as PDF through that engine, `PageMarkupEditor` and `FormMarkupEditor`, text editors for page and form markup with a live preview and a list of problems, `FormDesignerScreen`, an application screen that designs a form a product keeps, and `FormValuesView`, which shows a form with the values someone entered in it.

## Reference the package

Add the package from your configured feed, and keep its version in step with your other Sphere10 Framework packages:

```powershell
dotnet add package Sphere10.Framework.Windows.Forms.VisualRenderer
```

The package depends on `Sphere10.Framework.Windows.Forms`, `Sphere10.Framework.Web.VisualRenderer`, `Sphere10.Framework.Data` and `Microsoft.Web.WebView2`. To build against source instead, reference `src/Sphere10.Framework.Windows.Forms.VisualRenderer/Sphere10.Framework.Windows.Forms.VisualRenderer.csproj` with a `ProjectReference`.

The WebView2 package adds a reference to its WPF control to every .NET project, which a Windows Forms project cannot resolve without warning MSB3277. This package removes that reference through its `buildTransitive` targets. A project that references the source project imports the same file itself:

```xml
<Import Project="path/to/src/Sphere10.Framework.Windows.Forms.VisualRenderer/buildTransitive/Sphere10.Framework.Windows.Forms.VisualRenderer.targets" />
```

The project targets `net8.0-windows`, `net9.0-windows` and `net10.0-windows`, and a build with a .NET 11 SDK also targets `net11.0-windows`. A consuming project needs a Windows target framework with Windows Forms enabled.

The user's machine needs the Microsoft Edge WebView2 Runtime, which Windows 11 includes and Microsoft distributes for Windows 10. `VisualRendererView.TryGetEngineVersion` tells whether it is installed without starting it. When it is missing, a view shows what is missing in place of the page, and its awaited methods throw `VisualRendererEngineException` with a message that is fit to show.

Create and use the controls on the application's UI thread, which must run a message loop.

## Contents

### View

| Type | Kind | Purpose |
|---|---|---|
| [`VisualRendererView`](View/VisualRendererView.cs) | control | Shows a document in the WebView2 engine, then prints it, saves it as PDF, captures it as an image and runs script in it. |
| [`VisualRendererDocument`](View/VisualRendererDocument.cs) | class | One page with its in-memory assets and the host's resource provider. It answers the engine's requests for the addresses of the private origin `https://visualrenderer.invalid/`. |
| [`IVisualResourceProvider`](View/IVisualResourceProvider.cs) | interface | Supplies the files a page refers to by relative address that are not render assets, such as its images. |
| [`VisualRendererResponse`](View/VisualRendererResponse.cs) | record | The status, content type and bytes a document answers a request with. |
| [`IVisualPostReceiver`](View/IVisualPostReceiver.cs) | interface | Takes what the page posts to an address below the document. A document without one refuses every post. |
| [`VisualRendererPost`](View/VisualRendererPost.cs) | record | The path below the document, the content type and the bytes of one post. |
| [`VisualRendererLinkKind`](View/VisualRendererLinkKind.cs) | enum | Whether an address is the document itself, a web address outside it or refused. |
| [`VisualRendererEngineState`](View/VisualRendererEngineState.cs) | enum | Where a view's engine is in its life: `NotStarted`, `Starting`, `Ready` or `Unavailable`. |
| [`VisualRendererEngineException`](View/VisualRendererEngineException.cs) | exception | The engine is missing, could not start or could not complete an operation. Its message is written for the user. |

### PrintPreview

| Type | Kind | Purpose |
|---|---|---|
| [`VisualPrintPreviewForm`](PrintPreview/VisualPrintPreviewForm.cs) | form | Previews a document in a window with Print, Save As PDF and zoom commands. |

### MarkupEditor

| Type | Kind | Purpose |
|---|---|---|
| [`MarkupEditorBase`](MarkupEditor/MarkupEditorBase.cs) | control | Text editor, live preview and problems list, with the overridable step that builds the preview from the text. |
| [`PageMarkupEditor`](MarkupEditor/PageMarkupEditor.cs) | control | Edits a page of the visual renderer's markup. |
| [`FormMarkupEditor`](MarkupEditor/FormMarkupEditor.cs) | control | Edits a form of the forms library, in markup or JSON, and previews it as a form that can be filled in. |
| [`MarkupEditorPreview`](MarkupEditor/MarkupEditorPreview.cs) | record | What a build step returns: the document to show, or none, and the problems to list. |
| [`MarkupEditorProblem`](MarkupEditor/MarkupEditorProblem.cs) | record | A severity, line, column and message. |
| [`MarkupEditorSnippet`](MarkupEditor/MarkupEditorSnippet.cs) | record | A named text the host offers to insert, with the `Symbol` its menu item shows. |

### Forms

| Type | Kind | Purpose |
|---|---|---|
| [`FormDesignerScreen`](Forms/FormDesignerScreen.cs) | screen | Designs one form: its name and description, its text beside a live preview and the text's problems, with Save, Revert, Insert, Undo, Redo, Refresh Preview and Print Preview. |
| [`FormDesignerView`](Forms/FormDesignerView.cs) | control | The designer without a screen around it: name, description, text, preview and problems of the design it is shown. A screen that lists several forms hosts one under its list. |
| [`FormDesign`](Forms/FormDesign.cs) | record | A form as the designer edits it and a store keeps it: name, description, text and the store's `Key`. |
| [`IFormDesignStore`](Forms/IFormDesignStore.cs) | interface | Where the designer keeps its forms, which a product implements over its own storage. |
| [`FormDesignerCommand`](Forms/FormDesignerCommand.cs) | enum | A command of the designer's tool bar, for a product that gives the commands its own images. |
| [`FormMarkupSnippets`](Forms/FormMarkupSnippets.cs) | static class | A snippet for each kind of field the forms library draws, each with a symbol, which `FormMarkupEditor` offers in its Insert menu. |
| [`FormValuesView`](Forms/FormValuesView.cs) | control | Shows a form with the values that were entered in it, as answers to read. |
| [`FormFillView`](Forms/FormFillView.cs) | control | Shows a form for a person to fill in and send, and hands what is sent to the host's receiver. |
| [`IFormFillReceiver`](Forms/IFormFillReceiver.cs) | interface | Takes a form that was filled in and sent, which a product implements over its own storage. |
| [`FormFillReply`](Forms/FormFillReply.cs) | record | What a receiver answers: accepted, or refused with a message for each field. |
| [`FormPostReader`](Forms/FormPostReader.cs) | static class | Reads what the forms script of a page posts, as JSON or as a multipart post with files, into a `FormSubmitRequest`. |

The `Misc` folder holds the internal helper that draws the command icons.

## Show a rendered page

`VisualRendererView` shows a `VisualRendererDocument`. The overloads of `ShowAsync` build one from a page, from a render result or from plain HTML, and each completes when the engine has loaded the document.

```csharp
using Sphere10.Framework.Web.VisualRenderer;
using Sphere10.Framework.Windows.Forms.VisualRenderer;

// A page is rendered on a worker thread and then shown
var page = (PageBase)VisualMarkup.Read(markup).Root;
await _view.ShowAsync(page, new RenderOptions(), resources: new FolderResources(imagesFolder));

// What a renderer already returned is shown as it is
var result = new HtmlRenderer().Render(page, new RenderOptions());
await _view.ShowAsync(result, new FolderResources(imagesFolder));

// Any other HTML
await _view.ShowHtmlAsync("<!DOCTYPE html><html><body><img src=\"logo.png\"></body></html>", new FolderResources(imagesFolder));
```

### Render for the view

The view serves a page at `https://visualrenderer.invalid/index.html` and every `RenderAsset` at its `RelativePath` below `https://visualrenderer.invalid/`. Render with `Environment = RenderEnvironment.Offline` and no `AssetBaseUrl`, which are the defaults of `RenderOptions`. The renderer then returns every theme file as an asset and addresses it relative to the page. `ThemeHosting` plays no part in an offline render. `VisualRendererDocument.Render`, the `ShowAsync` overload that takes a page and both editors set these two options themselves and keep the others, such as `Themes`, `Mode`, `DocumentHeader` and `DocumentFooter`.

### Resources

Every other relative address of the page, such as `images/logo.png`, is asked of the host's `IVisualResourceProvider`. The view calls it on thread-pool threads, for several files at once when the page asks for them together, with a path that has forward slashes and no empty, `.` or `..` segment, backslash or colon. The content type follows the file extension. A provider that returns false gives the page a 404, and one that throws gives it a 500.

```csharp
using System;
using System.IO;
using Sphere10.Framework.Windows.Forms.VisualRenderer;

public sealed class FolderResources : IVisualResourceProvider {
	private readonly string _folder;

	public FolderResources(string folder) => _folder = folder;

	public bool TryGetResource(string relativePath, out ReadOnlyMemory<byte> content) {
		var file = Path.Combine(_folder, relativePath);
		var found = File.Exists(file);
		content = found ? File.ReadAllBytes(file) : default;
		return found;
	}
}
```

### What the page may do

| Member | Default | Behavior |
|---|---|---|
| `OpenExternalLinks` | `true` | A link to an `http` or `https` address that the user follows opens in the default browser. The view never goes there itself. Override `OpenExternalLink` to open it another way. |
| `AllowExternalResources` | `false` | A request to any address outside the document is answered with 403, and the page carries a content security policy that says so, so nothing leaves the machine. |
| `AllowDevTools`, `AllowContextMenu` | `false` | The engine's developer tools and its own context menu are off. |
| `UserDataFolder` | `{UserDataDir}\{ProductName}\WebView2` | Where the engine keeps its profile. The tokens are resolved by `Tools.Text.FormatEx` when the engine starts, which needs a started Sphere10 Framework. Set a full path, or override `ResolveUserDataFolder`, to place it elsewhere. Views that share a folder share one browser process. |
| `MaxPostSize` | 32 MB | The largest content the page may post to a document that takes posts. A larger post is answered with 413 before it reaches the receiver. The size is above zero. |

Script runs, because themes and forms need it. Navigation by a script of the page, a posted form, a new window, a download and a permission request are all refused. The engine counts what a script run through `ExecuteScriptAsync` does as done by the user, so a web address such a script navigates to opens in the default browser.

### Take what the page posts

A document answers `GET` and `HEAD` and refuses everything else, unless it is given an `IVisualPostReceiver`. `WithPostReceiver` makes a document with the same page whose posts to an address below the document go to the receiver, with the path, the content type and the bytes. The receiver answers with a `VisualRendererResponse`, or with null for a path it does not take, which the page is told is not found. The view asks it on a thread-pool thread. The page is the host's own, but what it posts is what a person typed, so the receiver checks it as it would any input. A form that is posted by navigation is still refused with 405: a script of the page posts with `fetch` or `XMLHttpRequest`, as the forms script does. A post that the document's own page did not send, such as one from a frame of another site in a page that is allowed external content, is answered with 403. `VisualRendererDocument.IsPostFromDocument` is that check.

```csharp
var document = VisualRendererDocument.Render(page, options).WithPostReceiver(new SaveReceiver());
await _view.ShowAsync(document);

sealed class SaveReceiver : IVisualPostReceiver {
	public Task<VisualRendererResponse> ReceiveAsync(VisualRendererPost post, CancellationToken cancellationToken)
		=> Task.FromResult(post.RelativePath == "save" ? Store(post.ContentType, post.Content) : null);
}
```

### Operations on the shown document

| Member | Behavior |
|---|---|
| `PrintAsync(useSystemDialog)` | Opens the engine's print dialog, or the one of Windows, and completes when it is open. |
| `SavePdfAsync(path, landscape)` | Writes the document to a PDF file as the engine prints it, with background colours. |
| `CaptureAsync(fullPage)` | Returns a `Bitmap` of the visible part or of the whole page as the engine drew it, such as for an automated review of a screen. `Control.DrawToBitmap` does not draw the engine's content. |
| `ExecuteScriptAsync(script)` | Runs JavaScript in the document and returns its result as JSON. |
| `ZoomFactor`, `ZoomFactorChanged` | The magnification, where 1 is the actual size. |
| `EngineState`, `EngineProblem`, `EngineStateChanged` | Where the engine is in its life, and what is missing in words for the user when it is `Unavailable`. |
| `StartEngineAsync()` | Starts the engine before the first document, so that a host learns early whether it is available. |

The operations need a shown document and throw `InvalidOperationException` without one. Engine operations run one at a time in the order they were called. Disposing the view ends every awaited call with `OperationCanceledException`.

## Preview and print

`VisualPrintPreviewForm.ShowAsync` opens a modal preview and returns when the user closes it. The caption shows the title before the words Print Preview, and Save As PDF suggests the title as the file name.

```csharp
using Sphere10.Framework.Web.VisualRenderer;
using Sphere10.Framework.Windows.Forms.VisualRenderer;

var result = new HtmlRenderer().Render(page, new RenderOptions());
await VisualPrintPreviewForm.ShowAsync(this, "Service Report", result, new FolderResources(imagesFolder));
```

A host that configures the window creates it and shows it with `ShowModalAsync`:

```csharp
using var preview = new VisualPrintPreviewForm {
	DocumentTitle = "Service Report",
	Document = VisualRendererDocument.Render(page),
	LandscapePdf = true
};
preview.View.OpenExternalLinks = false;
await preview.ShowModalAsync(this);
```

The window opens at once and loads the document when it is on screen. Its commands are disabled until then, and each says in its tool tip what it waits for. When the engine is missing, the window shows what is missing in place of the document. Override `SelectPdfPath` to replace the file dialog of Save As PDF.

## Edit markup

Place a `PageMarkupEditor` or a `FormMarkupEditor` on a designer-authored screen like any other control. The text is on the left with its problems beneath it, and the preview is on the right. The preview follows the text `PreviewDelay` milliseconds after the author stops typing. Activating a problem moves the caret to its line and column.

```csharp
using Sphere10.Framework.Windows.Forms.VisualRenderer;

// Load a text, and offer texts to insert in the editor's Insert drop-down
_editor.MarkupText = layout.Markup;
_editor.Snippets = [
	new MarkupEditorSnippet("Heading", "<Heading level=\"2\">Title</Heading>"),
	new MarkupEditorSnippet("Customer name", "{Customer}")
];
_editor.MarkupChanged += () => _saveButton.Enabled = _editor.HasChanges;

// Save only a text without errors
await _editor.RefreshPreviewAsync();
if (!_editor.HasErrors) {
	layout.Markup = _editor.MarkupText;
	_editor.AcceptChanges();
}
```

| Member | Behavior |
|---|---|
| `MarkupText` | The text. Setting it loads a text, which becomes the accepted text and empties the undo history. Reading it returns the line breaks of the text that was last set. |
| `HasChanges`, `AcceptChanges()` | Whether the text differs from the accepted text, and making the current text the accepted one after saving it. |
| `MarkupChanged` | Raised after the text changed, by the author or by the host. |
| `Problems`, `HasErrors`, `ProblemsChanged` | The problems of the text as the last refresh found them. Await `RefreshPreviewAsync` to have those of the current text. |
| `RefreshPreviewAsync()` | Builds the preview now. It fails only when it is cancelled, since a build step that throws becomes an error in the list. |
| `IsPreviewCurrent` | Whether the preview shows the current text. A text that gives no document keeps the document the preview showed last. |
| `InsertText(text)`, `MoveCaret(line, column)`, `GoToProblem(problem)` | Edit at the caret and move it. An insertion can be undone. |
| `CaretLine`, `CaretColumn` | The place of the caret, counted from 1, which the status line shows. |
| `Snippets`, `InsertSnippet(snippet)` | The named texts of the Insert drop-down, and inserting one as the drop-down does. The command is absent while there are none. A snippet is laid out as the text around the caret: its further lines take the indent of the caret's line, and an element inserted before the first text of a line takes a line of its own (`MarkupEditorSnippet.LayOutAt`). `FormMarkupEditor` starts with `FormMarkupSnippets.All`. |
| `Undo()`, `Redo()`, `CanUndo`, `CanRedo` | The undo history of the text. |
| `ShowToolStrip` | Whether the editor shows its own tool strip with Insert, Undo, Redo and Refresh Preview. A host that offers these commands in its own tool bar sets it to false and calls the methods. |
| `Resources`, `View` | The provider of the files the preview refers to, and the view that shows the preview. |
| `ReadOnly` | Whether the author can only read the text. |

`PageMarkupEditor` reads the text with `VisualMarkup.Read` and draws the page with `HtmlRenderer`. A page is previewed whenever the reader returns one, so parts that were left out are listed as warnings and the rest is drawn. Set `MarkupOptions`, `RenderOptions` and `Themes` to read and draw as the product does. The blocks of a page that need preparing before they are drawn, as a form does, are prepared with the `VisualPagePreparer` of the started Sphere10 Framework or the one in `PagePreparer`, which reads `PrepareContext`.

`FormMarkupEditor` reads the text with `FormInspector.Inspect`, prepares a form without errors with `FormPreparer` and draws it with the forms runtime, so that the author can fill it in and see its rules work. The previewed form has no address to send to, so what the author enters goes nowhere. A form with errors is not drawn. The editor takes its `FormPreparer` from the started Sphere10 Framework, where `AddFormServices` or `UseFormServices` registers it, or from its `Preparer` property.

Both editors draw with the catalog in `Themes`. Without one they use the theme provider chain of the started Sphere10 Framework, which a host composes by adding the visual renderer's module. A host that sets no catalog and leaves the module out gets no preview, and the problems list says that the themes are missing.

```csharp
Sphere10Framework.Instance
	.BuildWinFormsApplication()
	.AddModule<Sphere10.Framework.Web.VisualRenderer.ModuleConfiguration>()
	// The application's other modules
	.StartWinFormsApplication();
```

### Derive an editor

The editors are extended by overriding their steps, which run on a worker thread and never touch the editor's controls.

| Step | Declared by | Override it to |
|---|---|---|
| `BuildPreviewAsync(text, cancellationToken)` | `MarkupEditorBase` | Read a text of another kind and return the document to show and the problems to list. |
| `PreparePageAsync(page, problems, cancellationToken)` | `PageMarkupEditor` | Fill the page with sample data, add problems of the product's own rules, or return null to keep the last preview. |
| `CreateBindContext(form)` | `FormMarkupEditor` | Preview the form with sample values or tokens. |
| `CreatePage(form, view)` | `FormMarkupEditor` | Draw the form inside the product's own page layout. |

```csharp
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Sphere10.Framework;
using Sphere10.Framework.Web.VisualRenderer;
using Sphere10.Framework.Windows.Forms.VisualRenderer;

public class SampleDataPageEditor : PageMarkupEditor {
	protected override async Task<PageBase> PreparePageAsync(PageBase page, IList<MarkupEditorProblem> problems, CancellationToken cancellationToken) {
		// The preview shows a sample value in place of the tag, and says so
		problems.Add(new MarkupEditorProblem(LogLevel.Info, 0, 0, "The preview shows sample data."));
		return await base.PreparePageAsync(page with { Title = page.Title.Replace("{Customer}", "Ada Lovelace") }, problems, cancellationToken);
	}
}
```

## Design a form

`FormDesignerScreen` is an [application screen](../Sphere10.Framework.Windows.Forms/README.md) for one form. The product says where forms are kept by implementing `IFormDesignStore`, and what a form must satisfy to be stored is decided there: a refused design is an error result that says every reason.

```csharp
using System.Threading;
using System.Threading.Tasks;
using Sphere10.Framework;
using Sphere10.Framework.Windows.Forms.VisualRenderer;

public sealed class InspectionFormStore : IFormDesignStore {
	private readonly InspectionForms _forms;

	public InspectionFormStore(InspectionForms forms) => _forms = forms;

	// A design without a key is created, and one with a key replaces the design stored under it
	public Task<Result<FormDesign>> SaveAsync(FormDesign design, CancellationToken cancellationToken)
		=> Task.Run(() => _forms.Store(design), cancellationToken);

	// Revert reads the stored design again
	public Task<FormDesign> FetchAsync(FormDesign design, CancellationToken cancellationToken)
		=> Task.Run(() => _forms.Fetch((int)design.Key), cancellationToken);
}

// A new form, and a stored one, each in a screen of its own
host.ShowScreen(new FormDesignerScreen(new FormDesign("Site Check", string.Empty, markup), store));
host.ShowScreen(new FormDesignerScreen(stored, store) { NameMaxLength = 100, DescriptionMaxLength = 500 });
```

Each item of an Insert menu shows the symbol of its snippet, a character of Segoe MDL2 Assets given in `MarkupEditorSnippet.Symbol`. The snippets of `FormMarkupSnippets` have one each. A product that has its own images overrides the screen's `GetSnippetImage(snippet, pixelSize)`.

A product whose screen lists its forms hosts a `FormDesignerView` under the list instead of opening a screen for each form. The view has no commands. The screen offers them in its own tool bar and calls the view:

```csharp
// One view under the list, with the product's editor and store
var designer = new FormDesignerView(new FormMarkupEditor()) { Store = store, Dock = DockStyle.Fill };
designer.Editor.ShowToolStrip = false;
designer.DesignChanged += () => saveButton.Enabled = designer.HasChanges && !designer.Editor.HasErrors;

// The selected form. ShowDesign drops what was typed in the form before, so ask about IsEdited first
if (!designer.IsEdited || await ConfirmDiscardAsync())
	designer.ShowDesign(selected);

// The commands of the screen's tool bar
var stored = await designer.SaveFormAsync();
await designer.RevertFormAsync();
await designer.PrintPreviewAsync();
```

`DesignChanged` is the view's own announcement: another design is shown, a design was saved or reverted, something is typed, or the editor found the text's problems. `StateChanged`, which the view has as every `UserControlEx` has it, reports only what the person edits, so a parent that follows its controls for changes is not marked changed by a design it shows.

The screen's commands are on its tool bar and in the application's menus. Its caption is the form's name, with an asterisk while something is not saved. `HasUnsavedChanges` is true once the name, the description or the text differs from the design as it was last saved, read or given, so the host asks to save or discard before it closes the designer, and Save in that question stores through the store. A product looks among the host's screens for the designer of a stored form by `Design` before it opens another, since two designs are the same when their keys are equal. A third constructor takes the product's own `FormMarkupEditor`, set up with its snippets, themes and preparer. Override `GetCommandImage` to give the commands the product's images.

## Show a filled-in form

`FormValuesView` draws a form from its text with the values someone entered, by default as answers to read: nothing can be typed or sent, and a choice shows the text of its option. A product that keeps the text a form was filled in under shows the answers under the questions that were asked. A file field shows words alone ("Signed" and its moment for a signature) until the host names the stored files: the overloads of `ShowAsync` and `RenderAsync` that take a `FormViewOptions` draw a signature as its drawing and any other file as a link, at the relative address `FileUrl` gives each (`"files/{Value}.png"`, where `{Value}` is the file's key), and the resource provider passed with them serves those addresses before the control's own `Resources`. A signature's moment is stated in UTC unless the options give the reader's zone (`TimeZone = TimeZoneInfo.Local`), which a desktop application knows.

```csharp
using Sphere10.Framework.Data.Forms;
using Sphere10.Framework.Windows.Forms.VisualRenderer;

await _formView.ShowAsync(filled.FormText, values);

// The same drawing as a document, such as for the print preview window
var document = await _formView.RenderAsync(filled.FormText, values);
await VisualPrintPreviewForm.ShowAsync(this, filled.Name, document);
```

`MarkupOptions`, `RenderOptions`, `Themes`, `Preparer` and `Resources` are set before a form is shown, as for the editors. `RenderAsync` reads none of the control's controls, so it may be called on a worker thread.

## Fill in a form

`FormFillView` shows a form for a person to fill in and send inside the application, with the checks, the files and the signature box a web page gives it. The form is sent to the control and to nowhere else. The host passes an `IFormFillReceiver` with the form: it gets a `FormSubmitRequest` with the form's name, the values by field identifier, the files (a signature is the file of its field) and the moment the form was drawn, on a thread-pool thread. It checks and keeps what was sent, usually through `FormProcessor`, and answers with a `FormFillReply`. A refusal goes back to the page, which shows each message at its field and keeps what was typed. An accepted form shows the reply's message, or the form's own closing words, in place of the form, and the control raises `Accepted` on the UI thread: that of its own window, or that of the application's most recent open window while the control has none because another view shows its page.

```csharp
using Sphere10.Framework.Data.Forms;
using Sphere10.Framework.Windows.Forms.VisualRenderer;

// Values the host knows already are in the form when it opens
await _fillView.ShowAsync(formText, new FormValues { ["Customer"] = customer.Name }, new DocketReceiver(_processor));
_fillView.Accepted += request => Close();
// A receiver that throws answers the page as a server that failed, and the host learns why here
_fillView.SubmitFailed += error => _statusLabel.Text = error.Message;

sealed class DocketReceiver(FormProcessor processor) : IFormFillReceiver {
	public async Task<FormFillReply> SubmitAsync(FormSubmitRequest request, CancellationToken cancellationToken)
		=> FormFillReply.From(await processor.SubmitAsync(request, cancellationToken), "Thank you. The docket is recorded.");
}
```

The streams of the request's files are over the bytes of the post, so the receiver reads them before it completes. `RenderAsync` draws the same form as a document, for a host that shows it in a view of its own. A host that reads a post itself, such as behind its own `IVisualPostReceiver`, reads the forms script's JSON or multipart post with `FormPostReader.TryRead`. The settings are those of `FormValuesView`.

## Build from source

From the repository root on Windows:

```powershell
dotnet build src/Sphere10.Framework.Windows.Forms.VisualRenderer/Sphere10.Framework.Windows.Forms.VisualRenderer.csproj -c Release -p:BuildRevision=0
dotnet test tests/Sphere10.Framework.Windows.Forms.VisualRenderer.Tests/Sphere10.Framework.Windows.Forms.VisualRenderer.Tests.csproj -p:BuildRevision=0
```

`-p:BuildRevision=0` keeps a development build from taking the next local build number. The [root README](../../README.md#building-and-publishing-packages) explains build numbering. The tests need an interactive desktop, keep their windows off screen and give each run its own WebView2 data folder below `TEMP`. The tests that need the engine are ignored on a machine without the WebView2 Runtime, and the [test project README](../../tests/Sphere10.Framework.Windows.Forms.VisualRenderer.Tests/README.md) lists the fixtures. [`Directory.Packages.props`](../../Directory.Packages.props) sets the version of `Microsoft.Web.WebView2`.

## Related documentation

- [Visual renderer](../Sphere10.Framework.Web.VisualRenderer/README.md) for the page model, the markup, the themes and `RenderOptions`.
- [Data forms](../Sphere10.Framework.Data/Forms/README.md) for form markup and `FormInspector`, and the
  [Visual Renderer](../Sphere10.Framework.Web.VisualRenderer/README.md) for `FormPreparer` and `AddFormServices`.
- [Windows Forms library](../Sphere10.Framework.Windows.Forms/README.md) for `UserControlEx`, `FormEx` and the async dialog helpers.
- [Designer-editable WinForms UI](../../docs/guidelines/patterns/winforms-designer.md).

## License and author

**License**: [MIT License](../../LICENSE)

**Author**: Herman Schoenfeld (sphere10.com)

**Copyright**: © 2018-Present Herman Schoenfeld. All rights reserved.
