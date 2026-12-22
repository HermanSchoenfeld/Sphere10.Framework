# Embedded themes and output assets

`Sphere10.Framework.Web.VisualRenderer` embeds one ZIP containing the built-in theme templates, includes, configuration, and assets. Rendering decompresses the selected theme entries in memory and does not create or populate a theme directory.

The editable source files remain under the renderer project's `Themes/` folder,
excluded from Visual Studio's ordinary project items. The build target packages
them directly from disk, including hidden theme directories and `.config.json`
files, while excluding C# source. It preserves entry paths and content and keeps
the generated archive's timestamp when its bytes are unchanged. Design-time
builds skip archive generation. `BuiltInThemeProvider` reads that archive; each
`ReadTheme` call returns the theme's files as a dictionary of its own, so
concurrent readers share nothing.

## Theme providers

Themes come from a chain of responsibility of `IThemeProvider` links. A link answers `ReadTheme(name)` with the files of a theme it holds,
keyed by their paths in the theme, or passes the name to its `Next` link. The first link that holds a theme supplies the whole theme, so a
link in front can replace a theme of the links behind it. `GetThemeNames()` lists the themes of the whole chain. Derive a link from
`ThemeProviderBase`, which implements the chain, and supply `ReadOwnTheme` and `GetOwnThemeNames`.

The chain lives in the started Sphere10 Framework. The renderer's `ModuleConfiguration` registers `BuiltInThemeProvider` as the tail, and
every module behind it puts its own provider in front with `AddThemeProvider`, which wraps the chain registered before it:

```csharp
public class ModuleConfiguration : ModuleConfigurationBase {
	public override void RegisterComponents(IServiceCollection services)
		=> services.AddThemeProvider(next => new SiteThemeProvider(next));
}

using (Sphere10Framework.Instance
	.Build()
	.AddModule<Sphere10.Framework.Web.VisualRenderer.ModuleConfiguration>()
	.AddModule<ModuleConfiguration>()
	.Start()) {
	var result = new HtmlRenderer().Render(document, new RenderOptions { Themes = ["site"] });
}
```

