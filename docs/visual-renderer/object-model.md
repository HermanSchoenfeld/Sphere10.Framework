<!-- Copyright (c) Herman Schoenfeld 2018 - Present. Author: Herman Schoenfeld. Distributed under the MIT software license; see LICENSE. -->

# Visual object model

`Sphere10.Framework.Web.VisualRenderer` accepts a materialized visual page and renders it to HTML or plain text. Its model describes content, layout and presentation without a Notion SDK, repository, database connection or source-resolution service. The caller supplies final links, media URLs, labels and values before rendering.

This reference covers the public model in [`Model`](../../src/Sphere10.Framework.Web.VisualRenderer/Model), its rendering contracts and theme objects. Start with the [README example](../../src/Sphere10.Framework.Web.VisualRenderer/README.md#render-a-visual-document-to-an-html-string) for a complete page. See [rendering](renderer.md) for invocation and consumer integration, [themes](renderer-themes.md) for templates/assets, and [coverage](renderer-coverage.md) for source mappings and compatibility behavior.

Every class is also an element of the markup that [`VisualMarkup`](../../src/Sphere10.Framework.Web.VisualRenderer/Markup) reads and writes: the element has the class's name, a plain property is an attribute of the same name in camel case, and the one collection a class holds as its content needs no wrapper. `<Paragraph>Read <Bold>this</Bold>.</Paragraph>` is a `Paragraph` whose `Content` is the string `"Read "`, a `Bold` and the string `"."`.

## Model families and identity

There are three independent abstract record families:

| Root | Role | Shared members |
| --- | --- | --- |
| `Node` | A page, a block or a database record | `Id`, `SourceId`, `SourceType`, `ObjectType`, `PlainText` |
| `Inline` | An element inside text | `PlainText` |
| `VisualValue` | The value of one property of a database record | `Property` |

Pages derive from `PageBase` and blocks from `Block`, both of which derive from `Node`. A block that holds blocks derives from `Container`, and a block of text that may hold blocks after its text derives from `TextBlock`.

The arrows below distinguish **inheritance** (`<|--`) from **property references** (`-->`). Property references show containment or associated data, not exclusive ownership: records and their arrays can refer to other objects.

```mermaid
classDiagram
    direction LR
    class Node {
        <<abstract>>
        string Id
        string SourceId
        string SourceType
        string ObjectType
        string PlainText
    }
    class PageBase {
        <<abstract>>
        string Title
        string[] Themes
        Token[] Tokens
    }
    class Page {
        Block[] Children
        RichText Subtitle
    }
    class Block {
        <<abstract>>
    }
    class Container {
        <<abstract>>
        string[] Themes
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
    Node <|-- PageBase
    Node <|-- Block
    PageBase <|-- Page
    Block <|-- Container
    Container <|-- TextBlock
    TextBlock <|-- Paragraph
    Page --> "0..*" Block : Children
    Container --> "0..*" Block : Children
    TextBlock --> "0..*" Inline : Content, between strings
```

`Inline` and `VisualValue` do not inherit from `Node`. Lists, tables, columns and databases expose typed collections described below.

`Node.SourceId` is opaque provenance, and `SourceType` names the type of the source object (null names the node's own class). `Id` is the identity of this visual occurrence, used for DOM anchors. `ObjectType` defaults to `"block"`. When no `Id` is supplied, the render context uses `SourceId`, then generates `visual_1`, `visual_2`, and so on. Give repeated source occurrences distinct ids when their output must have distinct anchors; source identity alone does not make them unique.

`PlainText` is an optional, explicitly prepared text representation on nodes and inlines. `null` permits normal text rendering; an empty string deliberately suppresses that text. It does not replace HTML output.

Text is an `object[] Content` of strings and `Inline` elements, in order. The block classes that hold text (`Paragraph`, `Heading`, `Quote`, `Callout`, `ToDo`, `ListItem`) inherit it from `TextBlock`; `TableCell` and `TextValue` declare their own, and a caption, a subtitle or a toggle's summary is a `RichText` holding the same `Content`.

The content types are records with init properties. Ordered content uses arrays; `Tokens` are `Token` records with a `Name` and a `Value`, and a template's slots are `Slot` blocks. An init property does not make its referenced array immutable. Finish constructing the graph before rendering and do not mutate shared inputs concurrently. Plain values that a source may leave unset are not nullable: 0, `double.NaN` or `DateTimeOffset.MinValue` means "not set", as each member says.

## Pages and template composition

`PageBase` is the root accepted by `Render`. Its kinds are `Page` (blocks under a title), `SectionedPage` (a page made of `Section`s), `ArticlesPage` and `LibraryPage` (listings of articles, over `ListingPage`) and `GalleryPage` (cards with badges). Every page has:

| Concern | Properties | Meaning |
| --- | --- | --- |
| Page information | `Title`, `Name`, `Description`, `Keywords`, `Author`, `Created`, `Updated` | Prepared title/content metadata; no source lookup is performed. An unknown time is `DateTimeOffset.MinValue`. |
| Page presentation | `Icon`, `Cover`, `CoverPosition`, `Style` | Icon (an emoji or a picture address) and optional cover. `CoverPosition` is the part of the cover image shown, from its top (0) to its bottom (1); `double.NaN` leaves the theme's centring. `Style` defaults to `"wide"`. |
| Frame control | `Frame` | Defaults to `true`. `Frame = false` omits the outer HTML document frame. |
| Site framing | `NavBar`, `Header`, `Footer` | An optional navigation bar, header and footer of a website, each a `PagePart`. |
| Theme composition | `Themes`, `Tokens` | Optional local theme selection and trusted scalar presentation values. |

A `Page`, and each `PagePart` (`NavBar`, `Header`, `Footer`, `Section`), also has what `IPageContent` names, the content that a theme's `page_content` template draws:

| Concern | Properties | Meaning |
| --- | --- | --- |
| Title | `Subtitle`, `TitleOnCover`, `ShowTitle` | Rich subtitle. `ShowTitle` defaults to `true`; `ShowTitle = false` renders the blocks without the title, icon and cover above them. |
| Page format | `Width`, `SmallText`, `Font` | How the author formatted the whole page. `Width` is `PageWidth.Full` for a page as wide as the window, `Normal` for the narrow column of a document and `Default` when the source does not say, which leaves the width to the Theme. `SmallText` reduces the text of the content. `Font` is `PageFont.Default`, `Serif` or `Mono`. See [page format](renderer-themes.md#page-format). |
| Structure | `Children` | Ordered blocks. |
| Embedded-page visibility | `HideEmbeddedPages` | Defaults to `false`. HTML omits only automatic `ReferenceBlock` widgets marked `Embedded` within the nearest containing page. Nested pages have their own setting; text rendering is unchanged. |

```mermaid
classDiagram
    direction LR
    Node <|-- PageBase
    PageBase <|-- Page
    PageBase <|-- SectionedPage
    PageBase <|-- ListingPage
    ListingPage <|-- ArticlesPage
    ListingPage <|-- LibraryPage
    PageBase <|-- GalleryPage
    Container <|-- PagePart
    PagePart <|-- NavBar
    PagePart <|-- Header
    PagePart <|-- Footer
    PagePart <|-- Section
    Block <|-- Template
    Container <|-- Slot
    Container <|-- Group
    class Template {
        string Name
        string[] Themes
        Token[] Tokens
    }
    PageBase --> NavBar : NavBar
    PageBase --> Header : Header
    PageBase --> Footer : Footer
    SectionedPage --> "0..*" Section : Sections
    Page --> "0..*" Block : Children
    Template --> "0..*" Slot : Slots
    Slot --> "0..*" Block : inherited Children
    Group --> "0..*" Block : inherited Children
```

`Template.Name` names the template to render. Its `Slots` are named `Slot` containers of blocks, its `Tokens` are literal strings, and `Themes` can select local presentation. `Group` supplies only inherited children and renders their combined content. It is useful when one slot needs multiple blocks.

HTML renders slot blocks into named template tokens. Nested page/template theme and token scopes are restored after each node. Plain text renders a template's slot values rather than its HTML template; page text renders its title/name when the title is shown, followed by children.

**Ordinary text belongs in typed blocks and inlines.** `PageBase.Tokens`, `Template.Tokens` and `Html.Markup` are trusted presentation inputs inserted literally. They are not automatically encoded as ordinary source text. An `Html` block's text output is its `PlainText`. Select a custom template or override an existing renderer hook when a presentation cannot be expressed by the built-in blocks. `VisualMarkupOptions.Safe` leaves `Html`, `Template`, `Database` and `Embed` out of markup that strangers write.

## Blocks and layout

Every type in the following table derives from `Block`, either directly or through `Container` or `TextBlock`. Shared `Node` members, and the `Themes` and `Children` of a container, are omitted from the property lists.

| Type | Base | Own properties and purpose |
| --- | --- | --- |
| `Template` | `Block` | `Name`, `Tokens`, `Slots`, `Themes`: custom typed composition. |
| `Slot` | `Container` | `Name`: the blocks a template draws under that name. |
| `Group` | `Container` | No additional fields; groups inherited `Children`. |
| `Paragraph` | `TextBlock` | `Content`, `Color`: rich paragraph and optional nested blocks. |
| `Heading` | `TextBlock` | `Level` (default 1), `Content`, `Color`, `Toggleable`, `Open`. Built-in HTML supports heading levels 1–4, each of which can toggle. Non-toggle HTML headings omit their children; text includes them. |
| `TypedText` | `Block` | `Level` (1 to 4, default 1), `Color`, `Phrases`: a heading that types its phrases one after another. Each `Phrase` holds rich `Content`. HTML gives its `typed_text_{level}` template the phrases apart and joined; text writes one phrase to a line. See [typed text and carousels](#typed-text-and-carousels). |
| `Quote` | `TextBlock` | `Content`, `Color`: quotation with nested content. |
| `Callout` | `TextBlock` | `Content`, `Icon`, `Color`: note with nested content. In markup its text comes first and its blocks follow. |
| `ToDo` | `TextBlock` | `Content`, `Color`, `Checked`: task with nested content. |
| `Toggle` | `Container` | `Summary`, `Color`, `Open`: collapsible rich-text summary and body. |
| `Tabs` | `Container` | Ordered `Tab` children; static content enhanced with a browser tab bar. |
| `Tab` | `Container` | `Title`, `Icon`, `Color`: panel label and inherited content children. See [tabbed content](tabs.md). |
| `Carousel` | `Block` | `Slides`: slides that take turns in one place, such as a website's banner. |
| `Slide` | `Container` | `Title`, `Background`, `Color`: one slide of a carousel, whose `Background` picture fills it behind its blocks. `Title` names it to its author and is not shown. A slide stands only in a carousel. |
| `BulletedList` | `Block` | `Color`, `Items`: a bulleted list. |
| `NumberedList` | `Block` | `Start` (default 1), `Color`, `Items`: a numbered list. |
| `ListItem` | `TextBlock` | `Content`, `Color`: one item; nested lists belong in its `Children`. |
| `Columns` | `Container` | Ordered layout `Column` children. |
| `Column` | `Container` | `Width`: the optional share of the row that the column takes, as a ratio to the other columns; 0 for none. |
| `Table` | `Block` | `ColumnCount`, `Header` (`TableHeader.None`, `Row`, `Column` or `Both`), `Columns`, `Rows`: simple rich-text table. Each `TableColumn` holds an optional `Width` in CSS pixels (0 for an automatic one) and a `Color`. |
| `TableRow` | `Block` | `Cells`: ordered table cells. |
| `TableCell` | `Block` | `Content`: rich-text cell contents. |
| `CodeBlock` | `Block` | `Code`, `Language` (default `CodeLanguage.Text`), `Wrap`, `Caption`: literal code with syntax-highlighting language. `CodeLanguage.Mermaid` selects browser diagram rendering with retained source; see the [Mermaid guide](mermaid.md). |
| `EquationBlock` | `Block` | `Expression`: display equation. |
| `Divider` | `Block` | No additional fields; visual/text separator. |
| `Bookmark` | `Block` | `Url`, `Title`, `Description`, `Image`, `Icon`, rich-text `Caption`: prepared web preview, with no renderer network/cache dependency. See [bookmarks](bookmarks.md). |
| `Image`, `Video`, `Audio`, `Pdf`, `File`, `Embed` | `Media` | Media, caption and prepared embed-provider fields described below. |
| `ReferenceBlock` | `Block` | `Url`, `Label`, `Icon`, `Indicator`, `Available`: a resolved block-level link. `Embedded` marks a contained page's parent-facing reference; defaults to false. |
| `Breadcrumb` | `Block` | `Items`: prepared ancestry links and current-page markers. |
| `TableOfContents` | `Block` | `Color`, `Entries`: navigation marker plus optional prepared text entries. |
| `Database` | `Block` | `Properties`, `Records`: ordered typed records and values. `Title`, `Icon`, `Views` and `Sources` show them through [database views](database-views.md). |
| `LibraryNavigation` | `Block` | `Library`, `Title`, `Url`, `Current`, `Items`: the navigation of a `LibraryPage`. |
| `Form` | `Block` | A form as its author writes it, in markup or JSON: `Name`, `Version`, `Title`, `Description`, `Summary`, `DataSources`, `ValidationRules`, `Sections`, `Submit` and `Success`. Plain data in `Sphere10.Framework.Web.VisualRenderer.Forms`; `Sphere10.Framework.Forms` prepares it into a `FormView`. See [forms](forms.md). |
| `FormView` | `Container` | `Name`, `Version`, `Hash`, `Mode`, `Action`, submit text and outcome messages, `Errors`: a prepared form drawn to fill in, edit or read. Its children are `FormSectionView`s, columns, fields and other blocks. See [forms](forms.md). |
| `FormSectionView` | `Container` | `Title`, `Description`: a titled group of fields and blocks in a form. |
| `FieldView` | `Block` | The abstract base of `InputView`, `ChoiceView`, `CheckBoxView` and `FileView`: `Name`, `Label`, `Help`, `Placeholder`, `Required`, resolved messages, `Value`, `Rules` and the server's `Error`. See [forms](forms.md). |
| `Html` | `Block` | `Markup`: explicit trusted HTML. Its text output is its `PlainText`. |
| `Unsupported` | `Block` | `Kind` (default `"unsupported"`), `FallbackText`, `Diagnostic`: caller-prepared unsupported-content result. A reader sees the fallback text only; the diagnostic stays in the page, hidden, and Editable mode shows it. |

```mermaid
classDiagram
    direction LR
    class NumberedList {
        int Start
        Color Color
    }
    class Table {
        int ColumnCount
        TableHeader Header
    }
    class TableColumn {
        int Width
        Color Color
    }
    class Column {
        double Width
    }
    BulletedList --> "0..*" ListItem : Items
    NumberedList --> "0..*" ListItem : Items
    TextBlock <|-- ListItem
    Table --> "0..*" TableColumn : Columns
    Table --> "0..*" TableRow : Rows
    TableRow --> "0..*" TableCell : Cells
    TableCell --> "0..*" Inline : Content, between strings
    Columns --> "0..*" Column : inherited Children
    Container <|-- Columns
    Container <|-- Column
    Container --> "0..*" Block : Children
```

The list class determines item presentation. Tables are not database grids: their cells contain rich text rather than `VisualValue`. The HTML columns renderer has a deliberate 0–12 column limit, selecting `column_list_1` for an empty row and the corresponding count template otherwise. More than twelve columns throws rather than silently choosing a different layout.

Sizes that the source tracks are kept. When any `Column.Width` is positive, the columns share a wide row by their ratios: widths of 1, 2 and 1 give a quarter, a half and a quarter. A column without a width among them takes the average of the others. The columns still come from the theme's template for their number, so a Theme's column modifiers apply and a narrow screen stacks them. When any `TableColumn.Width` is positive, the cells of the first row carry the widths and the table scrolls sideways inside its own box instead of squeezing its columns. A column without a width among them gets only what its content needs and can shrink to its narrowest word, so a source that draws such columns at a default width passes that width for them. Columns and tables without widths render exactly as before.

`TableOfContents.Entries` is used by the text renderer. The current HTML renderer emits the selected theme's TOC template and color without rendering these entries; built-in browser scripts construct heading navigation. Do not assume populating `Entries` creates static HTML links.

### Typed text and carousels

`TypedText` keeps each phrase as its own `Phrase`, with its styles, and the renderer gathers them for the template only when it draws them:

```xml
<TypedText level="3">
  <Phrase>Experts in <Bold>Technology</Bold></Phrase>
  <Phrase>Experts in <Bold>Delivery</Bold></Phrase>
</TypedText>
```

The `typed_text_{level}` template gets `phrases`, each phrase drawn by `typed_text_phrase` (a paragraph in the default themes), `text`, the drawn phrases joined by `|`, `first_phrase` and `phrase_count`. A phrase without content is left out. The default themes put the phrases in a hidden element that a `data-typed` span names, and show the first phrase in the heading until a script such as Typed.js types them. The `h1_typed`, `h2_typed` and `h3_typed` themes draw typed text as they drew a heading whose phrases were joined by `|`, with the script that splits them there, so their pages render byte for byte as before.

A `Carousel` holds `Slide` elements, each a container of blocks with an optional `Background` picture:

```xml
<Carousel>
  <Slide title="AI engineering" background="https://example.com/ai.webp">
    <Heading level="1">Full-Stack AI Engineering</Heading>
    <Paragraph>From strategy to operations</Paragraph>
  </Slide>
  <Slide title="Software"><Heading level="1">Full-Stack Software</Heading></Slide>
</Carousel>
```

The `carousel` template places the slides by `children` and the count by `slide_count`. Each slide is drawn by `slide`, with `slide_index`, `slide_active` (`active` for the first slide), `background_url` and `slide_background`, the picture drawn by the `slide_background` template. The default themes draw a Bootstrap carousel whose pictures fill their slides behind the blocks, and hide the previous and next controls when there is one slide. Safe markup takes only an http or https address as a background.

## Rich text and shared descriptors

Rich text is an array of strings and `Inline` elements. The base carries `PlainText`; each concrete inline adds its own payload. The style elements derive from `InlineContainer` and hold the text they style in their own `Content`, so styles nest: `<Bold><Italic>both</Italic></Bold>`.

```mermaid
classDiagram
    direction LR
    Inline <|-- InlineContainer
    InlineContainer <|-- Bold
    InlineContainer <|-- Italic
    InlineContainer <|-- Underline
    InlineContainer <|-- Strikethrough
    InlineContainer <|-- Code
    InlineContainer <|-- Highlight
    InlineContainer <|-- Link
    Inline <|-- Break
    Inline <|-- Equation
    Inline <|-- Reference
    Inline <|-- Person
    Inline <|-- Date
    Inline <|-- Badge
    InlineContainer --> "0..*" Inline : Content, between strings
```

| Inline | Own properties | Presentation |
| --- | --- | --- |
| `Bold`, `Italic`, `Underline`, `Strikethrough`, `Code` | `Content` | Styled text. |
| `Highlight` | `Content`, `Color` | Text in a colour or on a coloured background. |
| `Link` | `Content`, `Url` | Text with an already-resolved link. |
| `Break` | None | A line break. |
| `Equation` | `Expression` | Inline mathematical expression. |
| `Reference` | `Url`, `Label`, `Icon`, `Indicator`, `Available` | Prepared page/entity link. `Available` defaults to true; an available empty URL can link to the current page. No target is recursively fetched or expanded. |
| `Person` | `Name`, `Email` | Detached display data; no source identity or lookup. |
| `Date` | `Start`, `End`, `TimeZone`, `Time` | Date or range. `End` is `DateTimeOffset.MinValue` for a single date; `Time` defaults to true. Formatting uses the supplied offsets; the stored `TimeZone` string does not perform timezone conversion. `DateValue` holds the same record. |
| `Badge` | `Text`, `Color` | Colored badge. |

| Descriptor | Properties | Contract |
| --- | --- | --- |
| `RichText` | `Content` | A caption, subtitle or summary: strings and inlines. |
| `Choice` | `Label`, `Color` | One select/status label. |
| `BreadcrumbItem` | `Label`, `Url`, `Icon`, `Current`, `Available` | One precomputed breadcrumb component. |
| `TableOfContentsEntry` | `Label`, `Level`, `Url`, `Icon`, `Available` | One prepared navigation entry; level defaults to 1. |
| `Token` | `Name`, `Value` | One trusted presentation value. |

An icon is a string: an emoji or a prepared picture address. `Color` defines Default, Gray, Brown, Orange, Yellow, Green, Blue, Purple, Pink and Red, each with a corresponding `Background` member. Colors select named theme presentation rather than arbitrary CSS color values. `CodeLanguage` is the syntax-language enum; its members carry Prism identifiers, such as `CSharp` → `csharp`. Use the [enum source](../../src/Sphere10.Framework.Web.VisualRenderer/Model/CodeLanguage.cs) for the complete language list.

## Media and navigation

A media block is one of `Image`, `Audio`, `Video`, `Pdf`, `File` or `Embed`, over the `Media` base. Each supplies `Url`, `FileName`, `Alt`, `Size`, rich-text `Caption`, `Provider`, `ProviderId` and `DisplaySource`, and the authored presentation `Width`, `Height`, `AspectRatio`, `PreserveScale`, `Align` and `Span`. The renderer does not download or discover content media; returned theme assets are a separate resource bundle. An image written with the older `file` attribute reads as its `Url`.

`EmbedProvider` is `None`, `YouTube`, `Rumble`, `BitChute`, `Vimeo` or `Twitter`. Use `Video` with `None` for a native video URL. YouTube, Rumble, BitChute and Vimeo use `ProviderId` with either `Video` or `Embed`; Twitter uses `Embed` and the prepared `Url`. `Embed` with the provider `None` and an absolute `http` or `https` `Url` is a generic embedded page: an online page shows it in a sandboxed frame and an offline page links to it. The HTML embed branch uses unsupported rendering when both `Url` and `ProviderId` are blank, or when the address of a generic embed is not an absolute web address. Other unsupported provider combinations can throw `NotSupportedException`, including Twitter in the video-provider branch.

A link preview has no type of its own: `Bookmark` carries its address, title, description and image. See [bookmarks](bookmarks.md).

### Authored size and position

| Member | Meaning |
| --- | --- |
| `Width`, `Height` | The authored size in CSS pixels. 0 leaves that dimension to the theme. |
| `AspectRatio` | The authored height divided by the width, used for the dimension that is missing; 0 when unknown. |
| `Align` | `MediaAlignment.Default`, `Left`, `Center` or `Right`. |
| `Span` | `MediaSpan.Natural`, `PageWidth` (the width of the content) or `FullWidth` (the width of the window). |

An image keeps its `img-fluid` class, so it scales down on a narrow screen whatever its authored size. A width becomes the `width` attribute. A width and a height, given or worked out from the ratio, also become the `height` attribute and an `aspect-ratio` style, so the image keeps its authored box and fills it. A height alone sets the height and leaves the width to the image. A ratio alone sets the proportions.

A video, a PDF and an embedded page are frames. Their box keeps the theme's `ratio ratio-16x9` classes; an authored height or ratio replaces the proportion through `--bs-aspect-ratio`, and an authored width limits the figure with `max-width`, so the frame also scales down.

Alignment and span are classes of the figure: `ln-media-left`, `ln-media-center`, `ln-media-right`, `ln-media-page-width` and `ln-media-full-width`, beside `ln-media`. The figure of a frame with an authored width also has `ln-media-sized`.

A Theme's modifier wins over the authored value it replaces: `image_width_*` over the width, `image_height_*` over the height and `image_align_*` over the alignment. A media without these members renders exactly as before they existed.

The address of a `Link`, of a reference and of a `LinkValue` becomes a link only when following it navigates, which is a relative address, an anchor or one of the schemes that `Tools.Url.IsNavigable` accepts (http, https, ftp, file, mailto, tel, sms). Any other address, such as a `javascript:` one, leaves its text without a link. An empty address stays a link to the current page. Markup read with `VisualMarkupOptions.Safe` refuses a link that is not `http`, `https`, `mailto` or an anchor before it reaches the renderer.

The media `Alt` field is the plain text of a media for attributes. The default image template emits an empty `alt`, and the CMS image template writes `Alt` into it. The `title` of a video frame or a PDF frame is `Alt`, or the caption as plain text when `Alt` is empty.

`ReferenceBlock`, `Reference`, `ReferenceValue`, `BreadcrumbItem` and `TableOfContentsEntry` carry their link already resolved: an address, a label, an optional icon and whether it is available. Preparing links once keeps rendering independent of repository paths and source identifiers. A breadcrumb's ancestry and availability are caller decisions, not a traversal of linked source pages.

Set `ReferenceBlock.Embedded` only for a page contained by the current page. Set `Page.HideEmbeddedPages` to omit those automatic widgets from HTML within that page. The nearest containing page owns this behavior, so a nested page's default `false` does not inherit suppression from an outer page. This is an explicit model control, not a Theme name. Ordinary block references, authored text links and inline references remain visible, and an independently rendered destination keeps its body. The source adapter supplies the containment distinction and behavior; it must not infer containment from a URL, title or source identifier. Plain-text reference output is unchanged.

Visible embedded references still use the `embedded_page.html` presentation slot; its default `{contents}` preserves the existing block-reference markup. Custom Themes can style that slot through the ordinary template cascade. The standalone renderer does not interpret application-specific CMS Tags.

## Database records and values

`Database.Properties` defines the ordered schema. Each `Property` has `Key`, `Label`, a presentation `Type` string (default `"text"`) and `Title`, which marks the property that holds the title of each record so that a card or a list line does not show the title twice. `Record` is a `Node` with the `Key`, `Title`, `Url`, `Icon`, `Cover`, `CoverPosition` and `ContentImage` that [database views](database-views.md) use, and its `Values`. A value names its property by key in `VisualValue.Property`; values that name none follow the order of the properties, aligned by index to that schema. A record without a value for a property renders it empty; the renderer does not infer a new schema from the values. In markup the records are the database's content, and the properties, views and sources are wrapped collections.

```mermaid
classDiagram
    direction LR
    Database --> "0..*" Property : Properties
    Database --> "0..*" Record : Records
    Node <|-- Record
    Record --> "0..*" VisualValue : Values
    class VisualValue {
        <<abstract>>
        string Property
    }
    VisualValue <|-- TextValue
    VisualValue <|-- ReferenceValue
    VisualValue <|-- FilesValue
    VisualValue <|-- CompoundValue
    VisualValue <|-- ComputedValue
    VisualValue <|-- PlaceValue
    Database --> "0..*" View : Views
    Database --> "0..*" DatabaseSource : Sources
    View --> "0..*" ViewColumn : Columns
    View --> "0..*" ViewGroup : Groups
    View --> DatabaseCard : Card
    View --> Chart : Chart
    View --> "0..*" DatabaseDashboardRow : Dashboard
    TextValue --> "0..*" Inline : Content, between strings
    ReferenceValue --> "0..*" Reference : References
    FilesValue --> "0..*" Media : Files
    CompoundValue --> "0..*" VisualValue : Values
    ComputedValue --> VisualValue : Value
```

The diagram emphasizes structured values; the full `VisualValue` family is:

| Value type | Properties | Meaning |
| --- | --- | --- |
| `EmptyValue` | None | Empty value. |
| `TextValue` | `Content` | Rich text. |
| `NumberValue` | `Number`, `Text` | A double, `double.NaN` when empty, and an optional prepared display text. |
| `BooleanValue` | `Value` | A boolean. |
| `DateValue` | `Date` | Date/range descriptor. |
| `PeopleValue` | `People` | Array of `Person`. |
| `FilesValue` | `Files` | Array of detached `Media` values. |
| `ChoiceValue` | `Choices` | Array of colored `Choice` labels. |
| `ReferenceValue` | `References`, `Block` | Prepared links; `Block` requests block instead of inline reference presentation in HTML. |
| `LinkValue` | `Url`, `Label` | Direct URL/email-style link with display text. |
| `PlaceValue` | `Name`, `Address`, `Latitude`, `Longitude` | A place. HTML shows the name and the address and carries the coordinates as data; text joins the name and the address. A map view places the records whose place has both coordinates (`double.NaN` when unset). |
| `CompoundValue` | `Values` | Ordered recursive values, such as a materialized array. |
| `ComputedValue` | `Value` | One already evaluated result, defaulting to `EmptyValue`. No formula or rollup computation occurs here. |
| `UnsupportedValue` | `Text`, `Diagnostic` | Prepared fallback and diagnostic for an unsupported value. A reader sees the text only. |

The types that describe views are `View`, `ViewLayout`, `ViewColumn`, `ViewGroup`, `DatabaseCard`, `DatabaseCardCover`, `DatabaseCardSize`, `TimelineScale`, `DatabaseSource`, `Chart`, `ChartType`, `Series`, `DatabaseDashboardRow` and `DatabaseDashboardWidget`. The [database views](database-views.md) guide describes their members and rendering.

## Rendering and theme API

These types consume the model or describe its output; they are not page children.

| Type | Public contract |
| --- | --- |
| `IRenderer<TOutput>` | `Render(PageBase, RenderOptions)` and `RenderSnippet(Node, RenderOptions)`. |
| `RecursiveRendererBase<TOutput>` | Abstract implementation with typed rendering hooks, recursion and a protected `RenderingContext`. Each render clones invocation state before dispatch. |
| `HtmlRenderer` | Concrete `RecursiveRendererBase<HtmlRenderResult>`; optionally accepts a `ThemeCatalog`. |
| `TextRenderer` | Concrete `RecursiveRendererBase<string>` for plain text. |
| `RenderOptions` | `Themes`, `Mode` (default `ReadOnly`), `Environment` (default `Offline`), `AssetBaseUrl`, `ThemeHosting` (default `Cdn`), `DocumentHeader` and `DocumentFooter`. |
| `RenderMode` | `ReadOnly` or `Editable`, selecting the relevant template variants. It does not connect edits to an application/source persistence service. |
| `RenderEnvironment` | `Offline` or `Online`, selecting resource resolution and environment variants. |
| `ThemeHosting` | `Cdn` or `Local`, selecting where online output loads its theme files from: each theme's `online_url` or the emitted assets. |
| `HtmlRenderResult` | `Html`, `Assets` and `SuppressFormatting`; the latter records a theme's downstream formatting request. |
| `RenderAsset` | `RelativePath`, `ContentType`, `ReadOnlyMemory<byte> Content`; in-memory theme resources for the caller to serve or export. |
| `ThemeOptions` | Optional `ThemesDirectory` containing named file overrides. |
| `ThemeCatalog` | Reads themes from a provider chain (by default the started Framework's, `ThemeCatalog.FrameworkThemes`) with optional disk overrides, `CreateSnapshot()` freezes a consistent view, and `CreateSession(...)` selects ordered themes, environment, mode and asset base. |
| `IThemeProvider` | A link of the chain of responsibility of themes: `ReadTheme(name)` returns a theme's files by path or asks `Next`; `GetThemeNames()` lists the whole chain. |
| `ThemeProviderBase` | Implements the chain; a provider supplies `ReadOwnTheme` and `GetOwnThemeNames`. |
| `BuiltInThemeProvider` | The renderer's embedded themes, read from the built-in ZIP; the renderer's `ModuleConfiguration` registers it as the last link. |
| `ThemeProviderServiceCollectionExtensions` | `AddThemeProvider(next => ...)` puts a module's provider in front of the chain registered before it. |
| `ThemeSession` | Read-only `Tokens`, `Assets`, `SuppressFormatting`, plus `GetTemplate(...)` and `Expand(...)`. |
| `ThemeException` | Reports invalid, unavailable or cyclic theme content. |
| `DatabaseViewContent` | The `Database`, `View`, `Columns`, `Rows` and `Groups` that one view shows, resolved from its keys. Both renderers build their views from it, and a subclass can do the same. |
| `VisualRenderingContext` | Per-call `Page`, `Options`, `RenderingStack`, `CurrentRenderingNode`, `CurrentIndex`, `GetParentRenderingNode()` and `GetAnchor(...)`. |
| `VisualMarkup`, `VisualMarkupOptions`, `VisualMarkupResult`, `VisualMarkupProblem` | Read markup into the model and write it back, with each problem at its line and column. `VisualMarkupOptions.Full` reads every element; `Safe` is for markup that strangers write. |
| `VisualPagePreparer`, `IVisualNodePreparer`, `VisualNodePreparerBase<TNode>`, `VisualPrepareContext` | Replace each block that needs preparing, such as a `Form`, with what it prepares into before rendering. |

`RenderSnippet` renders the supplied node without a page frame. A block is rendered inside a page made for it, without a title; a `Page` is rendered with `Frame = false` and `ShowTitle = false`, and another page with `Frame = false`. A `Record` cannot be rendered on its own. HTML snippets still need a host that loads the chosen styles/scripts.

Traversal state, generated anchors, counters, effective theme sessions and collected assets belong to one render invocation. The supplied model must be finite: recursive node containment or excessive depth throws, and recursive property values have their own guard. Separate calls can reuse a renderer without sharing traversal state, provided callers preserve their input objects.

To extend output, subclass `HtmlRenderer`, `TextRenderer` or `RecursiveRendererBase<TOutput>` and override the relevant typed rendering/template hooks. Existing concrete model records are sealed. New source concepts can usually project onto these types, `Template`, or an explicit `Unsupported`; merely declaring a new `Block` subtype does not add it to the base renderer's dispatch or to the markup vocabulary. Use a custom dispatch/unsupported hook when introducing such a type. Keep source access and business composition in the consuming application.
