<!-- Copyright (c) Herman Schoenfeld 2018 - Present. Author: Herman Schoenfeld. Distributed under the MIT software license; see LICENSE. -->

# Sphere10.Framework.Web.VisualRenderer

Build a visual document in C# and render it to HTML or plain text. This [MIT-licensed](../../LICENSE) library is part of Sphere10 Framework. It targets Framework's supported .NET versions and runs independently of the core Framework assembly, Notion, LocalNotion repositories and AngleSharp. Theme asset hashes use BCL hex conversion to preserve that dependency boundary.

Templates and their defaults are packaged into one embedded ZIP at build time. In online mode, the built-in themes use absolute CDN URLs for stylesheets, scripts, and supporting assets. You can display the resulting HTML string in an embedded browser without deploying a themes folder or hosting asset files.

## Object model

The model separates pages and blocks (`Node`), the inline elements of text (`Inline`) and the values of a database record (`VisualValue`). Applications construct these records directly, project their source data into them or read them from [markup](#write-a-page-in-markup). Ordered arrays describe the content; links, media URLs and reference labels are resolved before rendering.

```mermaid
classDiagram
    direction TB
    class Node {
        <<abstract>>
        string Id
        string SourceId
        string PlainText
    }
    class PageBase {
        <<abstract>>
        string Title
        NavBar NavBar
        Header Header
        Footer Footer
    }
    class Page {
        Block[] Children
    }
    class Block {
        <<abstract>>
    }
    class Container {
        <<abstract>>
        Block[] Children
    }
    class TextBlock {
        <<abstract>>
        object[] Content
        Color Color
    }
    class Inline {
        <<abstract>>
        string PlainText
    }
    class VisualValue {
        <<abstract>>
        string Property
    }
    Node <|-- PageBase
    PageBase <|-- Page
    Node <|-- Block
    Block <|-- Container
    Container <|-- TextBlock
    TextBlock <|-- Paragraph
    Block <|-- Bookmark
    Block <|-- Database
    Node <|-- Record
    Page o-- "0..*" Block : Children
    Container o-- "0..*" Block : Children
    TextBlock o-- "0..*" Inline : Content, between strings
    Inline <|-- InlineContainer
    InlineContainer <|-- Bold
    InlineContainer <|-- Link
    Database o-- "0..*" Record : Records
    Record o-- "0..*" VisualValue : Values
```

This overview shows representative types. A page derives from `PageBase`, which holds its details, themes and tokens and an optional navigation bar, header and footer; `Page`, `SectionedPage`, `ArticlesPage`, `LibraryPage` and `GalleryPage` are the kinds of page. Every block derives from `Block`, and a block that holds blocks from `Container`. The text of a paragraph, heading, quote, callout, to-do or list item is its `Content`: strings and inline elements in order, where `Bold`, `Italic`, `Underline`, `Strikethrough`, `Code`, `Highlight` and `Link` hold the text they style. Lists, tables and databases use their own typed collections. `Inline` and `VisualValue` are separate hierarchies, rather than child nodes. The [full object-model reference](../../docs/visual-renderer/object-model.md) documents every model type, its fields and relationships, plus the renderer, theme and output contracts.

## Rendering flow

Both renderers accept the same visual model and `RenderOptions`. `HtmlRenderer` applies themes and returns HTML with any in-memory assets; `TextRenderer` returns a string without applying HTML themes. `RenderSnippet` accepts an individual block instead of a complete page.

```mermaid
flowchart TB
    Source["Application, source adapter<br/>or VisualMarkup.Read"] --> Model["Page or another PageBase"]
    Model --> Html["HtmlRenderer"]
    Model --> Text["TextRenderer"]
    Themes["ThemeCatalog<br/>theme provider chain and optional overrides"] --> Html
    Html --> Result["HtmlRenderResult<br/>Html and Assets"]
    Text --> Plain["string<br/>plain text"]
    Result --> Host["Application host<br/>display, serve or export"]
    Plain --> Host
```

The application owns source access and output delivery. Rendering performs no Notion lookups, network downloads or output-file writes. The [rendering guide](../../docs/visual-renderer/renderer.md) explains invocation and consumer integration; the [theme guide](../../docs/visual-renderer/renderer-themes.md) covers snapshots, inheritance, overrides and online/offline assets.

## Installation

Install from the NuGet feed containing the package:

```shell
dotnet add package Sphere10.Framework.Web.VisualRenderer
```

To take a development build of the next release:

```shell
dotnet add package Sphere10.Framework.Web.VisualRenderer --prerelease
```

This package takes part in the Framework-wide CI channel, whose versions are
`<VersionPrefix>-ci.*`, and in the exact alpha, RC and stable tag releases. Its version and internal dependencies match
the other Framework packages. See [NuGet channels and publishing](../../docs/nuget-publishing.md).

To build and consume a local package from this repository, see [Pack and publish the package](#pack-and-publish-the-package).

## Render a visual document to an HTML string

Start the Sphere10 Framework with the renderer's module, which holds the themes, then create the renderer, choose online assets, and build
the page directly:

```csharp
using Sphere10.Framework.Application;
using Sphere10.Framework.Web.VisualRenderer;

using var framework = Sphere10Framework.Instance.Build().AddModule<ModuleConfiguration>().Start();
var renderer = new HtmlRenderer();
var options = new RenderOptions {
	Themes = ["default"],
	Mode = RenderMode.ReadOnly,
	Environment = RenderEnvironment.Online
};
var page = new Page {
	Title = "A document built in C#",
	Description = "Rendered directly from the visual object model.",
	Icon = "📄",
	Children = [
		new Heading {
			Level = 1,
			Content = ["Welcome"]
		},
		new Paragraph {
			Content = [
				"This page was built from ",
				new Bold { Content = ["typed C# objects"] },
				". Its styles and scripts load from online CDNs."
			]
		},
		new NumberedList {
			Items = [
				new ListItem { Content = ["Build a Page."] },
				new ListItem { Content = ["Render it to an HTML string."] },
				new ListItem { Content = ["Display the string in your browser control."] }
			]
		},
		new Callout {
			Icon = "💡",
			Content = ["No Notion connection or local theme files are required."]
		},
		new CodeBlock {
			Language = CodeLanguage.CSharp,
			Code = "Console.WriteLine(\"Hello from the visual model!\");"
		},
		new EquationBlock { Expression = "x^2 + y^2 = z^2" }
	]
};
var html = renderer.Render(page, options).Html;
```

The same page in markup, read with `VisualMarkup.Read`, gives the same model:

```csharp
var page = (Page)VisualMarkup.Read("""
	<Page title="A document built in C#" description="Rendered directly from the visual object model." icon="📄">
	  <Heading level="1">Welcome</Heading>
	  <Paragraph>This page was built from <Bold>typed C# objects</Bold>. Its styles and scripts load from online CDNs.</Paragraph>
	  <NumberedList>
	    <ListItem>Build a Page.</ListItem>
	    <ListItem>Render it to an HTML string.</ListItem>
	    <ListItem>Display the string in your browser control.</ListItem>
	  </NumberedList>
	  <Callout icon="💡">No Notion connection or local theme files are required.</Callout>
	  <CodeBlock language="CSharp">Console.WriteLine("Hello from the visual model!");</CodeBlock>
	  <EquationBlock>x^2 + y^2 = z^2</EquationBlock>
	</Page>
	""", VisualMarkupOptions.Full).Root;
```

The value of `html` is:

```html
<html lang="en">
<head>
    <meta charset="UTF-8">
    <meta http-equiv="X-UA-Compatible" content="IE=edge">
    <meta name="viewport" content="width=device-width, initial-scale=1.0">
    <meta name="description" content="Rendered directly from the visual object model." />
    <meta name="keywords" content="" />
    <meta name="author" content="" />
    <link rel="stylesheet" href="https://cdn.jsdelivr.net/gh/sphere10/cdn/local-notion/themes/default/resources/bootstrap/bootstrap.min.css" />
    <link rel="stylesheet" href="https://cdn.jsdelivr.net/gh/sphere10/cdn/local-notion/themes/default/resources/datatables/datatables.min.css" />
    <link rel="stylesheet" href="https://cdn.jsdelivr.net/gh/sphere10/cdn/local-notion/themes/default/resources/prism/prism.css" />
    <link rel="stylesheet" href="https://cdn.jsdelivr.net/gh/sphere10/cdn/local-notion/themes/default/resources/local-notion/css/ln.css" />
    <link rel="stylesheet" href="https://cdn.jsdelivr.net/gh/sphere10/cdn/local-notion/themes/default/resources/local-notion/css/readonly.css" />
    <title>A document built in C#</title>
</head>

<body class="ln-page-wide">
    <main>
        <section id="visual_1" class="ln-page-content pb-5  ln-color-">

    <div id="" class="container mx-auto mx-5">
        <span class="bottom-0" style="font-size: 5rem;">&#128196;</span>
        <h1 id="page-title" data-toc-skip class="mt-5 mb-1 mb-md-3 ln-color- ">A document built in C#</h1>

        <div class="ln-block-children ln-page-children">
            <h1 id="visual_2" class="fs-2 mb-3 ln-color-default">Welcome</h1><p id="visual_3" class="ln-color-default ">
    This page was built from <b>typed C# objects</b>. Its styles and scripts load from online CDNs.
    <div class="ln-block-children ln-paragraph-children">

    </div>
</p>
<ol start="1" id="visual_7" class="ln-color-default ">
    <li id="visual_4" class="mb-1 p-1 ln-color-default">
    Build a Page.
    <div class="ln-block-children ln-numbered-list-item-children">

    </div>
</li><li id="visual_5" class="mb-1 p-1 ln-color-default">
    Render it to an HTML string.
    <div class="ln-block-children ln-numbered-list-item-children">

    </div>
</li><li id="visual_6" class="mb-1 p-1 ln-color-default">
    Display the string in your browser control.
    <div class="ln-block-children ln-numbered-list-item-children">

    </div>
</li>
</ol><div id="visual_8" class="p-3 rounded mb-2 ln-color-default ">
    <div class="d-flex flex-row">
        <span class="px-2"><span class="ln-icon-emoji">&#128161;</span></span>
        <span class="px-1 align-items-stretch">No Notion connection or local theme files are required.</span>
    </div>
    <div class="ln-callout-children">

    </div>
</div><pre id="visual_9">
<code class="language-csharp">
Console.WriteLine(&quot;Hello from the visual model!&quot;);
</code>
</pre><div id="visual_10" class="row mb-4 ln-color- ">
    <div class="col-md-12 text-center">
        \( x^2 + y^2 = z^2 \)
    </div>
</div>
        </div>
    </div>
</section>
    </main>
    <script src="https://cdn.jsdelivr.net/gh/sphere10/cdn/local-notion/themes/default/resources/jquery/jquery-3.7.1.min.js"></script>
    <script src="https://cdn.jsdelivr.net/gh/sphere10/cdn/local-notion/themes/default/resources/bootstrap/bootstrap.bundle.min.js"></script>
    <script src="https://cdn.jsdelivr.net/gh/sphere10/cdn/local-notion/themes/default/resources/local-notion/js/ln.js"></script>
    <script async src="https://cdn.jsdelivr.net/gh/sphere10/cdn/local-notion/themes/default/resources/datatables/datatables.min.js"></script>
    <script async id="MathJax-script" src="https://cdn.jsdelivr.net/gh/sphere10/cdn/local-notion/themes/default/resources/mathjax/es5/tex-mml-chtml.js"></script>
    <script async src="https://cdn.jsdelivr.net/gh/sphere10/cdn/local-notion/themes/default/resources/prism/prism.js"></script>
    <script async src="https://cdn.jsdelivr.net/gh/sphere10/cdn/local-notion/themes/default/resources/x/widgets.js" charset="utf-8"></script>
</body>
</html>

```

This example exports no local assets. Rendering itself performs no network requests or file writes. The browser needs network access to load the CDN dependencies and JavaScript enabled for features such as syntax highlighting and equations.

The `Environment = RenderEnvironment.Online` setting is explicit: the default environment is offline. A theme that an application adds through its own provider, such as a website's site frame, inherits the built-in assets, and they retain their owning theme's CDN URLs. Content image and link URLs are supplied by your application and should be absolute URLs when displaying a string without a base address.

## Add a header and a footer to a page

The renderer writes nothing about the program that called it. `RenderOptions.DocumentHeader` and `RenderOptions.DocumentFooter` are HTML that a rendered page begins and ends with, inserted as given, each on a line of its own. The header goes after the `<!DOCTYPE html>` declaration, which stays first so the browser keeps the page's document mode. A fragment (a page with `Frame = false`) gets neither. Local Notion uses them for a comment that names the program and version that wrote the page, and one that identifies the Notion page it came from.

```csharp
var framed = renderer.Render(page, options with {
	DocumentHeader = "<!-- Generated by My App 1.0 -->",
	DocumentFooter = $"<!-- Source: {page.SourceId} -->"
}).Html;
```

## Render individual blocks as HTML snippets

Use `RenderSnippet` with an individual visual block. These examples reuse `renderer` and `options` from above.

`CodeLanguage.Mermaid` renders diagram code as SVG in the browser, with a **Diagram source** disclosure and per-diagram error handling. Serve the returned runtime assets even in online mode; these pinned resources do not depend on a separately published CDN path. See [Mermaid diagrams](../../docs/visual-renderer/mermaid.md) for document/snippet examples, asset delivery and host integration.

### Callout

```csharp
var callout = new Callout {
	Icon = "💡",
	Content = ["Remember to save your work."]
};
var calloutHtml = renderer.RenderSnippet(callout, options).Html;
```

In markup the callout is `<Callout icon="💡">Remember to save your work.</Callout>`.

The actual value of `calloutHtml` is:

```html
<div id="visual_1" class="p-3 rounded mb-2 ln-color-default ">
    <div class="d-flex flex-row">
        <span class="px-2"><span class="ln-icon-emoji">&#128161;</span></span>
        <span class="px-1 align-items-stretch">Remember to save your work.</span>
    </div>
    <div class="ln-callout-children">

    </div>
</div>
```

### To-do

```csharp
var toDo = new ToDo {
	Checked = true,
	Content = ["Publish the release notes."]
};
var toDoHtml = renderer.RenderSnippet(toDo, options).Html;
```

In markup the to-do is `<ToDo checked="true">Publish the release notes.</ToDo>`.

The actual value of `toDoHtml` is:

```html
<div id="visual_1" class="px-2 ln-color-default ">
    <input class="form-check-input me-1" type="checkbox" value="" onclick="return false;" checked> Publish the release notes.
    <div class="ln-block-children ln-toggle-children">

    </div>
</div>
```

Snippets contain only the block markup, including any child blocks. Insert them into a page that already loads the selected theme's stylesheets and scripts, such as the full page above. `RenderSnippet` also accepts a `Page`, which it renders without its frame or title, and any other page, which it renders without its frame. `TextRenderer` exposes the same method for plain-text snippets.

## Show a database through views

A `Database` without views renders as one table. Give it `Views` to show the same rows as a table, a list, a gallery of cards, a board, a calendar, a timeline, a chart, a map, a form or a dashboard of other views. Several views render as a tab strip. The caller prepares which rows each view and group shows and the figures of a chart; the renderer never filters, sorts or counts.

```csharp
var database = new Database {
	Title = "Projects",
	Properties = [
		new Property { Key = "name", Label = "Name", Type = "title" },
		new Property { Key = "status", Label = "Status", Type = "status" },
		new Property { Key = "dates", Label = "Dates", Type = "date" }
	],
	Records = [
		new Record {
			Key = "bridge",
			Title = "Harbour bridge inspection",
			Url = "/projects/bridge",
			Values = [
				new TextValue { Content = ["Harbour bridge inspection"] },
				new ChoiceValue { Choices = [new Choice { Label = "Done", Color = Color.Green }] },
				new DateValue { Date = new Date { Start = new DateTimeOffset(2026, 11, 6, 0, 0, 0, TimeSpan.Zero), Time = false } }
			]
		}
	],
	Views = [
		new View { Key = "all", Name = "All projects", Layout = ViewLayout.Table },
		new View {
			Key = "board",
			Name = "Board",
			Layout = ViewLayout.Board,
			Columns = [new ViewColumn { Key = "name" }, new ViewColumn { Key = "dates" }],
			Groups = [new ViewGroup { Label = "Done", Color = Color.Green, Rows = ["bridge"] }]
		},
		new View { Key = "calendar", Name = "Calendar", Layout = ViewLayout.Calendar, DateColumn = "dates" }
	]
};
var databaseHtml = renderer.RenderSnippet(database, options).Html;
```

A record's values that name no property follow the order of the properties, as here; a value may instead name its property by key. The same database in markup, where each value names its property:

```xml
<Database title="Projects">
  <Properties>
    <Property key="name" label="Name" type="title" />
    <Property key="status" label="Status" type="status" />
    <Property key="dates" label="Dates" type="date" />
  </Properties>
  <Record key="bridge" title="Harbour bridge inspection" url="/projects/bridge">
    <TextValue property="name">Harbour bridge inspection</TextValue>
    <ChoiceValue property="status"><Choice color="Green">Done</Choice></ChoiceValue>
    <DateValue property="dates"><Date start="2026-11-06T00:00:00+00:00" time="false" /></DateValue>
  </Record>
  <Views>
    <View key="all" name="All projects" layout="Table" />
    <View key="board" name="Board" layout="Board">
      <Columns><Column key="name" /><Column key="dates" /></Columns>
      <Groups><Group label="Done" color="Green" rows="bridge" /></Groups>
    </View>
    <View key="calendar" name="Calendar" layout="Calendar" dateColumn="dates" />
  </Views>
</Database>
```

`Database` is read only with `VisualMarkupOptions.Full`.

Calendars, timelines, charts and maps are drawn in the browser by FullCalendar, Frappe Gantt, Chart.js and Leaflet, which ship in the `default` theme and load only when a view that needs one is shown. Every view also has a readable form that needs no script. See [database views](../../docs/visual-renderer/database-views.md) for each layout, the card template and its tokens, the libraries and the map tile tokens.

## Write a page in markup

The model has a markup in which each element is the class of the same name, each plain property an attribute in camel case, and text holds inline elements in order. `VisualMarkup.Read` reads it into the model and names each problem with its line and column in `VisualMarkupResult.Problems`; `VisualMarkup.Write` and `WriteContent` write a page, or blocks without a root, back. Markup without a page at its root is content, read into a `Page` made for it (`VisualMarkupResult.IsImplicit`).

```csharp
var read = VisualMarkup.Read("""
	<Page title="Contact us">
	  <Heading level="2">Talk to us</Heading>
	  <Paragraph>We reply within <Bold>one working day</Bold>. See <Link url="https://example.com/faq">the FAQ</Link>.</Paragraph>
	</Page>
	""", VisualMarkupOptions.Safe);
if (!read.HasErrors)
	html = renderer.Render((Page)read.Root, options).Html;
```

`VisualMarkupOptions.Full` reads every element, for pages a product builds itself. `VisualMarkupOptions.Safe` is for markup that strangers write: it leaves out `Html`, `Template`, `Database` and `Embed`, refuses tokens and embedded pages, and lets a link go only to `http`, `https`, `mailto` or an anchor of the page. The classes live in [`Markup`](Markup).

## Draw a form

A form is the data model of the [forms](../Sphere10.Framework.Data/Forms/README.md) in `Sphere10.Framework.Data`, namespace `Sphere10.Framework.Data.Forms`, which reads, binds, checks, validates and stores it. That model is distinct from this renderer's visual model, even where the two look alike. The [`Forms`](Forms) folder, namespace `Sphere10.Framework.Web.VisualRenderer.Forms`, is where a form becomes something this renderer draws.

| Type | Purpose |
|---|---|
| `FormPreparer` | Binds a form and builds the `FormView` this renderer draws, a field becoming the view of its kind. It is the `IVisualNodePreparer` of `EmbeddedForm`, and a product overrides the build step of a kind to draw it differently |
| `FormContentMapper` | Maps the form's text, pictures, lists and rows of columns (`FormParagraph`, `FormImage`, `FormColumns` and the rest) and their inline elements to this renderer's blocks, with a virtual map for each kind |
| `FormContentWriter` | Fills the `{Field}` tokens of a form's `<Success>`, or of content such as an email body, with the answers and draws it as HTML or text. It takes a form's own content (`FormBlock`) and visual content (`Block`) alike |
| `EmbeddedForm` | The `<Form>` element of page markup: a `Block` that holds a `Form`, read and written by `FormMarkup`, whose problems `VisualMarkup.Read` reports at their places in the page |
| `FormViewOptions` | What only the host knows: the action, the source and file addresses, a submission's files and errors, the captcha and the receiver's state |
| `FormView` and the records in [`Forms/View`](Forms/View) | The view this renderer draws |

`AddFormServices` registers the data services of the forms (`AddFormDataServices`) and, with them, the mapper, the preparer (also as an `IVisualNodePreparer`), the content writer and the `VisualPagePreparer`. `AddFormProcessor` adds the shared `FormProcessor` for a host that registers the stores, and `UseFormServices` and `UseFormProcessor` do the same on a `Sphere10FrameworkBuilder`. Code that draws forms names `Sphere10.Framework.Data.Forms` and `Sphere10.Framework.Web.VisualRenderer.Forms`.

The page holds a real form with native constraints, and its runtime checks each field with the server's own rules and messages, keeps a draft and posts to the host's forms service. The same view draws stored answers read-only, and the text renderer writes them as `Label: answer` lines.

```csharp
var services = new ServiceCollection().AddFormServices().BuildServiceProvider();
var preparer = services.GetRequiredService<FormPreparer>();
var view = await preparer.PrepareAsync(
	FormMarkup.Read(formMarkup, FormMarkupOptions.Safe),
	new FormBindContext(),
	new FormViewOptions { Action = "https://forms.example.com/api/forms/v1/enquiry/submissions" }
);
var formHtml = renderer.RenderSnippet(view, options).Html;
```

A form inside a page is prepared with the page by `VisualPagePreparer`, which replaces each node that has a registered `IVisualNodePreparer`, so each `EmbeddedForm` becomes its view. Inside a `<Form>` the page markup holds only the form's own elements. An element the form does not have, such as a `Callout`, is left out and reported as a problem marked `LeftOut`, and a form that cannot be read at all leaves no page. A page with a form returns the forms runtime as assets in online mode too. See [forms](../../docs/visual-renderer/forms.md) for the modes, the view records, the runtime and the service contract.

## Sizes from the source

Images, videos, PDFs and embedded pages keep an authored `Width`, `Height`, `AspectRatio`, `Align` and `Span`; a page cover keeps its `CoverPosition`; layout columns share a row by their `Column.Width` ratios; and a simple table keeps the `Width` of each of its `Table.Columns`. All of them scale down on a narrow screen, a Theme's own size modifiers still win, and content without these members renders exactly as before. See [authored size and position](../../docs/visual-renderer/object-model.md#authored-size-and-position).

A page keeps how its author formatted the whole of it: `Page.Width` (`PageWidth.Full`, as wide as the window; `Normal`, the narrow column of a document; or `Default`, the width of the Theme), `SmallText` and `Font` (`PageFont.Serif` or `Mono`). The `default` Theme draws each, and a Theme that keeps one width for every page sets its `page_full_width` token to `off`. See [page format](../../docs/visual-renderer/renderer-themes.md#page-format).

## Display it in an embedded browser

Pass the `html` string from the full-page example to your browser. For example, in a WPF application with a WebView2 control named `webView`, call this on the UI thread after the control is loaded:

```csharp
await webView.EnsureCoreWebView2Async();
webView.NavigateToString(html);
```

The host application supplies its browser control; the renderer package has no dependency on WebView2. [`NavigateToString`](https://learn.microsoft.com/en-us/dotnet/api/microsoft.web.webview2.wpf.webview2.navigatetostring) displays a complete HTML string without writing an HTML file. WebView2 limits this API to 2 MB of HTML; larger documents can be served through the host application's HTTP or virtual-resource mechanism.

Other embedded browsers can use their equivalent HTML-string loading API. The example above requires no local asset server. Documents containing Mermaid also return runtime assets, which the host must serve or export.

## Optional template overrides and offline rendering

Editable templates and assets remain under `Themes/` in the source repository.
They are excluded from Visual Studio's ordinary project items; the C# theme
classes remain included. Use Show All Files or a file editor to browse the assets.
The [archive build target](build/EmbeddedThemes.targets) reads that folder directly,
excludes C# source, and creates `Themes.zip` in the intermediate build directory.
Design-time builds skip ZIP generation. The generated ZIP is not a source file.

`BuiltInThemeProvider` decompresses a theme with .NET `ZipArchive` when it is
first read; it does not expand every built-in resource at startup. It is the last
link of a chain of `IThemeProvider` links that the started Framework holds: an
application's module puts its own themes in front with `AddThemeProvider`, and
`new ThemeCatalog()` reads the whole chain. `ReadTheme(name)` returns a theme's
files to consumers that need to inspect or extract them; LocalNotion uses it to
install missing files without replacing existing overrides. See
[theme providers](../../docs/visual-renderer/renderer-themes.md#theme-providers).

Supply a theme directory when you want to override individual files:

```csharp
var renderer = new HtmlRenderer(new ThemeCatalog(new ThemeOptions {
	ThemesDirectory = "my-themes"
}));
```

If a file or the whole directory is absent, its embedded default is used. The renderer never creates that directory. Online asset links use the owning theme's configured `online_url`; local override files do not disable CDN resolution. Publish changed assets at the configured CDN URL, or use a custom theme without an online URL when those assets should be supplied by the host.

Set `ThemeHosting = ThemeHosting.Local` when the site serves all of its theme files itself. Online pages then load them from `AssetBaseUrl`, and `result.Assets` holds one bundle per theme, which the pages of the site share. See [hosting theme files with the site](../../docs/visual-renderer/renderer-themes.md#hosting-theme-files-with-the-site).

For offline rendering, use `RenderEnvironment.Offline`. The result contains an in-memory asset bundle in `result.Assets`. Serve each `RenderAsset.Content` at `RenderAsset.RelativePath` under `RenderOptions.AssetBaseUrl`, or export those files with the HTML. Plain text is also available through `new TextRenderer().Render(page)`.

## Pack and publish the package

Build and test from the Framework repository root:

```powershell
dotnet test tests/Sphere10.Framework.Web.VisualRenderer.Tests/Sphere10.Framework.Web.VisualRenderer.Tests.csproj -c Release -p:BuildRevision=0
dotnet pack src/Sphere10.Framework.Web.VisualRenderer/Sphere10.Framework.Web.VisualRenderer.csproj -c Release -p:BuildRevision=0 -o nuget-packages
```

Both Framework solutions include this project. `scripts/pack.ps1` packages the
whole Framework set; `scripts/publish.ps1` handles authorized publication. The
renderer shares Framework's version and local build counter. A local package is
not a published NuGet release. See [migration](../../docs/visual-renderer/migration.md)
for the namespace/package change and consumer configuration.

## Documentation and license

Usage docs live in [docs/visual-renderer](../../docs/visual-renderer). The visual
model may evolve for any consumer; Notion adapters remain in LocalNotion.
Start with the [object-model reference](../../docs/visual-renderer/object-model.md)
for the complete type catalogue and diagrams.

Read the [design and extension guide](../../docs/visual-renderer/design.md) to understand
the rendering pipeline, model and adapter boundaries, Theme resolution, resource
ownership, and how to change and test the library without breaking consumers.

Sphere10.Framework.Web.VisualRenderer is licensed under the [MIT License](../../LICENSE). You may
use, copy, modify, merge, publish, distribute, sublicense, and sell copies of
the software, subject to including the copyright notice and permission notice
in all copies or substantial portions of the Software.

Bundled third-party materials keep their own terms. See
[third-party notices](THIRD-PARTY-NOTICES.md). NuGet consumers also receive the
license and notices in `licenses/Sphere10.Framework.Web.VisualRenderer/` in build and publish
output.

Copyright (c) Herman Schoenfeld. MIT licensed.