Modules register in descending `Priority`; the renderer's module has the highest, so its built-in themes are always the tail. `new
ThemeCatalog()` and `new HtmlRenderer()` read the chain through `ThemeCatalog.FrameworkThemes` and throw `InvalidOperationException` when the
Framework is not started. A process that does not start the Framework passes the chain itself:

```csharp
var renderer = new HtmlRenderer(new ThemeCatalog(new BuiltInThemeProvider(), new ThemeOptions {
    ThemesDirectory = optionalOverrideDirectory
}));
var result = renderer.Render(document, new RenderOptions {
    Themes = ["default"],
    Environment = RenderEnvironment.Offline,
    AssetBaseUrl = "../render-assets"
});
```

## Overrides on disk

Omit `ThemesDirectory` to use the providers' themes alone. A configured directory need not exist. LocalNotion additionally deploys missing built-in files to its configured themes path, normally `.localnotion/themes`, on repository creation and opening. Existing files are preserved. This deployment belongs to Core; the standalone renderer does not perform it.

To override one file, create the corresponding named-theme path, for example `.localnotion/themes/default/paragraph.html`. The remaining files, including `.config.json`, fall back to the assembly. Empty files count as overrides. In the standalone renderer, removing an override reveals the embedded version on the next independent render or render batch. LocalNotion also restores that missing built-in file on its next repository open. A session keeps the bytes it read, so editing files during later renders cannot change an earlier result. `HtmlRenderer` calls `ThemeCatalog.CreateSnapshot()` per render; a catalog that is already a snapshot returns itself and reuses sessions for the same ordered themes, environment, mode and asset base URL. Pass `catalog.CreateSnapshot()` to the renderer when rendering a group of documents against one consistent set of overrides. Direct `CreateSession` calls on a catalog with a mutable override directory refresh independently.

A custom theme needs its own `.config.json` and can inherit a built-in theme:

```json
{
  "type": "html",
  "base": "default",
  "tokens": {
    "BrandName": { "offline": "Example", "online": "Example" }
  }
}
```

For each named theme, disk files override the matching embedded files. The first selected theme contributes its complete base chain, applied from the oldest base through the selected theme. Each later selected theme overlays only its own files and tokens, in selection order; its base chain is not applied again. An explicitly selected base later in the list therefore overrides earlier values with its own definitions. This preserves the original renderer's cascade: decorative themes can replace their specific includes without resetting earlier carousel, column, or typography templates. File origin never outranks these theme priorities.

The existing template selection order remains: mode folder plus environment variant, mode folder generic, root generic, root environment variant. In particular, `readonly/paragraph.html` is selected before `paragraph.html`.

Missing required templates, invalid configuration, unknown themes, and inheritance/include cycles report `ThemeException`; invalid override files are not silently ignored. File names and token names use ordinal comparison. Preserve their spelling across operating systems.

Previously extracted theme copies remain ordinary overrides. They can mask newer embedded defaults and corrected built-in template references. The library never deletes or rewrites them automatically.

Escape literal CSS and JavaScript braces inside templates and includes as `{{`
and `}}`. Single braces belong to template expressions. For example, a CSS
declaration block beginning with `color:` can otherwise be interpreted as the
existing `color` token with a format suffix. Check the rendered stylesheet and
script rather than validating only their unexpanded source. Ordinary resource
files are emitted as assets and do not need this template escaping.

Full-document root Page and database wrappers begin with `<!DOCTYPE html>` so HTML parsers select standards mode. Fragments (`Frame = false` or `RenderSnippet`) do not receive that document preamble. Existing extracted wrappers may predate this correction and continue to select quirks mode. A selected modifier can override `readonly/page.online.html` or `readonly/page.offline.html` through the normal template cascade while retaining the matching `{include://page.online.html}` or `{include://page.offline.html}` for the existing inner head/body composition; changing a shared `.root` override affects all documents using it.

## Editable mode

`RenderMode.Editable` renders the same page with its entities marked, so that a script on the page can find them. Each template is taken from the theme's `editable` folder. A block's mark is a wrapper with the identifier `editor-{object_id}` and the classes `ln-logical-entity`, `ln-logical-object`, `ln-logical-{object_type}` and `ln-logical-{type}`; text, icons and the parts of a page header or a property carry `ln-logical-entity` and a class of their own kind. The library supplies no editor script and does not save edits.

Every template of `.root` and `default` has a variant in `.root/editable`, and `EditableRenderingTests` fails for a new template without one. Before 29 November 2026 a missing variant rendered read-only without a message. The marks change neither the structure nor the text of the read-only page:

- Most variants put the mark around an include of the ordinary template, so a Theme's override of that template still applies.
- A wrapper cannot stand between a table, a list, a flex row or a tab group and its children, and some styles and scripts find an element through its parent. `table`, `table_row`, `table_header_row`, `table_cell`, `table_header_cell`, `database_row`, `database_row_cell`, `database_header_cell`, `breadcrumb_item`, `breadcrumb_item_disabled`, `tab`, `bookmark_image` and `icon_emoji` carry the mark on the element itself, and so do the parts of a [database view](database-views.md) that are children of a strip, a table, a list or a grid. A Theme that overrides one of these supplies its own `editable/` variant, or Editable mode renders the stock one.
- An inline's mark closes up to it. A line break or a space inside or after the wrapper shows as a gap in the text.
- `embedded_page` is a presentation slot around a reference. Its variant adds nothing, because the reference carries the mark.
- `header_cover` owns the variants of its title group and subtitle, because the group must stay a direct child of the cover.

Attributes take plain text, never a rendered caption, because a rendered caption is markup. Frames use `{caption_text}` for their `title`: the media's `Alt`, or its caption as plain text. An extracted override that still writes `title="{caption}"` keeps the old behavior until it is refreshed.

## Page covers and header heights

The default cover keeps its existing `35vh` height, `200px` minimum, centered background image and full-height Bootstrap title wrapper. Its native document subtitle retains the normal outside `page_subtitle.html` location. Cover presentation can be changed through the same ordered Theme composition used by other native headers; it does not require rewriting the shared cover stylesheet.

When a native Page has both a cover and an icon, `thumbnail_image_on_cover.html`
or `thumbnail_emoji_on_cover.html` centres the icon on the cover's bottom edge.
Half of the image's 124.32px box, or the emoji's 5rem line box, overlaps the cover;
the lower half remains in document flow to keep the following title and body
clear. No-cover icons use their ordinary fragments, and navigation themes retain
their separate icon composition. A modifier that inherits the stock overlap must
not redirect these on-cover slots to the ordinary no-cover fragments.

Select `header_cover` for a white, naturally sized title/optional Subtitle group centered with Bootstrap flex utilities. Its cover template owns a definite viewport height through `cover_height.inc`, defaulting to `35vh` to match the existing stock cover stylesheet. Select an existing size modifier after it: `header_tiny` supplies `15vh`, `header_small` supplies `25vh`, `header_large` supplies `75vh`, and `header_full` supplies `100vh`. The normal cover minimum height still applies. For example, `Themes = ["default", "header_cover", "header_large"]` composes the default page layout with a large centered cover, and a site theme from another provider composes with them the same way. The size modifiers retain their original `header_height.inc` classes for existing carousel Headers; the new cover include does not change that composition.

`header_cover` uses the supported configuration token `page_subtitle_placement` with offline/online values of `cover`. When an actual native cover and `TitleOnCover` are present, this opts the native document Subtitle into the cover group. The renderer supplies `{text}` and optional `{cover_subtitle}` to `page_cover_title.html`; the fragment `page_cover_subtitle.html` receives the rendered rich text as both `{subtitle}` and `{description}`. A missing or empty native Subtitle emits no fragment. The title stays centered by itself, while a title/Subtitle pair centers as one natural-height group and moves the title upward. Preserve `page-cover-title`, its `data-toc-skip` attribute and the Theme's cover-only lettering. Body headings and Typed content stay in the body; they are not inferred banner subtitles.

The renderer does not inspect rendered HTML or identify a Theme by name to decide this placement. Default and legacy Themes without the explicit token keep their outside subtitle. A Theme opting into cover placement owns the matching title/Subtitle fragments. Without an actual cover or when `TitleOnCover` is false, native subtitles remain outside even if that Theme is selected. `TitleOnCover` continues to suppress the normal body title without a native cover, because a parent CMS or custom frame may already own it.

Previously extracted files remain ordinary overrides and can mask newer built-in Theme files. Adopt the selected `header_cover` files and matching size include through the normal Theme installer when refreshing a deployment. Its markup and Bootstrap utilities work with the existing shared stylesheet; the default cover stylesheet and carousel height behavior remain unchanged. A local renderer update does not itself update an independently hosted asset URL.

`PageBase.CoverPosition` chooses the part of the cover image that shows, from its top (0) to its bottom (1). Both `page_cover.html` templates end the cover's style with `{cover_position}`, which is `;background-position:50% N%` for a position and nothing without one, so a cover without a position keeps the stylesheet's centring. A Theme that overrides `page_cover.html` keeps the token after its `background-image` to honour the position.

## Authored sizes and their tokens

Media, columns and tables keep the sizes that their model carries. The renderer passes them to the templates as attribute tokens that are empty when the model has no size, so the markup of unsized content is unchanged. A Theme that overrides one of these templates keeps the token to keep the sizes.

| Token | Templates | Content |
| --- | --- | --- |
| `{figure_attributes}` | `image`, `pdf`, `embed_video`, `embed_youtube`, `embed_vimeo`, `embed_rumble`, `embed_bitchute`, `embed_generic` | The `ln-media` alignment and span classes of the figure, and the `max-width` of a sized frame. |
| `{image_attributes}` | `image` | The `width` and `height` attributes and the `aspect-ratio` or `height` style of a sized image. |
| `{frame_attributes}` | The frame templates above | `--bs-aspect-ratio` for an authored height or proportion. |
| `{cover_position}` | `page_cover` | The `background-position` of a positioned cover. |
| `{cell_attributes}` | `table_cell`, `table_header_cell`, `database_header_cell`, `database_row_cell` | The width of a sized column. |
| `{row_attributes}` | `column_list_1` to `column_list_12` | The `data-ln-column-weights` mark and the `--ln-column-N` weights of columns with widths. |
| `{database_attributes}` | `database`, `database_table` | The marks of a table that shows a view. |

The `image_width_*`, `image_height_*` and `image_align_*` modifiers win over an authored width, height and alignment: the renderer leaves out the authored value when the selected Themes supply a non-empty `image_width.inc`, `image_height.inc` or `image_align.inc`.

Columns with widths render through the Theme's `column_list_N` template, whose row takes a `--ln-column-N` weight for each column from the `{row_attributes}` token. The stylesheet turns the weights into `flex-grow`, so the `columns_*` breakpoint modifiers, `columns_middle` and the `animate_columns_*` modifiers apply as they do to columns without widths, and the columns stack below the Theme's breakpoint. A table with column widths renders inside `table_scroll.html`, which scrolls sideways.

## Page format

A page says how its author formatted the whole of it with `Page.Width`, `SmallText` and `Font`. The renderer turns them into classes of the page content and passes them to the `page_content` template in the `{page_format}` token. Each class comes with its leading space and the token is empty for a page without a format, so the markup of such a page is unchanged. A Theme that overrides `page_content` keeps the token, directly after another class, to keep the format.

| Member | Class | What the `default` stylesheet does |
| --- | --- | --- |
| `Width = PageWidth.Full` | `ln-page-full-width` | The content fills the window and keeps a margin that shrinks with it. |
| `Width = PageWidth.Normal` | `ln-page-normal-width` | The content is a column of 708 pixels, the width of a document. |
| `Width = PageWidth.Default` | none | The content keeps the width of the Theme. |
| `SmallText` | `ln-page-small-text` | The text of the page's children is 0.875rem. |
| `Font = Serif` | `ln-page-font-serif` | The page uses a serif font. |
| `Font = Mono` | `ln-page-font-mono` | The page uses a monospaced font. |

A Theme that keeps one width for every page, such as the Theme of a website, sets the configuration token `page_full_width` to `off`. The renderer then adds neither width class, so a full-width page and a page of normal width render the same. Small text and the font are not affected. A Theme selected after it can set the token to another value to show the widths again.

```json
{
  "tokens": {
    "page_full_width": { "offline": "off", "online": "off" }
  }
}
```

## Presentation Themes and document behavior

Themes select ordered template, token and resource overrides. They do not interpret source metadata or CMS Tags. A source adapter translates behavior controls into explicit visual-model properties before rendering. For example, Local Notion's `@HideEmbeddedPages` Tag sets `Page.HideEmbeddedPages`; it does not add a Theme of the same name.

```csharp
var document = new Page {
	Themes = ["default"],
	HideEmbeddedPages = true,
	Children = [
		new ReferenceBlock {
			Embedded = true,
			Url = "/manual",
			Label = "Contained manual"
		},
		new Paragraph { Content = [new Link { Url = "/manual#chapter", Content = ["Read a chapter"] }] }
	]
};
```

The same page in markup:

```xml
<Page themes="default" hideEmbeddedPages="true">
  <ReferenceBlock embedded="true" url="/manual" label="Contained manual" />
  <Paragraph><Link url="/manual#chapter">Read a chapter</Link></Paragraph>
</Page>
```

The automatic contained-manual widget is omitted from HTML while the authored chapter link remains visible. Render the destination independently with its normal content and presentation Themes. The flag does not remove model/source nodes, change publication or access policy, suppress other child content or hide the destination's document body. It defaults to `false` and leaves plain-text output unchanged.

The nearest containing `Page` determines suppression, independently of Theme selection. A nested page owns its own flag even if it inherits its parent's presentation Themes. The behavior works in online/offline and editable/read-only HTML without JavaScript removal, route-specific conditions or `display:none` rules.

Visible embedded references still pass normal reference HTML through `embedded_page.html`. The default slot is `{contents}`; a custom Theme may style it through the normal cascade. This presentation hook is separate from the document's visibility control. An earlier development build supplied a `hide_embedded_pages` suppression Theme; consumers of that build must explicitly move the behavioral selection to the canonical `@HideEmbeddedPages` source Tag or `HideEmbeddedPages` model flag and retire only that obsolete Theme override. The renderer does not silently reinterpret a Theme name as a Tag.

## Checklist rich text

The `bullet_check` modifier keeps its check badge separate from a single shrinkable content wrapper. Rich-text runs and hyperlinks stay in normal inline flow, and nested `.ln-bulleted-list-item-children` remain inside that wrapper below the item text. The wrapper uses `min-width:0` and `overflow-wrap:anywhere` so narrow layouts can wrap long linked labels and technical tokens without clipping them or forcing an unbroken flex row.

Existing extracted `bullet_check/bulleted_list_item.html` files remain ordinary project overrides and can mask this correction. Update that one override through the normal theme workflow when adopting the corrected layout; installing a newer renderer preserves an existing override. A template-only project override does not update the installed renderer binary.

## Page lifecycle

Scripts that set up a page do it through the lifecycle of `ln.js`. `LocalNotion.onPage(start)` runs `start` for the current page and every page
that arrives later, `LocalNotion.onNavigated(start)` only for later ones, and `LocalNotion.onLeave(stop)` runs `stop` once before the content
goes. `LocalNotion.navigationType()` is `navigate` or `back_forward` for a page that a site theme's navigation swapped in, and the Navigation
Timing type otherwise. The page also raises `ln:page-load` and `ln:page-leave` on the document. The built-in scripts use it for tabs, code
blocks, data tables and their timers, tables of contents, Prism, MathJax, Mermaid, X embeds and carousels, and the scripts of a theme from
another provider use it the same way. Scripts inside the new content run in order after it is in place; external scripts that the document
already loaded do not load again.

```js
LocalNotion.onPage(function () {
	var observer = new ResizeObserver(layout);
	observer.observe(document.querySelector('main'));
	LocalNotion.onLeave(function () { observer.disconnect(); });
});
```

## Publishing the result

### Code block headers

The built-in `default/code.html` places a language label and Copy button above
ordinary code blocks. Themes based on `default` inherit this template. `{language}` remains the
Prism identifier; `{language_name}` is the readable label, such as `C#`, `JSON`
or `Plain text`. The source block's anchor belongs to the outer `.ln-code-block`.
The template inserts `{code}` directly inside `<code>` without adding whitespace.

The shared `ln.css` owns the header, focus, print and scrolling styles. The shared
`ln.js` initializes the buttons and copies the code's text without the header or
syntax-highlighting markup. Successful copies show **Copied** briefly; failures
show **Copy failed** with an accessible manual-copy instruction. Clipboard writes
use the browser Clipboard API in secure contexts, with a selection-based fallback
where that API is unavailable. The fallback depends on browser permission and
support. The button stays hidden without JavaScript; the code and language remain
readable. Mermaid uses its separate template and retains hidden source.

Keep `data-ln-code-block`, `data-ln-code-copy`, `.ln-code-status` and the `pre > code`
structure when overriding this template. Refresh the template and both shared
resources together when adopting this update. Online output needs the corresponding
CDN assets published; changing local copies alone does not update online visitors.

### Typed text and carousels

`TypedText` is drawn by `typed_text_1` to `typed_text_4`, which get the phrases apart (`phrases`, each by `typed_text_phrase`) and joined by `|` (`text`), with `first_phrase` and `phrase_count`. The default templates show the first phrase in the heading and keep every phrase in the hidden element that the heading's `data-typed` span names; a page that loads Typed.js types them. `h1_typed` to `h3_typed` also define `typed_text_1` to `typed_text_3` as copies of their `heading_N` templates, so a heading of their level that a source turns into typed text keeps its markup.

`Carousel` is drawn by `carousel` and each `Slide` by `slide`, whose picture is drawn by `slide_background`. The default `carousel` writes the number of slides as `data-ln-slides`, and `ln.css` hides the previous and next controls of a carousel of one slide and lays each slide's picture behind its blocks. A theme that makes a whole part its carousel, as Local Notion's header theme does, can define `carousel` as `{children}` so that the part's own template draws the frame.

### Native tabs and output resources

Native tab groups use the standard `default` theme's `tabs.html` and `tab.html`, inherited by the themes based on it. Tab styles and behavior are comment-separated sections in the existing `ln.css` and `ln.js`; the page frame loads them without extra requests. Resource ownership stays CDN online and bundled files offline. No separate theme selection is required. Preserve the group and panel DOM hooks when overriding these templates; use `--ln-tabs-accent` for the active indicator and focus color. See [tabbed content](tabs.md) for the full contract.

An `HtmlRenderResult` contains `Html` and `Assets`. Each asset has:

- `RelativePath`: a path such as `assets/{sha256}/resources/local-notion/css/ln.css`.
- `ContentType`: the media type to return when serving it.
- `Content`: the in-memory bytes of that render's resource snapshot.

The HTML's asset URLs are `AssetBaseUrl` plus those relative paths; when no base is supplied, they are relative to the rendered document. A web host can serve `Assets` from memory using their paths and content types. A static exporter can write them under its chosen output asset directory. LocalNotion's generated asset output is separate from its theme override directory.

The bundle hash covers the effective resource paths and bytes. Different overrides cannot overwrite resources used by an earlier document. Place custom assets and their relative dependencies under the theme's `resources/` tree. Each bundle preserves complete effective resource subtrees, including MathJax fonts and modules and Prism's bundled language grammars. Reuse identical bundle paths when publishing several documents.

`RenderEnvironment.Online` uses each asset's owning theme `online_url`, whether that file comes from disk or the assembly. Existing extracted theme folders and local file overrides do not disable CDN links. Inherited files retain their owning theme's URL: a site theme's scripts use its own CDN directory, while the inherited `ln.js` uses the default theme directory. Template and include contents still prefer disk overrides. To change a remotely served asset, publish it at the configured URL or configure the theme to use your own hosted URL. Offline rendering, and assets whose owning theme has no online URL, use the emitted resource bundle and `AssetBaseUrl`.

### Hosting theme files with the site

`RenderOptions.ThemeHosting` decides where online pages load their theme files from. `ThemeHosting.Cdn`, the default, is the behavior above. `ThemeHosting.Local` uses no `online_url`, so a site works without the CDN. Such a page is still an online page. It uses the online templates, tokens and content links, and only its theme files have other addresses, which are `AssetBaseUrl` plus the emitted paths. The host serves `Assets` there, as it does for offline output.

```csharp
var result = renderer.Render(document, new RenderOptions {
    Themes = ["default"],
    Environment = RenderEnvironment.Online,
    ThemeHosting = ThemeHosting.Local,
    AssetBaseUrl = "/render-assets"
});
```

An offline render emits one bundle of its effective files. A locally hosted page emits one bundle for each theme that owns an effective file. Pages with different theme selections share the bundles of the themes they have in common, so a site stores a common script once and a browser fetches it once. A bundle holds all files of its theme in the layout of the theme's `online_url`, so a stylesheet that works from the CDN works from its bundle. A theme that replaces a stylesheet of another theme also supplies the files which that stylesheet loads by relative address. The folder of a bundle is named after its paths and bytes. A changed file therefore has another address, and a server may let browsers keep the files without an expiry. Disk overrides are part of their bundle, which they are not on a CDN.

The built-in templates, stylesheets and scripts address theme files through `theme://` tokens or by relative address, and `ThemeHostingTests` fails for one that names a CDN. In an online page video and social embeds load from their services, and in an offline page the `embed_youtube`, `embed_vimeo`, `embed_rumble`, `embed_bitchute` and `embed_x` templates have an `.offline.html` variant that links to the address instead (a theme that overrides `embed_youtube.html` overrides the online page only). The body of an offline page has the class `ln-offline`, and the base stylesheet hides the article search and the library search under it, because both hand the query to a web search of the site's address, which a page opened from a folder does not have. A theme can use the same class for whatever else only makes sense on the web. Content images and what a site injects keep their own network requirements, and the bundled MathJax script names jsDelivr for its optional speech rules. Extracted copies of older themes keep the addresses they have. Before 29 November 2026 the preloader image of the website stylesheet `cms.css` and the script of `carousel_particles`, both now Local Notion's, and the icons of `link_detect_appstores` came from jsDelivr in every environment, and the text colors of the built-in `ln.css` tiled the image of a page cover, which the copy on the CDN did not.

The no-disk library contract is HTML plus in-memory resources. An offline static page requires the emitted resource files beside its output, or a host that serves the same bytes. It is not a promise of self-contained single-file HTML. External media and social embeds retain their own network requirements.

Mermaid code blocks load a separate, pinned internal runtime bundle with no CDN owner. Their scripts, stylesheet and license files are returned in `Assets` in **both** environments and referenced once per render. Serve these assets even when the other online theme dependencies use CDNs. Ordinary code and documents without Mermaid do not load that runtime. See [Mermaid diagrams](mermaid.md).

[Database views](database-views.md) load FullCalendar, Frappe Gantt, Chart.js and Leaflet from the `default` theme's resources when a view that needs one is shown. They are ordinary theme files: an offline or locally hosted page uses the emitted copies, and an online page with `ThemeHosting.Cdn` needs them published at the theme's `online_url` together with the current `ln.js` and `ln.css`. Until they are, a drawn view keeps its readable fallback.

Run theme regressions with:

```powershell
dotnet test tests/Sphere10.Framework.Web.VisualRenderer.Tests/Sphere10.Framework.Web.VisualRenderer.Tests.csproj
```
