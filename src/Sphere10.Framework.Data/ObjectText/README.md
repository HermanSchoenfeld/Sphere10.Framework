# ObjectText

One formatter that writes any object graph as Text, a flat single line, Markdown, JSON, XML or CSV, so an application turns its objects into text in a single place rather than building strings for each screen, copy command or export.

`ObjectTextFormatter` describes a value once, through the `JsonTypeInfo` of its `JsonSerializerOptions`, and every format writes that description. `[JsonIgnore]` and `[JsonPropertyName]` therefore apply to all six formats, and an application published with Native AOT passes options whose resolver includes its source-generated context. Each value is described by its runtime type, so a member declared as `object` shows what it holds. A member's caption is its `DisplayNameAttribute`, otherwise its name in Title Case words through `Tools.Text.ToTitleCaseWords`. A scalar reads "Unavailable" when null, an enum its `Tools.Enums.GetDisplayText`, a date its UTC round-trip form and any other value its invariant-culture text. A getter that throws reads as a missing value, and a repeated reference as its `ToString`.

Text and Markdown write an object's scalar members as an Item and Value table and each nested object or list under its own heading, one level down. A nested member whose `DisplayNameAttribute` is empty is written in place, without a heading, which lets an envelope type carry its content at its own level. A scalar on its own is written as its text, so that copying a single value copies the value itself. A list of objects is a table over the union of its entries' members, starting with the element type's members, so an empty list still shows its columns above "NO DATA". Markdown escapes every cell as literal text. Plain text writes tables as tab-separated lines with `\t` and `\n` for tabs and line breaks inside a cell, and an Item and Value table without its column line. XML names the root after the value's type (`Items` for a list, `Object` for an anonymous type), gives each member an element named after its serialized name and each entry an `Item` element. CSV writes a list as rows, an object as one row and a scalar as one cell, writes a nested value in its cell as a flat single line and keeps a cell that starts like a spreadsheet formula literal with a leading apostrophe.

A flat single line writes an object as `Caption: value` pairs separated by commas, a nested object in braces, a list in brackets and a line break or tab inside a value as a space, as in `Name: Alpha, Owner: {Name: Bob, Id: 7}, Tags: [a, b]`. The outermost object has no braces, a member with an empty display name is written in place, and a title leads the line followed by an em dash. Table cells in Text and Markdown and CSV cells write a nested object or list the same way.

An application writes through the static methods `ToText`, `ToFlatSingleLine`, `ToMarkdown`, `ToJson`, `ToXml`, `ToCsv` and `FormatAs`, which use `ObjectTextFormatter.Current`. That is `Default`, a reflection formatter, unless a scope has made another formatter current. A product registers its formatter as an `ObjectTextFormatter` service, and the Application module's `OnInitialize` enters it with `EnterCurrentScope` while its `OnFinalize` leaves it, as it plugs token resolvers in and out. A scope disposed out of order leaves a later formatter current. An instance writes with its own options through `Format(value, format, title)`.

`FormatTokens(text, value)` fills `{Member}` tokens from an object's members through `StringFormatter`, without formatting a member's text again. A token is a serialized member name, matched without regard to case, or a path such as `{Owner.Name}`. A member reads as its own flat single line, `{Owner:Json}` names another format, and a formattable member takes any other format string as its own, such as `{SampledAtUtc:yyyy-MM-dd}`. It formats through a `StringFormatter` instance that asks only the object, so a token the object does not have stays as written, the Framework's own tokens such as `{ProductName}` and `{StartPath}` included, and a text taken from a user never reads host values. `CreateTokenResolver(value)` returns the `ObjectTextTokenResolver` behind it.

```csharp
// In the product's module: services.AddSingleton<ObjectTextFormatter, DiagnosticTextFormatter>();
var markdown = ObjectTextFormatter.ToMarkdown(processes, "Processes");
var line = ObjectTextFormatter.ToFlatSingleLine(process); // "Name: explorer.exe, Id: 4120, Modules: [ntdll.dll, kernel32.dll]"
var caption = ObjectTextFormatter.FormatTokens("{Name} ({Id}) on {ProductName}", process); // "explorer.exe (4120) on {ProductName}"
var xml = new ObjectTextFormatter(options).Format(process, ObjectTextFormat.Xml, "Process");
var filter = ObjectTextFormatter.GetFileFilter(ObjectTextFormat.Csv); // "CSV (*.csv)|*.csv"
```

A subclass changes how scalars read through `FormatScalar`, captions through `GetCaption`, and which serialized objects are written as single values through `IsScalar`.

## Contents

| Type | Kind | Purpose |
|---|---|---|
| [`ObjectTextFormat`](ObjectTextFormat.cs) | enum | The six text forms, with "Flattened Text", "JSON", "XML" and "CSV" as their display text. |
| [`ObjectTextFormatter`](ObjectTextFormatter.cs) | class | Writes an object graph in any `ObjectTextFormat`, through static methods over the current formatter or an instance's own options, fills `{Member}` tokens, and gives each format's file extension and dialog filter. |
| [`ObjectTextTokenResolver`](ObjectTextTokenResolver.cs) | class | `ITokenResolver` whose tokens are an object's members and member paths, written by a formatter. |
