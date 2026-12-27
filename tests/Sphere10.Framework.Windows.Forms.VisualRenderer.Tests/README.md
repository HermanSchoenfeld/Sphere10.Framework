# Sphere10.Framework.Windows.Forms.VisualRenderer.Tests

NUnit tests for the [visual renderer hosts for Windows Forms](../../src/Sphere10.Framework.Windows.Forms.VisualRenderer/README.md). They check what a document answers to the browser engine without an engine, and they run the view, the print preview window and the markup editors in windows that stay off the desktop, with the real Microsoft Edge WebView2 engine where a test needs one.

## Run the tests

Run these commands from the repository root. `dotnet test` restores and builds the referenced projects first. `BuildRevision=0` supplies an explicit local build revision.

```powershell
dotnet test tests/Sphere10.Framework.Windows.Forms.VisualRenderer.Tests/Sphere10.Framework.Windows.Forms.VisualRenderer.Tests.csproj -c Release -p:BuildRevision=0
```

Run the tests that need no browser engine and no window:

```powershell
dotnet test tests/Sphere10.Framework.Windows.Forms.VisualRenderer.Tests/Sphere10.Framework.Windows.Forms.VisualRenderer.Tests.csproj -c Release -p:BuildRevision=0 --filter "FullyQualifiedName~VisualRendererDocumentTests"
```

## Requirements

- Windows with an interactive desktop. The windows are placed outside every display, never take the keyboard and are closed by the test that opened them. No test sends keyboard or mouse input or uses the clipboard.
- The Microsoft Edge WebView2 Runtime for the tests that show a document. On a machine without it those tests are ignored with that reason, and the others run.
- Write access to the temporary folder. Each test process keeps the engine's data in `webview2-<process id>` and the PDF files and pictures its tests write in `output-<process id>`, both below `TEMP`. Each target framework runs in a process of its own, so none shares a browser process with another.
- No network beyond the loopback address. Every page is served from memory, and the addresses outside it that a page asks for end in `.invalid`. One test starts a listener on `127.0.0.1` to show that a host can allow resources from outside.

## Contents

### Project root

| File | Purpose |
| --- | --- |
| [VisualRendererDocumentTests](VisualRendererDocumentTests.cs) | What a document answers to a request: the page, its assets, the host's provider, the content types, the methods and addresses it refuses, and which links the view may hand on. |
| [VisualRendererViewTests](VisualRendererViewTests.cs) | The view with the real engine: showing pages, render results and HTML, resources from a provider, what a page is refused, links, PDF, capture, script, zoom, an engine that cannot start and disposal. |
| [VisualPrintPreviewFormTests](VisualPrintPreviewFormTests.cs) | The print preview window as a modal dialog: its caption, its commands before and after the document has loaded, Save As PDF, zoom and how it ends. |
| [MarkupEditorTests](MarkupEditorTests.cs) | What every markup editor does over a sample build step: text and changes, line breaks, insertion and snippets, undo, the caret, the problems list, the debounced preview and what the preview keeps. |
| [PageMarkupEditorTests](PageMarkupEditorTests.cs) | The page editor's build step, its problems at their lines and columns, and the step a derived editor overrides. |
| [FormMarkupEditorTests](FormMarkupEditorTests.cs) | The form editor's build step over markup and JSON, a form with errors, the missing preparer, the steps a derived editor overrides, and filling the previewed form in. |
| [MarkupEditorSnippetTests](MarkupEditorSnippetTests.cs) | How a snippet is laid out at a caret: the indent of its further lines, an element's own line, and a snippet put inside a line. |
| [FormMarkupSnippetsTests](FormMarkupSnippetsTests.cs) | The form snippets: one per kind of field, each reading without a problem inside a section. |
| [FormDesignerScreenTests](FormDesignerScreenTests.cs) | The form designer over a recording store: saving, a refused design, reverting, the caption, the commands and the close question. |
| [FormDesignerViewTests](FormDesignerViewTests.cs) | The designer as a control: what it holds of a new, a stored and a changed design, its announcement, saving, a refused save, reverting, and showing another design. |
| [FormFillViewTests](FormFillViewTests.cs) | A form to fill in: what is sent reaches the receiver, an accepted, a refused and a failed sending, and the form filled in and sent in the real engine. |
| [FormPostReaderTests](FormPostReaderTests.cs) | Reading what the forms script posts: JSON, multipart with files, boundaries, and what is refused. |
| [FormValuesViewTests](FormValuesViewTests.cs) | A form drawn with entered values as answers to read, from markup and JSON, and as a document. |
| [DesignerCompatibilityTests](DesignerCompatibilityTests.cs) | Each control and the window load as the root of a design surface, and their designer files keep the generated shape. |
| [VisualRendererTestHost](VisualRendererTestHost.cs) | The message loop around a test, the off-screen owner window, the engine's data folder and the output folder. |
| [RecordingResources](RecordingResources.cs) | A resource provider over a dictionary that records what it is asked for. |
| [NoUiExceptionDialogsAttribute](NoUiExceptionDialogsAttribute.cs) | Fails a test with an exception that escaped a UI thread, in place of the Windows Forms error dialog. |
| [NativeTestEnvironment](NativeTestEnvironment.cs) | Enables visual styles before any fixture creates a control. |
