# Renderer source coverage and compatibility

The input to `Sphere10.Framework.Web.VisualRenderer` is a finite visual tree. The source mapping lives in `LocalNotion.Core/Rendering/NotionRenderModelBuilder*.cs`; the renderer never queries that source, a repository, or a link resolver.

This inventory maps the reachable branches of the former recursive HTML/text engines. It is an implementation map, not a claim that every possible SDK payload has an individual fixture.

## Documents and recursive blocks

| Source branch | Visual representation | Preparation and rendering behavior |
| --- | --- | --- |
| Root page | `Page` | Core supplies title/name, summary, keywords, author, timestamps, cover/icon, themes and title-on-cover presentation. The renderer controls page framing and ordered children. |
| Root database | `Page` containing `Database` | Core loads record pages and prepares properties/values. Database description becomes subtitle/description. Legacy database text omission is an explicit empty `PlainText`. |
| Nested page, child-page block | `ReferenceBlock` | Core resolves label, URL, icon and availability. These never recursively expand target pages. Child-page indicators are suppressed. |
| Nested database | `Database` | Core materializes its own stored graph and record values before rendering. |
| Paragraph | `Paragraph` | Rich text `Content`, color and explicit owned children. |
| Heading one/two/three | `Heading` | Level, rich text, color, `Toggleable` and children. Non-toggle HTML headings retain the previous child omission; text retains source children. Heading links select their template from visual ancestry. |
| Bulleted/numbered list item | `BulletedList` or `NumberedList`, and `ListItem` | Core groups adjacent items separately within each parent; intervening content ends a list. Nested groups belong to their item. The list's class sets its presentation; a numbered list owns its start, and both own their color. |
| Quote | `Quote` | HTML renders owned children. Core supplies the legacy text override that omits quote children. |
| Callout | `Callout` | Rich text, normalized icon, color and children. |
| To-do | `ToDo` | Rich text, `Checked` state, color and children. Legacy plain text contains the text without a checkbox prefix. |
| Toggle | `Toggle` | Rich `Summary`, color, `Open` presentation and children; toggle IDs belong to the render invocation. |
| Code | `CodeBlock` | Code, enum language and caption are separate fields; language descriptions supply Prism identifiers and unknown source languages fall back to text. HTML encoding happens inside the renderer. Core preserves source-specific text behavior. |
| HTML code captioned `{INJECT}` | `Html` | Core recognizes the existing authoring convention. The renderer only accepts explicit trusted HTML (`Markup`) plus a separate text representation (`PlainText`). |
| Equation | `EquationBlock` | Raw expression; the HTML renderer encodes it and applies the equation template. |
| Divider | `Divider` | HTML template and legacy text separator. |
| Native tab group / its direct paragraph children | `Tabs` / `Tab` | Labels (`Title`), icons and nested panel content. Static readable fallback, keyboard controls and fragment reveal; all panels retained in text output. See [tabbed content](tabs.md). |
| No Notion block of its own | `TypedText` / `Phrase`, `Carousel` / `Slide` | Explicit models of conventions that Notion authors write with themes and toggles. Local Notion turns a heading under an `hN_typed` theme into typed text, split at `\|`, and the toggles of a website header into slides. See [typed text and carousels](object-model.md#typed-text-and-carousels). |
| Column list/column | `Columns` / `Column` | Typed ordered columns and children. Existing HTML support remains zero through twelve columns. |
| Table/table row | `Table`, `TableRow`, `TableCell` | Ordered rich cells and an explicit `Header` (`TableHeader.None`, `Row`, `Column` or `Both`). Core maps legacy `HasRowHeader` to a row header and `HasColumnHeader` to a column header. No source-parent lookup remains in rendering. |
| Link-to-page block | `ReferenceBlock` | Prepared target, icon and indicator; unavailable targets become prepared diagnostic labels. |
| Breadcrumb | `Breadcrumb` | Core computes ancestry and rebases links from the final output directory; the model supplies available/current items and icons. Text omission remains explicit. |
| Table of contents | `TableOfContents` | Existing empty navigation template/browser behavior remains. Other callers can supply explicit entries. Core preserves the old text label. |
| User object | `Paragraph` with a `Person` inline | Display name/email are detached from SDK identity/owner objects. Core preserves the former user text representation. |
| Bookmark | `Bookmark` | Core fetches destination metadata during pull and persists it on the page resource. Projection supplies prepared title, description, image/icon URLs and caption; HTML renders a linked card and text renders its metadata without network access. |
| Child-database block, synced block, source template block, link-preview block, unsupported/unknown block | `Unsupported` | Prepared diagnostic string and explicit text fallback. This extraction does not expand synced sources or implement these unsupported block types. A source template block is unrelated to the renderer's neutral `Template` composition extension. |
| Missing graph object, containment cycle, excessive source depth | `Unsupported` | Projection terminates and records a neutral diagnostic instead of leaving a renderer lookup or infinite recursion. |

## Rich text, icons and media

| Source family | Visual representation | Behavior |
| --- | --- | --- |
| Text rich span | A string in `Content`, inside `Bold`, `Italic`, `Underline`, `Strikethrough`, `Code` or `Highlight` containers and a `Link` for its resolved URL | Bold, italic, underline, strike-through, code and named colors nest as elements. Original linked-text URLs can be retained explicitly for keyword extraction. |
| Equation rich span | `Equation` | Raw expression remains independent of the SDK. |
| Page/database mention | `Reference` | Resolved label/URL/icon/indicator. The Core text projection preserves the legacy reference omission. An available empty URL is a valid current-document link. |
| User/date mention | `Person` / `Date` | Name/email or date range. Core retains legacy date text while HTML can honor date-only precision. |
| Unknown mention, custom emoji mention, link mention/preview, template mention, known mention with missing payload | Plain string fallback | Preserves source plain text; an entirely absent mention payload remains empty. |
| Emoji icon | An `Icon` string holding the emoji | Used by page thumbnails, references and callouts. |
| Uploaded/external/custom-emoji/built-in image icon | An `Icon` string holding the URL | Core supplies the final URL; no uploaded-file handle or SDK icon object crosses the boundary. |
| Image/audio/PDF/file block | `Image`, `Audio`, `Pdf` or `File` | Final URL, caption, file label and optional alt text. Uploaded file labels use the resolved path. Source text quirks remain explicit overrides. |
| Uploaded/external video | `Video` | Native video URL or a prepared provider and video ID for YouTube, Rumble, BitChute or Vimeo. |
| X/Twitter embed | `Embed` with the Twitter provider | Core prepares the compatible URL and caption. Text retains the original source URL. |
| Video-provider embed | `Video` or `Embed` with a provider | Core prepares provider/ID/caption; legacy text omission is explicit. |
| Blank/unsupported embed or video payload | `Unsupported` | Preserves the old tolerant blank/fallback behavior without invoking URL helpers on empty data. |

## Database values

Properties are materialized once as an ordered union of record keys; every record aligns its values to those properties, by `VisualValue.Property` or by position. Missing values become `EmptyValue`. Source database schema/request/response classes are not part of the renderer model.

| Source property values | Visual value |
| --- | --- |
| Title | `ReferenceValue` with block presentation, preserving the existing linked title paragraph |
| Rich text | `TextValue` |
| Checkbox | `BooleanValue` |
| Number | `NumberValue` |
| Date | `DateValue` with start/end, timezone and time precision |
| Created/edited timestamp | `TextValue` retaining the source display convention |
| Created/edited by, people | `PeopleValue` |
| Email and URL | `LinkValue` |
| Phone | `TextValue` |
| Files | `FilesValue` containing detached `Media` values |
| Select, multi-select and status | `ChoiceValue` with labels/colors |
| Relation | `ReferenceValue` containing prepared target labels/URLs |
| Formula | `ComputedValue` containing evaluated string, number, boolean or date values; the existing array-string fallback remains |
| Rollup | `ComputedValue` containing number, date or recursive `CompoundValue` arrays |
| Null | `EmptyValue` |
| Unknown/unsupported property or computed-result type | `UnsupportedValue` with a prepared diagnostic rendered by the HTML unsupported template |

Boolean formulas, aligned heterogeneous rows, date-only HTML display and resolved relation links are intentional improvements over the former implementation. No formula evaluation or SDK discriminator parsing takes place in the renderer.

## What the renderer accepts beyond this mapping

The visual model expresses more than the source branches above use. A source adapter decides which of these it maps; the renderer has no part in that decision.

| Content | Visual representation | Rendering |
| --- | --- | --- |
| Heading of the fourth level | `Heading` with `Level = 4` | `heading_4`, and the toggle templates when it is toggleable. |
| Embedded page of any web address | `Embed` with no provider | `embed_generic`: a sandboxed frame online, a link offline, with the caption and the authored size. An address that is not an absolute web address stays unsupported. |
| Link preview | `Bookmark` | The bookmark card; a preview needs no type of its own. |
| Transparent group | `Group` | Its children, with no markup of its own in HTML or text. |
| Place | `PlaceValue` | `place`: name, address and coordinates as data. |
| Form | `FormView`, `FormSectionView` and the `FieldView` kinds, built by `FormPreparer` from a bound `Form` of `Sphere10.Framework.Data.Forms`, with its text and pictures mapped to visual blocks by `FormContentMapper`. A page holds a form as an `EmbeddedForm` | A form to fill in or edit with its runtime, or its answers read-only, and labels or answers in text. See [forms](forms.md). |
| Unknown block or value | `Unsupported`, `UnsupportedValue` | The fallback text for a reader, the diagnostic hidden in the page and shown in Editable mode. |
| Views of a database | `Database.Views` and `Sources` | Table, list, gallery, board, calendar, timeline, chart, map, form and dashboard. See [database views](database-views.md). |
| Authored sizes | `Media.Width`, `Height`, `AspectRatio`, `Align`, `Span`; `PageBase.CoverPosition`; `Column.Width`; `TableColumn.Width` in `Table.Columns`; `ViewColumn.Width` | Kept in place of the theme's fixed sizes, scaling down on a narrow screen. Content without them renders as before. See the [object model](object-model.md#authored-size-and-position). |

## Composition, themes and state

`Template` combines trusted scalar presentation tokens and typed `Slot` children. `Group` groups children without markup of its own. Nested `Page` values can choose their own themes, retain the page-content wrapper, render only their children (`ShowTitle = false`), or omit the outer document frame (`Frame = false`). A website page's frame is its typed `NavBar`, `Header` and `Footer`. CMS selection and link preparation stay in Core. The CMS builder HTML-encodes source titles, summaries and attribute values before inserting scalar tokens; explicit internal code stays trusted. Cover and article-feature URLs also escape CSS string delimiters.

The HTML renderer creates one theme catalog snapshot per call, shares it across nested scopes, and restores ambient tokens/themes when each scope exits. Traversal ancestors, generated anchors, toggle numbering and assets belong to that call. Source identity and occurrence anchors are distinct model fields. Theme assets are returned as immutable in-memory content with collision-safe addresses.

## Validation

- `tests/LocalNotion.Core.Tests/Rendering/Characterization`: preserved legacy HTML main-DOM and text goldens from a deterministic 31-object recursive source fixture. Its README documents the deliberate list-ID/default-color/start differences.
- `tests/Sphere10.Framework.Web.VisualRenderer.Tests`: independent consumer referencing only the renderer; typed values/media/composition, assets, no theme extraction, literal code and token-like text, self links, title-property wrappers, unknown-property diagnostics, repeated/parallel calls and containment-cycle detection.
- `tests/LocalNotion.Core.Tests/Rendering/Projection`: source projection without repository access for early text, detached rendering after source mutation/removal, recursive ownership, missing/cyclic/deep graph handling, final link resolution, mixed ID representations, embed captions/providers, uploaded file labels and aligned database rows.
- `tests/Sphere10.Framework.Web.VisualRenderer.Tests/Html`: `DatabaseViewRenderingTests` for every view layout, grouping, sources, widgets and degenerate input; `AuthoredSizeRenderingTests` for sized and unsized media, covers, columns and tables and for the Theme modifiers that overrule them; `BlockKindRenderingTests` for the fourth heading level, generic embeds, groups, places and unknown content. `PageHeaderRenderingTests` also covers which addresses of text, references and link values become links.
- `tests/Sphere10.Framework.Web.VisualRenderer.Tests/Forms`: `FormRenderingTests` for every control's native markup, the specification each field carries, columns, the server's messages, the runtime loaded once, encoding, answers and text output; `FormScriptTests` runs the forms script under Node over the validation cases the server's validator is tested with, and expects the same messages. `FormRenderingTests` also covers the captcha holder with its site key and frame address, a captcha beside the button it names or where it is written, and none without a `<Captcha>` or outside a form to fill in, and `FormScriptTests` runs the script in a page built by `forms-captcha-harness.js` to show that the token of a captcha in a frame is taken only from that frame and the receiver's origin. `FormModelMappingTests` covers the mapping of a form's content to visual blocks, the services `AddFormServices` adds, the captcha beside the button a page that holds a form as an `EmbeddedForm` read as the form read alone, with the form's problems at their exact places in the page, a page whose form cannot be read leaving no page, and a mapper that leaves out a cell or an item. `FormContentWriterTests` covers the success message and email content filled with the answers, `FormSignatureRenderingTests` covers the signature box, its file and moment inputs, its Redo, Finish and Type instead buttons and the line for its moment, its specification, its script loaded only with a signature, and its answers in HTML and text, `SignaturePadBrowserTests` tries the box in the installed Chrome or Edge, serving the renderer's page and assets through the browser's routing (the pen cursor, a mouse stroke that does not sign until Finish and stops the form with "Press Finish to sign, or Redo to clear", in a required box and in one that is not, with the banner naming each unfinished box, until Finish or Redo back to empty, at once when its message already shows and otherwise when the box is left, a pen whose pressure thickens the line and a finger that draws the plain line however hard it presses, a finger at phone width, the keyboard with a typed name and an input method's Enter that does not sign, Redo, the moment shown in the visitor's time and zone, in summer and in winter, and posted with the drawing, two boxes on a page signed apart and told apart, and a finished drawing kept when the box is resized). It is explicit, as the Blazor browser tests are: `scripts/test-renderer-browser.ps1` runs it with the installed Chrome or Edge, and an ordinary run leaves it out, and `FormGoldenDrawingTests` draws a corpus of definitions and expects the HTML that the forms module drew before the move (`golden-forms-html.json`).
- `tests/Sphere10.Framework.Web.VisualRenderer.Tests/Themes`: embedded/file overlay behavior, inheritance, modes, includes, immutable snapshots and bundle references.
- `tests/LocalNotion.Core.Tests/Rendering/Integration`: final output allocation, filename conflicts, cross-links, uploaded assets, physical output publication and CMS integration.
- `tests/LocalNotion.Core.Tests/Repository`: existing Windows-style stored path compatibility on the current host.
