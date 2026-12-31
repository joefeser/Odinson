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

> **This is a first preview.** What is on this page works, unless it says that it is
> coming. Names can still change.

## Less work, less time

JSON arrives as UTF-8. Odinson reads the bytes where they are and puts the values
straight into your object, with no converters, metadata or lookups in between.

Processor instructions for each operation, against System.Text.Json (STJ) with its source
generator. Odinson needs 1.6 to 4.8 times fewer on Native AOT, and 1.2 to 3.8 times fewer
on WebAssembly with NetWasm:

| | Native AOT: STJ | Odinson | Fewer | NetWasm: STJ | Odinson | Fewer |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Read a tiny event | 2,736 | **567** | 4.8× | 6,339 | **1,670** | 3.8× |
| Write it | 760 | **298** | 2.6× | 1,765 | **1,156** | 1.5× |
| Read an order with eight lines | 87,234 | **41,802** | 2.1× | 192,982 | **104,079** | 1.9× |
| Write it | 32,175 | **19,792** | 1.6× | 73,180 | **57,634** | 1.3× |
| Read a thousand orders | 89.6 million | **43.3 million** | 2.1× | 193.9 million | **105.7 million** | 1.8× |
| Write them | 31.8 million | **20.2 million** | 1.6× | 71.6 million | **58.0 million** | 1.2× |

In time, Odinson is 1.5 to 6.1 times faster with Native AOT, on an Apple M1 and an Intel
i7-7820HQ:

| | Apple M1: STJ | Odinson | Faster | Intel i7: STJ | Odinson | Faster |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Read a tiny event | 157 ns | **37 ns** | 4.2× | 293 ns | **48 ns** | 6.1× |
| Write it | 33 ns | **14 ns** | 2.4× | 63 ns | **23 ns** | 2.8× |
| Read an order with eight lines | 4.9 µs | **2.3 µs** | 2.1× | 9.6 µs | **4.1 µs** | 2.3× |
| Write it | 1.6 µs | **1.0 µs** | 1.6× | 3.2 µs | **2.0 µs** | 1.6× |
| Read a thousand orders | 5.5 ms | **2.6 ms** | 2.1× | 10.4 ms | **4.4 ms** | 2.4× |
| Write them | 1.5 ms | **1.0 ms** | 1.5× | 3.2 ms | **2.1 ms** | 1.5× |

Reading allocates your objects and the lists they grow into, and writing to a buffer
allocates nothing. The event takes 24 bytes, where System.Text.Json allocates 104, and the
order 1,944 instead of 3,576.

## A fraction of the size

Made for WebAssembly, Native AOT and anywhere else you ship every byte. The size of a
complete WebAssembly program that reads and writes 10 or 30 different record types, with 3
to 12 members each:

| | System.Text.Json | Odinson | Smaller |
| --- | ---: | ---: | ---: |
| 10 types, compiled for speed (`-O3`) | 2,763 KB | **671 KB** | 4.1× |
| 30 types, compiled for speed | 4,371 KB | **809 KB** | 5.4× |
| 10 types, compiled for size (`-Oz`) | 1,342 KB | **323 KB** | 4.2× |
| 30 types, compiled for size | 2,018 KB | **374 KB** | 5.4× |

Without JSON the same program is 52 to 58 KB at `-O3` and 32 to 36 KB at `-Oz`.

Each further type adds about 7 KB at `-O3` and 3 KB at `-Oz`. With System.Text.Json it
adds 80 KB and 34 KB.

<details>
<summary>How these were measured</summary>

- **Versions:** .NET 10.0.16 for Native AOT, [NetWasm](https://github.com/zion-sati/NetWasm)
  0.18.1 for WebAssembly, run in Wasmtime 50.0.1. System.Text.Json is the one that comes
  with each.
- **Instructions:** counted on x64, from UTF-8 bytes to the object and from the object to a
  buffer that is used again. Both programs are compiled for speed, NetWasm's at `-O3`.
  Instructions are not time, but they hardly change from run to run.
  [The benchmarks](benchmarks) are in this repository: `count-instructions.sh`,
  `count-instructions-netwasm.sh`, and BenchmarkDotNet for times on your own machine.
- **Times:** Native AOT on an Apple M1 and an Intel Core i7-7820HQ, both in a Linux virtual
  machine with nothing else running. The median of three runs, each of which gives its best
  round. The runs agree within 14%, except one on the M1 in which Odinson took 34 ns for
  writing the event, not 14.
- **Size:** uncompressed modules, from `measure-size.sh`. The members are numbers, text,
  dates, GUIDs, enums, lists and a nested record, in a different selection and order for each
  type. If the types were alike, the compiler would merge their code and the numbers would
  look better than your program's.
- Both versions of each program do the same work and print the same results.

</details>

## Everything you need, nothing you don't

**Your types as they are.** Classes, records and structs, constructors, `required` and
`init` members, nullable values, enums, arrays, lists, sets, dictionaries and the usual
values from `decimal` to `DateTimeOffset`, `Guid` and `Uri`.

**Streams of any length.** `FromJsonArrayAsync` and `FromJsonLinesAsync` read one element
at a time and hold no more than that. `WriteJsonArrayAsync` and `WriteJsonLinesAsync` send
elements while they come. Only waiting for bytes is asynchronous, so there is one parser
for each type, not two.

**The attributes you know.** `[JsonPropertyName]`, `[JsonIgnore]`, `[JsonInclude]`,
`[JsonRequired]`, `[JsonConstructor]`, `[JsonPropertyOrder]` and
`[JsonUnmappedMemberHandling]` from `System.Text.Json.Serialization` mean the same here.
For camelCase names, say it once on the type:

```csharp
[Json(Naming = JsonKnownNamingPolicy.CamelCase)]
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
| JSON is on your hot path | You need its options, or something from the list of what is coming |
| You ship Native AOT, WebAssembly, or care about startup and size | It is already fast enough for you |

It needs .NET 10 or later, and C# 13 or later. [The design](docs/design.md) says what
happens for every kind of input: Odinson follows the defaults of System.Text.Json.

## Coming

In the next previews, about in this order:

- **Your own formats:** a converter is two static methods, called directly.
- **Enums by name** and numbers in strings.
- **Free-form JSON:** a small `JsonValue` struct for when you don't know what is coming.
- **Polymorphism:** list the derived types once. The type's name may stand anywhere in the
  object, not only first.

Missing something you can't live without?
[Tell us in an issue](https://github.com/zion-sati/Odinson/issues). Now is the best
time to shape it.

## Why "Odinson"?

Java has Jackson. Google has Gson. .NET gets the one with the lightning.

And the doom? We expect the Odinson to beat it in the sequel. No spoilers, only
benchmarks.

## License

[MIT](LICENSE)
