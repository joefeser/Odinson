# Odinson

Lightning-fast JSON for .NET. Put `[Json]` on a type and get the reader and writer you
would have written by hand.

```csharp
using Odinson;

[Json]
public partial record Order(int Id, string Customer, decimal Total);

Order? order = Order.FromJson(utf8Bytes);
string json = order!.ToJson();
```

- Reads UTF-8 bytes, text and streams. Writes to buffers, streams, bytes and text.
- Reads and writes streams asynchronously too, and long arrays and JSON lines one element
  at a time.
- Classes, records, structs, constructors, `required` and `init` members, enums,
  collections and dictionaries.
- `[JsonPropertyName]`, `[JsonIgnore]` and other attributes of
  `System.Text.Json.Serialization` keep their meaning.
- Generated C# without reflection, for Native AOT, trimming and WebAssembly too.

Input is treated as System.Text.Json treats it by default. This is a preview: names can
still change. It needs .NET 10 or later.

[Documentation, benchmarks and roadmap](https://github.com/zion-sati/Odinson)
