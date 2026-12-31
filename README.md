<p align="center"><img src="assets/odinson.svg" alt="Odinson: lightning-fast JSON for .NET" width="640"></p>

<h3 align="center">Every other JSON library is doomed.</h3>

<p align="center">Put <code>[Json]</code> on a type. Get the parser you would have written by hand.</p>

<p align="center">
<a href="https://www.nuget.org/packages/Odinson"><img src="https://img.shields.io/nuget/vpre/Odinson" alt="NuGet"></a>
<img src="https://img.shields.io/badge/status-preview-orange" alt="Status: preview">
<a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-blue" alt="License: MIT"></a>
</p>

```csharp
using Odinson;

[Json]
public partial record Order(int Id, string Customer, decimal Total);

Order? order = Order.FromJson(utf8Bytes);   // or a string, or a stream
order?.WriteJson(buffer);                   // or a stream
string? json = order?.ToJson();

Order? next = await Order.FromJsonAsync(stream);
await foreach (Order? each in Order.FromJsonArrayAsync(stream)) { }
```

```
dotnet add package Odinson --prerelease
```

No options object. No context class. No reflection. The compiler writes plain C#
for exactly the types you marked, and you can step into every line of it.

**Documentation:** [How to do each thing](docs/usage.md) ·
[API and compiler messages](docs/reference.md) ·
[Moving from System.Text.Json](docs/from-system-text-json.md) · [Projects to run](samples)

> **This is a preview.** What is on this page works. Names can still change.

<p align="center"><img src="assets/faster-and-smaller.svg" alt="Times with .NET 11 Native AOT on an Intel Core i7-7820HQ. Reading a tiny event takes 49 ns with Odinson and 283 ns with System.Text.Json; reading an order with eight lines 3.2 and 9.4 microseconds; writing the order 1.5 and 3.1 microseconds; reading a large object 92 and 207 microseconds. A complete WebAssembly program that reads and writes 30 record types is 812 KB with Odinson and 4,371 KB with System.Text.Json when compiled for speed, and 376 and 2,018 KB when compiled for size, uncompressed." width="820"></p>

## Less work, less time

JSON arrives as UTF-8. Odinson reads the bytes where they are and puts the values
straight into your object, with no converters, metadata or lookups in between.

Against System.Text.Json (STJ) with its source generator, Odinson is 1.7 to 5.7 times faster
with Native AOT on .NET 11, on an Apple M1 and an Intel i7-7820HQ:

| | Apple M1: STJ | Odinson | Faster | Intel i7: STJ | Odinson | Faster |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Read a tiny event | 139 ns | **37 ns** | 3.8× | 283 ns | **49 ns** | 5.7× |
| Write it | 32 ns | **13 ns** | 2.5× | 63 ns | **22 ns** | 2.9× |
| Read an order with eight lines | 4.8 µs | **2.2 µs** | 2.2× | 9.4 µs | **3.2 µs** | 2.9× |
| Write it | 1.5 µs | **0.8 µs** | 1.8× | 3.1 µs | **1.5 µs** | 2.1× |
| Read a large object, 79 properties in 31 KB | 102 µs | **61 µs** | 1.7× | 207 µs | **92 µs** | 2.2× |
| Write it | 45 µs | **23 µs** | 1.9× | 93 µs | **41 µs** | 2.3× |
| Read a thousand orders | 5.3 ms | **2.4 ms** | 2.2× | 10.0 ms | **3.6 ms** | 2.8× |
| Write them | 1.5 ms | **0.8 ms** | 1.8× | 3.1 ms | **1.4 ms** | 2.1× |

Reading allocates your objects and the lists they grow into, and writing to a buffer
allocates nothing. The event takes 24 bytes, where System.Text.Json allocates 104, and the
order 1,944 instead of 3,576.

## A fraction of the size

Made for WebAssembly, Native AOT and anywhere else you ship every byte. The size of a
complete WebAssembly program that reads and writes 10 or 30 different record types, with 3
to 12 members each:

| | System.Text.Json | Odinson | Smaller |
| --- | ---: | ---: | ---: |
| 10 types, compiled for speed (`-O3`) | 2,763 KB | **674 KB** | 4.1× |
| 30 types, compiled for speed | 4,371 KB | **812 KB** | 5.4× |
| 10 types, compiled for size (`-Oz`) | 1,342 KB | **324 KB** | 4.1× |
| 30 types, compiled for size | 2,018 KB | **376 KB** | 5.4× |

Without JSON the same program is 52 to 58 KB at `-O3` and 32 to 36 KB at `-Oz`.

