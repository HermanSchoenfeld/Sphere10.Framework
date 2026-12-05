# Text

String formatting with named tokens, type-converter parsing, casing and inflection, tokenizing, keyword extraction, Unicode block ranges and a fluent regular-expression builder.

`StringFormatter.FormatEx` extends `string.Format` with `{Name}` tokens, as [Token formatting](#token-formatting) describes. `Tools.Text` exposes the same formatting next to casing conversion (`ToCasing` with a `TextCasing` and a `FirstCharacterPolicy`), sentence enumeration, random strings, Base62 and Base32 conversion and optionally encrypted text compression. `GenericParser`, and `Tools.Parser` which forwards to it, parse a string into any type that has a `TypeConverter`, or into an enum.

`Inflector` pluralizes, singularizes and converts between Pascal, camel, underscored and dashed word forms. `RakeAlgorithm` scores candidate keywords in text with the RAKE method and an embedded English stop-word list. `StringTokenizer` splits a string by delimiter characters and walks the tokens. `FastStringBuilder` and `ParagraphBuilder` build strings from parts and sentences. `UnicodeRange` names the Unicode blocks as `ValueRange<char>` values. The `ReadableRex` subfolder builds regular expressions from readable fluent calls, starting from `RegexPattern.With`. The [TextWriters](../TextWriters/README.md) domain holds the `TextWriter` sinks and decorators.

## Token formatting

`Tools.Text.FormatEx(text, args)` formats like `string.Format`, and also replaces `{Name}` tokens. Positional items such as `{0}` and `{1:yyyy-MM-dd}` take `args` as usual, `{{` and `}}` are literal braces, and a dangling brace is kept rather than thrown on. A token may carry a format after a colon, as in `{Total:N2}`, which applies to the value its resolver returns. `Tools.Text.FormatEx` formats recursively: a value that holds tokens is formatted in turn, and a token name built from tokens, such as `{Alpha_{B}}`, is resolved after its parts. A token that leads back to itself stops instead of looping. `FormatWithDictionary` is not recursive unless asked.

A token is answered by the first of these that knows it. A token that none of them knows stays as written, braces included.

1. The caller's resolver, when one is given: `Tools.Text.FormatEx(text, token => ..., args)` with a function that returns null for a token it does not know, or `text.FormatWithDictionary(values)`.
2. The resolvers registered with `StringFormatter.RegisterResolver`, in the order they were registered. The built-in resolver comes first and knows `CurrentDate`, `CurrentYear` and `StartPath`. A started Framework adds those of its application module, listed in the [Product README](../../Sphere10.Framework.Application/Product/README.md#tokens), and removes them when it ends.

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

A library that brings its own tokens implements `ITokenResolver`. Its `TryResolve(token, out value)` returns false, or a null value, for a token it does not know, so that the next resolver is asked. A module registers the resolver as an `ITokenResolver` service, which the application module plugs into the formatter when the Framework starts and unplugs when it ends. Code outside the Framework's lifetime calls `StringFormatter.RegisterResolver` and `UnregisterResolver` itself. Registering an instance twice keeps its first place. `DictionaryTokenResolver` answers from a dictionary.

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

## Contents

| Type | Kind | Purpose |
|---|---|---|
| [`DictionaryTokenResolver`](DictionaryTokenResolver.cs) | class | `ITokenResolver` that looks tokens up in a dictionary. |
| [`FastStringBuilder`](FastStringBuilder.cs) | class | Collects appended, prepended and inserted strings in a list and joins them once in `ToString()`. |
| [`FirstCharacterPolicy`](FirstCharacterPolicy.cs) | enum | Flags for which characters may start an identifier produced by `Tools.Text.ToCasing`, with `HtmlDomObj` and `CSharpVar` presets. |
| [`GenericParser`](GenericParser.cs) | static class | `Parse`, `TryParse` and `SafeParse` from a string to any type with a `TypeConverter`, or to an enum. |
| [`Inflector`](Inflector.cs) | static class | English pluralization and singularization plus title, human, Pascal, camel, underscore, dash and ordinal word forms. |
| [`ITokenResolver`](ITokenResolver.cs) | interface | Resolves a named format token to a value for `StringFormatter`. |
| [`ParagraphBuilder`](ParagraphBuilder.cs) | class | Builds text from trimmed sentences, converted to sentence case by default, with paragraph breaks between paragraphs. |
| [`RakeAlgorithm`](RakeAlgorithm.cs) | class | RAKE keyword extraction that scores candidate phrases in text samples against a stop-word list. |
| [`StringFormatter`](StringFormatter.cs) | static class | `FormatEx` and `FormatWithDictionary` that resolve `{Name}` tokens through resolvers, optionally recursively, alongside positional arguments, and the ordered resolver registry of `RegisterResolver` and `UnregisterResolver`. |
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
