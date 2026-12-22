# Text

String formatting with named tokens, type-converter parsing, casing and inflection, tokenizing, keyword extraction, Unicode block ranges and a fluent regular-expression builder.

`StringFormatter.FormatEx` extends `string.Format` with `{Name}` tokens, as [Token formatting](#token-formatting) describes. `Tools.Text` exposes the same formatting next to casing conversion (`ToCasing` with a `TextCasing` and a `FirstCharacterPolicy`), sentence enumeration, random strings, Base62 and Base32 conversion and optionally encrypted text compression. `GenericParser`, and `Tools.Parser` which forwards to it, parse a string into any type that has a `TypeConverter`, or into an enum.

`Inflector` pluralizes, singularizes and converts between Pascal, camel, underscored and dashed word forms. `RakeAlgorithm` scores candidate keywords in text with the RAKE method and an embedded English stop-word list. `StringTokenizer` splits a string by delimiter characters and walks the tokens. `FastStringBuilder` and `ParagraphBuilder` build strings from parts and sentences. `UnicodeRange` names the Unicode blocks as `ValueRange<char>` values. The `ReadableRex` subfolder builds regular expressions from readable fluent calls, starting from `RegexPattern.With`. The [TextWriters](../TextWriters/README.md) domain holds the `TextWriter` sinks and decorators.

## Token formatting

`Tools.Text.FormatEx(text, args)` formats like `string.Format`, and also replaces `{Name}` tokens. Positional items such as `{0}` and `{1:yyyy-MM-dd}` take `args` as usual, `{{` and `}}` are literal braces, and a dangling brace is kept rather than thrown on. A token may carry a format after a colon, as in `{Total:N2}`, which applies to the value its resolver returns. `Tools.Text.FormatEx` formats recursively: a value that holds tokens is formatted in turn, and a token name built from tokens, such as `{Alpha_{B}}`, is resolved after its parts. A token that leads back to itself stops instead of looping. `FormatWithDictionary` is not recursive unless asked.

Through the static members, a token is answered by the first of these that knows it. A token that none of them knows stays as written, braces included. An instance asks only its own resolvers, as [Formatting with chosen resolvers only](#formatting-with-chosen-resolvers-only) describes.

1. The caller's resolver, when one is given: `Tools.Text.FormatEx(text, token => ..., args)` with a function that returns null for a token it does not know, or `text.FormatWithDictionary(values)`. `Tools.Text.FormatEx(text, args)` has none, and asks the registered resolvers here.
2. When formatting recursively, a token name built from tokens, once its parts are filled.
3. The resolvers registered with `StringFormatter.RegisterResolver`, in the order they were registered. The built-in resolver comes first and knows `CurrentDate`, `CurrentYear` and `StartPath`. A started Framework adds those of its application module, listed in the [Product README](../../Sphere10.Framework.Application/Product/README.md#tokens), and removes them when it ends. A value they give for a token the caller's resolver did not know is written as it is, without the token's format.

The Framework's resolvers match token names without regard to case. In a started application, therefore, any text the product declares can hold tokens and is formatted when shown: assembly attributes, window titles, the about box, data folders and command-line help.

```csharp
// Before the Framework starts, only the built-in tokens resolve.
Tools.Text.FormatEx("Copyright {CurrentYear} {ProductName}");    // "Copyright 2026 {ProductName}"

var framework = Sphere10Framework.Instance
	.Build()
	.AddModule<ModuleConfiguration>();

using (framework.Start()) {
	// The product is the entry assembly's [AssemblyProduct] and version, here "Example Tool" 1.2.0.0.
	Tools.Text.FormatEx("Copyright {CurrentYear} {ProductName}"); // "Copyright 2026 Example Tool"
	Tools.Text.FormatEx("{ProductName} {ProductLongVersion}");    // "Example Tool 1.2.0.0"
}
```

A library that brings its own tokens implements `ITokenResolver`. Its `TryResolve(token, out value)` returns false for a token it does not know, so that the next resolver is asked. The first resolver to return true decides the token, and a null value writes nothing. A module registers the resolver as an `ITokenResolver` service, which the application module plugs into the formatter when the Framework starts and unplugs when it ends. Code outside the Framework's lifetime calls `StringFormatter.RegisterResolver` and `UnregisterResolver` itself. Registering an instance twice keeps its first place. `DictionaryTokenResolver` answers from a dictionary.

```csharp
public sealed class BuildTokenResolver : ITokenResolver {
	public bool TryResolve(string token, out object value) {
		value = token.ToUpperInvariant() switch {
			"BUILDMACHINE" => Environment.MachineName,
			_ => null
		};
		return value != null;
	}
}

// In a module's RegisterComponents.
serviceCollection.AddTransient<ITokenResolver, BuildTokenResolver>();
```

### Formatting with chosen resolvers only

The static members above are for text the whole process formats, whose resolvers modules plug in and out while it runs. Text whose tokens the caller decides, such as a form or a template a stranger wrote, is formatted by an instance instead. `new StringFormatter(resolvers)` asks only the resolvers it is given, in that order, and neither the built-in resolver nor the registered ones, so what it writes depends on nothing else. The first of them to return true decides a token, as among the registered resolvers, and a token none of them knows stays as written. An instance does not format a resolved value again unless it is created with `recursive: true`. `ActionTokenResolver` wraps a function that returns null for a token it does not know.

```csharp
var formatter = new StringFormatter(new ActionTokenResolver(token => token == "Name" ? "Ada" : null));
formatter.Format("{Name} {CurrentYear} {StartPath}");   // "Ada {CurrentYear} {StartPath}"
Tools.Text.FormatEx("{CurrentYear}");                   // "2026"
```

## Contents

| Type | Kind | Purpose |
|---|---|---|
| [`ActionTokenResolver`](ActionTokenResolver.cs) | class | `ITokenResolver` that answers through a function, for building a `StringFormatter` from values at hand. |
| [`DictionaryTokenResolver`](DictionaryTokenResolver.cs) | class | `ITokenResolver` that looks tokens up in a dictionary. |
| [`FastStringBuilder`](FastStringBuilder.cs) | class | Collects appended, prepended and inserted strings in a list and joins them once in `ToString()`. |
| [`FirstCharacterPolicy`](FirstCharacterPolicy.cs) | enum | Flags for which characters may start an identifier produced by `Tools.Text.ToCasing`, with `HtmlDomObj` and `CSharpVar` presets. |
| [`GenericParser`](GenericParser.cs) | static class | `Parse`, `TryParse` and `SafeParse` from a string to any type with a `TypeConverter`, or to an enum. |
| [`Inflector`](Inflector.cs) | static class | English pluralization and singularization plus title, human, Pascal, camel, underscore, dash and ordinal word forms. |
| [`ITokenResolver`](ITokenResolver.cs) | interface | Resolves a named format token to a value for `StringFormatter`. |
| [`ParagraphBuilder`](ParagraphBuilder.cs) | class | Builds text from trimmed sentences, converted to sentence case by default, with paragraph breaks between paragraphs. |
| [`RakeAlgorithm`](RakeAlgorithm.cs) | class | RAKE keyword extraction that scores candidate phrases in text samples against a stop-word list. |
| [`StringFormatter`](StringFormatter.cs) | class | An instance's `Format` resolves `{Name}` tokens through its own resolvers only. The static `FormatEx` and `FormatWithDictionary` resolve them through the caller's resolver and the ordered registry of `RegisterResolver` and `UnregisterResolver`, optionally recursively, alongside positional arguments. |
| [`StringTokenizer`](StringTokenizer.cs) | class | Splits a string by delimiter characters and walks the tokens with `NextToken`, `PeekToken` and `SkipToken`. |
| [`StringWriterEx`](ExtentedStringWriter.cs) | class | `StringWriter` that reports a chosen `Encoding` instead of UTF-16. |
| [`TextBank`](TextBank.cs) | class | List of the string forms of objects that can be searched for substrings. |
| [`TextCasing`](TextCasing.cs) | enum | Target casings `PascalCase`, `CamelCase`, `SnakeCase` and `KebabCase`. |
| [`Tools.Parser`](ParseTool.cs) | tools | `Parse`, `TryParse` and `SafeParse` that forward to `GenericParser`. |
| [`Tools.Text`](TextTool.cs) | tools | Casing conversion, identifier to Title Case words (`ToTitleCaseWords`), word wrap and indentation (`WordWrap`, `Indent`, `WrapAndIndent`), sentence search, token formatting, random strings, Base62 and Base32, byte conversion and text compression helpers. |
| [`UnicodeRange`](UnicodeRange.cs) | static class | Named `ValueRange<char>` values for the Unicode blocks, from `BasicLatin` onwards. |

### ReadableRex

| Type | Kind | Purpose |
|---|---|---|
| [`RegexAlternation`](ReadableRex/RegexAlternation.cs) | class | Alternation and conditional constructs reached through `RegexPattern.Choice`. |
| [`RegexLazyQuantifier`](ReadableRex/RegexLazyQuantifier.cs) | class | Lazy forms of the quantifiers, reached through `RegexQuantifier.Lazy`. |
| [`RegexPattern`](ReadableRex/RegexPattern.cs) | class | Fluent regular-expression builder with literals, character classes, groups, sets and anchors that converts to a pattern string. |
| [`RegexQuantifier`](ReadableRex/RegexQuantifier.cs) | class | Repetition counts for the preceding element, reached through `RegexPattern.Repeat`. |
| [`RegexRange`](ReadableRex/RegexRange.cs) | class | Character ranges such as `Of('a', 'z')` and `AnyLetter` for use inside sets. |
