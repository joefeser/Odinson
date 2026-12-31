<p align="center"><img src="assets/odinson.svg" alt="Odinson: lightning-fast JSON for .NET" width="640"></p>

<h3 align="center">Every other JSON library is doomed.</h3>

<p align="center">Put <code>[Json]</code> on a type. Get the parser you would have written by hand.</p>

<p align="center">
<img src="https://img.shields.io/badge/status-in%20development-orange" alt="Status: in development">
<a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-blue" alt="License: MIT"></a>
</p>

```csharp
using Odinson;

[Json]
public partial record Order(int Id, string Customer, decimal Total);

var order = Order.FromJson(utf8Bytes);
order.WriteJson(buffer);

order = await Order.FromJsonAsync(stream, cancellationToken);
await order.WriteJsonAsync(stream, cancellationToken);
```

No options object. No context class. No reflection. The compiler writes plain C#
for exactly the types you marked, and you can step into every line of it.

> **Odinson is in development and is not on NuGet yet.** The numbers below come
> from the working prototype. The API shown here is the design, and names can
> still change. **Star or watch the repository to hear about the first preview.**

## A third of the work

JSON arrives as UTF-8. Odinson reads the bytes where they are and puts the values
straight into your object, with no converters, metadata or lookups in between.

Replaying a stream of small JSON events on .NET 11:

| | Instructions per event | |
| --- | ---: | :--- |
| System.Text.Json, source generated | 2,395 | `██████████████████████` |
| **Odinson prototype** | **721** | `███████` |

## A fraction of the size

Made for Native AOT, WebAssembly and anywhere else you ship every byte. The size
of a complete program with ten record types, compiled to WebAssembly for speed:

| | Program | Each further type |
| --- | ---: | ---: |
| System.Text.Json, source generated | 1,843 KB | + 49 KB |
| **Odinson prototype** | **283 KB** | **+ 2.4 KB** |

Your types cost what handwritten code costs. Nothing else comes along.

<details>
<summary>How these were measured</summary>

- **Work:** x64 instructions counted on .NET 11, from the UTF-8 bytes of each event
  to the updated state. The events are tiny objects, where overhead per call matters
  most. Instructions are not time, and larger documents will show other ratios.
- **Size:** uncompressed modules compiled with
  [NetWasm](https://github.com/zion-sati/NetWasm) at `-O3`. Every record has six
  properties of mixed types, and "each further type" is the average from 10 to 30
  types. An empty program is 43 KB.
- Both versions of each program do the same work and print the same results.
- The benchmarks will be published with the first preview, so you can run them on
  your own data.

</details>

## Everything you need, nothing you don't

**Your own formats.** A converter is two static methods. The generated code calls
them directly: no converter object, no lookup.

```csharp
public static class MoneyConverter
{
    public static Money Read(ref JsonReader reader) => new(reader.GetDecimal());
    public static void Write(ref JsonWriter writer, Money value) => writer.WriteNumber(value.Amount);
}

[Json]
public partial record Invoice([property: JsonConverter(typeof(MoneyConverter))] Money Total);
```

**Streams of any length.** `Order.FromJsonArrayAsync(stream)` hands you a large array one
element at a time. `FromJsonLinesAsync` does the same for newline-delimited JSON.

**Polymorphism, after the first preview.** List the types once. The type's name may stand anywhere in the
object, not only first.

```csharp
[Json]
[JsonDerivedType(typeof(Cat), "cat")]
[JsonDerivedType(typeof(Dog), "dog")]
public abstract partial record Animal(string Name);
```

**Dictionaries and free-form JSON.** Read into `Dictionary<string, T>`, or into a
small `JsonValue` struct when you don't know what is coming.

**The attributes you know.** `[JsonPropertyName]`, `[JsonIgnore]` and friends from
`System.Text.Json.Serialization` mean the same here.

**Pay for what you use.** A feature that a type doesn't ask for adds no code to your
program.

## Should I use it?

| Odinson is for you if | Stay with System.Text.Json if |
| --- | --- |
| You know your types when you build | You serialize types you only meet at run time |
| JSON is on your hot path | You need its options, or converters written for it |
| You ship Native AOT, WebAssembly, or care about startup and size | It is already fast enough for you |

It needs .NET 10 or later. [The design](docs/design.md) says what happens for every kind
of input: Odinson follows the defaults of System.Text.Json.

## Roadmap

1. **First preview:** objects, collections, dictionaries, enums, `JsonValue`,
   converters, streams, and the benchmarks.
2. **Next:** polymorphism.

Missing something you can't live without?
[Tell us in an issue](https://github.com/zion-sati/Odinson/issues). Now is the best
time to shape it.

## Why "Odinson"?

Java has Jackson. Google has Gson. .NET gets the one with the lightning.

And the doom? We expect the Odinson to beat it in the sequel. No spoilers, only
benchmarks.

## License

[MIT](LICENSE)
