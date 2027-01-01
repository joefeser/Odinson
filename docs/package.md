# Odinson

Lightning-fast JSON for .NET. Put `[Json]` on a type and get the reader and writer a
performance expert would write for it.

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
- `TryFromJson` reads without exceptions, and says what is wrong and where.
- Classes, records, structs, constructors, `required` and `init` members, enums as
  numbers or names, numbers in strings, collections and dictionaries.
- Derived types, and `JsonAny` for JSON that no type describes.
- `[JsonPropertyName]`, `[JsonIgnore]` and other attributes of
  `System.Text.Json.Serialization` keep their meaning.
- Your own formats: a converter is two static methods, called directly.
- Generated C# without reflection, for Native AOT, trimming and WebAssembly too.

Input is treated as System.Text.Json treats it by default. It needs .NET 10 or later.

## Documentation

- [Your first type](https://github.com/zion-sati/Odinson/blob/main/docs/usage.md#your-first-type)
- [How to do each thing](https://github.com/zion-sati/Odinson/blob/main/docs/usage.md)
- [Moving from System.Text.Json](https://github.com/zion-sati/Odinson/blob/main/docs/from-system-text-json.md)
- [API and compiler messages](https://github.com/zion-sati/Odinson/blob/main/docs/reference.md)
- [Samples](https://github.com/zion-sati/Odinson/tree/main/samples)
- [Benchmarks](https://github.com/zion-sati/Odinson#less-work-less-time)