Each further type adds about 7 KB at `-O3` and 3 KB at `-Oz`. With System.Text.Json it
adds 80 KB and 34 KB.

<details>
<summary>How these were measured</summary>

- **Versions:** .NET 11.0.1 for Native AOT, [NetWasm](https://github.com/zion-sati/NetWasm)
  0.18.1 for WebAssembly, run in Wasmtime 50.0.1. System.Text.Json is the one that comes
  with each.
- **Times:** from UTF-8 bytes to the object and from the object to a buffer that is used
  again. Native AOT on an Apple M1 and an Intel Core i7-7820HQ, both in a Linux virtual
  machine with nothing else running. The median of three runs, each of which gives its best
  round. The runs agree within 6%, except System.Text.Json's for reading the event on the
  M1: 14%. The large object's properties come in the order of the class. In another order,
  reading it takes Odinson 5% longer on the M1 and 9% on the i7.
- **Size:** uncompressed modules, from `measure-size.sh`. The members are numbers, text,
  dates, GUIDs, enums, lists and a nested record, in a different selection and order for each
  type. If the types were alike, the compiler would merge their code and the numbers would
  look better than your program's.
- **Compressed size:** with Brotli 11, 135 KB against 300 KB for 10 types compiled for speed
  and 145 KB against 336 KB for 30, and 107 KB against 246 KB and 113 KB against 277 KB
  compiled for size. System.Text.Json repeats much of its code for each type, which
  compresses well.
- Both versions of each program do the same work and print the same results.

</details>

## Everything you need, nothing you don't

**Your types as they are.** Classes, records and structs, constructors, `required` and
`init` members, nullable values, enums as numbers or names, numbers in strings, arrays,
lists, sets, dictionaries and the usual values from `decimal` to `DateTimeOffset`, `Guid`
and `Uri`.

**Derived types.** `[JsonDerivedType]` on a base class says which types there are. The
member that names the type may stand anywhere in the object.

**JSON you don't know.** [`JsonAny`](docs/usage.md#json-you-dont-know) holds a value of
any shape. With `[JsonExtensionData]` a type keeps the members that it doesn't know, and
writes them again.

**Streams of any length.** `FromJsonArrayAsync` and `FromJsonLinesAsync` read one element
at a time and hold no more than that. `WriteJsonArrayAsync` and `WriteJsonLinesAsync` send
elements while they come. Only waiting for bytes is asynchronous, so there is one parser
for each type, not two.

**The attributes you know.** `[JsonPropertyName]`, `[JsonIgnore]`, `[JsonInclude]`,
`[JsonRequired]`, `[JsonConstructor]`, `[JsonPropertyOrder]`, `[JsonNumberHandling]`,
`[JsonUnmappedMemberHandling]` and [the others](docs/reference.md#the-attribute) from
`System.Text.Json.Serialization` mean the same here.
For camelCase names, say it once on the type:

```csharp
[Json(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
public partial record Line(string Sku, int Quantity);
```

**No silent surprises.** If Odinson can't handle something in a type, you get a compiler
error at that member, not wrong data at run time.

**Pay for what you use.** A feature that a type doesn't ask for adds no code to your
program.

## Should I use it?

| Odinson is for you if | Stay with System.Text.Json if |
| --- | --- |
| You know your types when you build | You serialize types you only meet at run time |
| You want lower CPU use, or to pay less for infrastructure | You need [an option that Odinson doesn't have](docs/from-system-text-json.md#what-to-replace-by-what) |
| You ship Native AOT, WebAssembly, or care about startup and size | It is already fast enough for you |

It needs .NET 10 or later, and C# 13 or later. [The design](docs/design.md) says what
happens for every kind of input: Odinson follows the defaults of System.Text.Json.

Missing something you can't live without?
[Tell us in an issue](https://github.com/zion-sati/Odinson/issues). Now is the best
time to shape it.

## Your own formats

A converter is two static methods. The generated code calls them directly, so your format
is as fast as a built-in one:

```csharp
[JsonConverter(typeof(CelsiusConverter))]
public readonly record struct Celsius(double Degrees);

public static class CelsiusConverter
{
    public static Celsius Read(ref JsonReader reader) => new(reader.GetDouble());

    public static void Write(ref JsonWriter writer, Celsius value) => writer.WriteNumber(value.Degrees);
}
```

Put `[JsonConverter]` on the type, or on one property to change only that one. Objects,
arrays and errors are in [the documentation](docs/usage.md#your-own-formats).

## Why "Odinson"?

Java has Jackson. Google has Gson. .NET gets the one with the lightning.

And the doom? We expect the Odinson to beat it in the sequel. No spoilers, only
benchmarks.

## License

[MIT](LICENSE)
