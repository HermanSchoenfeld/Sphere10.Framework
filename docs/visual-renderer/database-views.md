# Database views

A `Database` holds properties and records. Its `Views` say how those records are shown: as a table, a list, cards, a board, a calendar, a timeline, a chart, a map, a form or a dashboard of other views. The renderer shows what a view names. It does not filter, sort, group or count: the rows of a view, the rows of each group and the figures of a chart are prepared by the caller.

A database without views renders as the one table it always was, with the same markup.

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
				new TextValue { Property = "name", Content = ["Harbour bridge inspection"] },
				new ChoiceValue { Property = "status", Choices = [new Choice { Label = "Done", Color = Color.Green }] },
				new DateValue { Property = "dates", Date = new Date { Start = new DateTimeOffset(2026, 11, 6, 0, 0, 0, TimeSpan.Zero), Time = false } }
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
```

The same database in markup:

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

`Database` is left out of `VisualMarkupOptions.Safe`, so markup that strangers write cannot hold one.

## What a view names

| Member | Meaning |
| --- | --- |
| `Key`, `Name` | The identity of the view, which a dashboard widget names, and the label of its tab. |
| `Layout` | One `ViewLayout`: `Table`, `Board`, `Gallery`, `List`, `Calendar`, `Timeline`, `Chart`, `Map`, `Form` or `Dashboard`. |
| `Source` | The key of a `DatabaseSource` whose properties and records the view shows in place of the database's own. An unknown key shows no records. |
| `Columns` | The properties shown, in order, by `ViewColumn.Key`, each with an optional `Width` in CSS pixels and `Wrap`. Null shows every property. A key without a property is skipped. |
| `Rows` | The keys of the records shown, in order. Null shows every record. A key without a record is skipped, and the first record with a key is the one it names. |
| `Groups` | `ViewGroup` values, each with a `Label`, a `Color` and the keys of its `Rows`. A grouped view shows its groups and ignores `Rows`. |
| `WrapCells` | Whether the cells of a table view wrap. |
| `Card` | How a gallery or a board shows a row: the `Cover` source (`None`, `PageCover`, `PageContent` or `Column` with `CoverColumn`), `Size`, `FitCover` and `Compact`. |
| `DateColumn`, `EndDateColumn` | The column that places a row on a calendar or a timeline, and the column that ends its bar when the first holds no range. |
| `TimelineScale`, `WeekCalendar`, `ShowWeekends` | The scale of a timeline, and whether a calendar shows a week and its weekend days. |
| `PlaceColumn` | The column of `PlaceValue` values that places a row on a map. |
| `Chart` | The prepared `Chart` of a chart view. |
| `Dashboard` | The `DatabaseDashboardRow` rows of `DatabaseDashboardWidget` values of a dashboard view, each naming a view by key with an optional `Width` in twelfths. |
| `Widget` | The view is shown only where a dashboard places it, never as a tab. |
| `Url` | The address of a form that can be filled in elsewhere. |

A record is named by `Record.Key`. A record without a key is shown only by a view of every record, which is a view with neither `Rows` nor `Groups`. `Title`, `Url` and `Icon` give a record its linked title in a list, a card, a calendar, a timeline and a map; `Cover` and `ContentImage` give a card its cover. A record's `Values` each name their property by `VisualValue.Property`; values that name none follow the order of the properties.

## How views are rendered

Several views render as one tab strip with a panel for each view, in the markup of [tabbed content](tabs.md): every panel is in the page, so the page reads in full without scripts and prints in full. One view renders without a strip, and shows its name only when the database has a title. `Title` and `Icon` render above the views.

| Layout | Rendering | Without scripts |
| --- | --- | --- |
| Table | The ordinary database table, with sorting and paging. A grouped table has a body for each group under a heading with its count. `ViewColumn.Width` sets the width of a column; a table wider than the page scrolls on its own. | The same table. |
| List | A line for each row: its linked title, then its other values. | The same list. |
| Gallery | A grid of cards. Each card has an optional cover, the linked title and the values of the view's columns. | The same cards. |
| Board | A column of cards for each group, scrolling sideways when the columns exceed the page. A board without groups is drawn as a gallery of its cards. | The same columns. |
| Calendar | A month or a week drawn by FullCalendar, with each dated row on its day or range. | The dated rows as a list, each led by its date. |
| Timeline | Bars drawn by Frappe Gantt at the scale of the view, coloured by group. | The same list, by group. |
| Chart | A column, bar, line or donut chart drawn by Chart.js from the prepared categories and series. `Number` shows one figure and its caption and needs no script. | The figures as a table. |
| Map | A map drawn by Leaflet with a marker for each row whose place has coordinates. An offline page shows the list of places only. | The places as a list: title, name and address. |
| Form | The labels and empty, disabled fields of the view's columns, with a link to `Url`. | The same form. |
| Dashboard | A twelve-column grid. Each widget shows the view it names, at its `Width` in twelfths, and stacks on a narrow screen. The widgets without a width share evenly what the sized widgets of their row leave, so a row is filled. | The same grid. |

Content that is missing degrades quietly. A view without rows shows "No records"; a view that names an unknown source, column or row skips it; a calendar, a timeline or a map without its column shows its rows as a list; a chart without categories or series and a dashboard without widgets show the same empty line. A widget that names no view is left out. A dashboard never places another dashboard.

The address of a row, a form or a file becomes a link only when following it navigates: a relative address or one of the schemes that `Tools.Url.IsNavigable` accepts (http, https, ftp, file, mailto, tel, sms). Any other address, such as a `javascript:` one, leaves the title or file name as text, and the data of a drawn view carries no address for it. A figure of a chart or a coordinate that is not a finite number counts as missing.

A value renders in a compact form inside a list, a card and a view's table: a checkbox for a boolean, a thumbnail for an image file, a named link for another file, badges for choices, and comma-separated people, references and compound values. Empty values are left out of lists and cards.

`TextRenderer` renders the title, then each view that is not a widget under its name. Rows are lines of tab-separated values under the labels of the columns, groups are headed by their label and count, a chart is its figures, a form is the labels of its fields and a dashboard is the views it places.

## Libraries

The calendar, timeline, chart and map are drawn by libraries that ship in the `default` theme's `resources` folder. A page loads none of them until a view that needs one is shown, and a page without such a view never loads them.

| Layout | Library | Files |
| --- | --- | --- |
| Calendar | FullCalendar 6.1.22 | `resources/fullcalendar/index.global.min.js` |
| Timeline | Frappe Gantt 1.2.2 | `resources/frappe-gantt/frappe-gantt.umd.js`, `frappe-gantt.css` |
| Chart | Chart.js 4.6.3 | `resources/chartjs/chart.umd.min.js` |
| Map | Leaflet 1.9.4 | `resources/leaflet/leaflet.js`, `leaflet.css`, `images/` |

A view's template names its files in `data-ln-require-script` and `data-ln-require-style` through `{theme://resources/...}` tokens, so they resolve like every other theme file: to the emitted assets offline or with `ThemeHosting.Local`, and to the theme's `online_url` otherwise. The licences travel with the files and are listed in the project's `THIRD-PARTY-NOTICES.md`.

The data of a view is JSON in a `<script type="application/json">` element inside it. The renderer never writes executable script from the content of a row, and the JSON encoder escapes `<`, `>` and `&`. `InitializeDatabaseViews()` in `ln.js` reads that data, loads the files once and draws the view; it is also `window.localNotionDatabaseViews.initialize(root)`. It can run again for the same page, skips a view that is hidden and draws it when its tab is shown, and releases its drawings through the [page lifecycle](renderer-themes.md#page-lifecycle). A drawn view has the class `ln-database-live-ready`, which hides its fallback. When a library cannot load, the fallback stays.

### Map tiles

A map needs a tile service. The `default` theme's configuration has two tokens for it:

| Token | Offline | Online |
| --- | --- | --- |
| `MapTileUrl` | Empty | `https://tile.openstreetmap.org/{z}/{x}/{y}.png` |
| `MapTileAttribution` | Empty | The OpenStreetMap attribution |

An offline page has no tile service, so `database_map.offline.html` is the list of places. A site with more than light traffic should override both tokens in its own theme's `.config.json` with a tile service it is entitled to use. No template names a tile service or a CDN.

## Templates

Every template has an editable variant in `.root/editable`. A Theme overrides any of them through the ordinary cascade.

| Template | Tokens |
| --- | --- |
| `database_views` | `object_id`, `title`, `tabs_attribute`, `contents` |
| `database_title` | `icon`, `text` |
| `database_view` | `view_id`, `view_key`, `layout`, `label`, `contents` |
| `database_view_label` | `name` |
| `database_empty` | None |
| `database` (table view) | `object_id`, `database_attributes`, `header`, `contents`, as for a database without views |
| `database_table`, `database_table_group` | `database_attributes`, `header`, `contents`; `column_count`, `heading`, `count`, `contents` |
| `database_group` | `heading`, `count`, `contents` |
| `database_list`, `database_list_item` | `contents`; `object_id`, `url`, `lead`, `icon`, `title`, `properties` |
| `database_property` | `name`, `property_type`, `contents` |
| `database_checkbox`, `database_thumbnail`, `database_file` | `checked`; `url`, `alt_text`; `url`, `filename` |
| `database_gallery` | `size`, `contents` |
| `database_card`, `database_card_cover` | See below |
| `database_board`, `database_board_column` | `contents`; `heading`, `count`, `contents` |
| `database_calendar` | `data`, `contents` |
| `database_timeline` | `data`, `legend`, `contents` |
| `database_chart`, `database_chart_number` | `data`, `canvas_attributes`, `caption`, `caption_text`, `contents`; `figure`, `caption` |
| `database_map`, `database_map.offline` | `data`, `contents`, and the `MapTileUrl` and `MapTileAttribution` tokens of the theme |
| `database_form`, `database_form_field` | `contents`, `link`; `label`, `property_type`, `input_type` |
| `database_dashboard`, `database_dashboard_row`, `database_widget` | `contents`; `row_attributes`, `contents`; `layout`, `span`, `name`, `contents` |
| `place` | `name`, `address`, `latitude`, `longitude` |

### The card template

A site restyles the cards of a gallery or a board by overriding `database_card.html` and, for the cover, `database_card_cover.html`.

| Token | Content |
| --- | --- |
| `object_id`, `source_id`, `object_type`, `type` | The identity of the record, from its `Id`, `SourceId`, `ObjectType` and `SourceType`. `object_id` is unique in the page even when several views show the same row. |
| `size` | `small`, `medium` or `large`, from `DatabaseCard.Size`. |
| `density` | `compact` or `comfortable`, from `DatabaseCard.Compact`. |
| `cover` | The rendered `database_card_cover`, or nothing when the card has no cover image. |
| `icon` | The rendered icon of the row, or nothing. |
| `title` | The title of the row, linked to its `Url` when it has one, or "Untitled". |
| `url` | The address of the row, or nothing. |
| `properties` | The rendered `database_property` of each column of the view that has a value, without the property marked `Property.Title`. |

`database_card_cover` receives `url` and `fit`, which is `contain` when `DatabaseCard.FitCover` is set and `cover` otherwise.

The stylesheet rules are in the "Database views" section of `ln.css`. Keep `data-ln-database-live`, the `data-ln-require-*` attributes, the JSON script element, `.ln-database-canvas` and `.ln-database-fallback` when overriding the template of a drawn view, and the `ln-tabs`, `data-ln-tab` and `data-ln-tab-label` hooks of the strip and its panels.

## Verifying

`DatabaseViewRenderingTests` covers every layout, grouping, sources, widgets and degenerate input, and `PlainTextRenderingTests` the text form. `DemonstrationPageTests` is an explicit fixture that writes a page with a view of every layout, and a page of authored sizes, for viewing in a browser. It writes under the folder named by the `VISUAL_RENDERER_DEMO_DIRECTORY` environment variable, or the test work directory:

```powershell
dotnet test tests/Sphere10.Framework.Web.VisualRenderer.Tests/Sphere10.Framework.Web.VisualRenderer.Tests.csproj --filter "FullyQualifiedName~DemonstrationPageTests"
```

Serve the written folder from a static file server to view the online pages; the offline pages also open from the folder.
