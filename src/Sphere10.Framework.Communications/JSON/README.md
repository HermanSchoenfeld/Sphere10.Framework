# JSON Converters

Provides Newtonsoft.Json converters for hexadecimal byte arrays, for integers written in decimal or `0x` hexadecimal, and for objects whose type one of their members names.

`JsonSubTypeConverter` reads a JSON object as the subtype that its discriminator member selects. Put it on the base class or interface with the JSON name of the discriminator, and list the subtypes beside it:

```csharp
using Newtonsoft.Json;
using Sphere10.Framework.Communications;

[JsonConverter(typeof(JsonSubTypeConverter), "type")]
[JsonSubType(typeof(Circle), "circle")]
[JsonSubType(typeof(Square), "square")]
[JsonFallbackSubType(typeof(UnknownShape))]
public abstract class Shape {
	[JsonProperty("type")]
	public string Type { get; set; }
}

public class Circle : Shape { }
public class Square : Shape { }
public class UnknownShape : Shape { }

var shape = JsonConvert.DeserializeObject<Shape>("""{ "type": "circle" }""");   // a Circle
```

A subtype needs a parameterless constructor. It may carry the converter itself with another discriminator, by which it is then resolved further. An object whose discriminator selects nothing is read as the fallback subtype, or as the requested type when none is declared. Declared this way the converter only reads, so the discriminator is written when the type has a member for it.

A string member gets the text that was written, also when it looks like a date, which a reader left to its defaults would turn into a date in another format; a date member is still read from its string. A converter of your own that loads a value before it reads it keeps the text the same way with `reader.LoadTokenAsWritten()` from `JsonReaderExtensions`.

A hierarchy whose subtypes have no member for the discriminator asks the converter to write it, with a second argument of `true`:

```csharp
[JsonConverter(typeof(JsonSubTypeConverter), "type", true)]
[JsonSubType(typeof(Circle), "circle")]
[JsonSubType(typeof(Square), "square")]
public abstract class Shape { }

var json = JsonConvert.SerializeObject(new Shape[] { new Circle() });   // [{"type":"circle"}]
```

The converter then writes the discriminator that the declaration lists for the object's type, followed by the object's members as the serializer's contract describes them. It honours the member order, a member's own converter, `ShouldSerialize` and `Specified` members and the null and default value handling. It does not write type names, reference identities or extension data, and it refuses an object whose type the declaration does not list.

Apply `[JsonConverter(typeof(ByteArrayHexConverter))]` to `byte[]` members of JSON-RPC argument and result types so both sides exchange them as hex strings. `HexadecimalValueConverterReader` converts `int`, `uint`, `long` and `ulong` values. It reads a string that starts with `0x` as base 16 and any other value as base 10, and it writes the value's decimal text unchanged. Both converters are in the `Sphere10.Framework.Communications` namespace and serve the [RPC](../RPC/README.md) layer.

## Contents

| Type | Kind | Purpose |
|---|---|---|
| [`ByteArrayHexConverter`](ByteArrayHexConverter.cs) | class | `JsonConverter<byte[]>` that writes and reads byte arrays as hexadecimal strings |
| [`HexadecimalValueConverterReader`](HexadecimalValueConverterReader.cs) | class | Sealed `JsonConverter` that reads 32-bit and 64-bit integers from decimal or `0x`-prefixed hexadecimal text |
| [`JsonFallbackSubTypeAttribute`](JsonFallbackSubTypeAttribute.cs) | class | Names the subtype that `JsonSubTypeConverter` reads when the discriminator selects no other |
| [`JsonReaderExtensions`](JsonReaderExtensions.cs) | class | Loads the value at a `JsonReader` as a token whose strings keep the text that was written |
| [`JsonSubTypeAttribute`](JsonSubTypeAttribute.cs) | class | Names a subtype and the discriminator value that selects it for `JsonSubTypeConverter` |
| [`JsonSubTypeConverter`](JsonSubTypeConverter.cs) | class | `JsonConverter` that reads a JSON object as the subtype its discriminator member selects, and writes the discriminator when asked to |
