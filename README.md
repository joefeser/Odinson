<p align="center"><img src="assets/odinson.svg" alt="Odinson: lightning-fast JSON for .NET" width="640"></p>

<h3 align="center">Every other JSON library is doomed.</h3>

<p align="center">Put <code>[Json]</code> on a type. Get the parser a performance expert would write for it.</p>

<p align="center">
<a href="https://www.nuget.org/packages/Odinson"><img src="https://img.shields.io/nuget/v/Odinson" alt="NuGet"></a>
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
dotnet add package Odinson
```

No options object. No context class. No reflection. The compiler writes plain C#
for exactly the types you marked, and you can step into every line of it.

**Documentation:** [How to do each thing](docs/usage.md) ·
[API and compiler messages](docs/reference.md) ·
[Moving from System.Text.Json](docs/from-system-text-json.md) · [Projects to run](samples)

<p align="center"><img src="assets/faster-and-smaller.svg" alt="Times with .NET 11 Native AOT on an Intel Core i7-7820HQ. Reading a tiny event takes 28 ns with Odinson and 282 ns with System.Text.Json; reading an order with eight lines 2.1 and 9.1 microseconds; writing the order 1.2 and 3.2 microseconds; reading a large object 60 and 204 microseconds. Reading the event allocates 24 bytes with Odinson and 104 with System.Text.Json; reading the order 1,944 and 3,576 bytes; reading a thousand orders 1,961 and 3,121 KB. A complete WebAssembly program that reads and writes 30 record types is 868 KB with Odinson and 4,371 KB with System.Text.Json when compiled for speed, and 375 and 2,018 KB when compiled for size, uncompressed." width="820"></p>

## The code you get

This is the reader for the `Order` above, exactly as Odinson generates it. Only the
namespaces are left out.

<!-- generated -->
```csharp
public static Order ReadJson(ref JsonReader reader)
{
    int valueId = default!;
    string valueCustomer = default!;
    decimal valueTotal = default!;
    if (reader.StartObject())
    {
        bool isFirst = reader.TryReadName("\"Id\":"u8);
        if (!isFirst)
            reader.ReadName();

        while (true)
        {
            if (isFirst)
            {
                isFirst = false;
                goto ReadId;
            }

            ReadOnlySpan<byte> name = reader.Name;
            switch (name.Length)
            {
                case 2:
                    if (SequenceEqual(name, "Id"u8))
                        goto ReadId;
                    break;
                case 5:
                    if (SequenceEqual(name, "Total"u8))
                        goto ReadTotal;
                    break;
                case 8:
                    if (SequenceEqual(name, "Customer"u8))
                        goto ReadCustomer;
                    break;
            }

            if (reader.SkipToName(0x20080800000000))
                continue;
            break;

            ReadId:
            {
                valueId = (int)reader.ReadSigned(int.MaxValue);
            }
            if (!reader.TryReadName(",\"Customer\":"u8))
                goto Next;

            ReadCustomer:
            {
                valueCustomer = reader.ReadStringOrNull();
            }
            if (!reader.TryReadName(",\"Total\":"u8))
                goto Next;

            ReadTotal:
            {
                valueTotal = reader.ReadDecimal();
            }

            Next:
            if (!reader.NextName(0x20080800000000))
                break;
        }
    }

    if (reader.Failed)
        return default!;
    var result = new Order(valueId, valueCustomer, valueTotal);
    return result;
}
```

It tries the property that should come next first. JSON in the usual order goes from label
to label and never reaches the `switch`. Nothing is looked up or boxed, and the `JsonReader`
it calls finds the end of a string and skips what you don't need many bytes at a time, with
SIMD.

<details>
<summary>The writer</summary>

<!-- generated -->
```csharp
public void WriteJson(ref JsonWriter writer)
{
    if (!writer.PutStart((byte)'{'))
        return;

    {
        writer.PutRaw("\"Id\":"u8);
        writer.PutSigned(this.Id);
    }
    {
        writer.PutRaw(",\"Customer\":"u8);
        writer.PutStringOrNull(this.Customer);
    }
    {
        writer.PutRaw(",\"Total\":"u8);
        writer.PutDecimal(this.Total);
    }

    writer.PutEnd((byte)'}');
}
```

</details>

To read the code for your own types, go to the definition of `FromJson` in your editor, or
set `EmitCompilerGeneratedFiles` to `true` in the project and look in its `obj` folder.

## Less work, less time

JSON arrives as UTF-8. Odinson reads the bytes where they are and puts the values
straight into your object, with no converters, metadata or lookups in between.

Against System.Text.Json (STJ) with its source generator, Odinson is 1.97 to 14.1 times faster
with Native AOT on .NET 11, on an Apple M1 and an Intel i7-7820HQ:

| | Apple M1: STJ | Odinson | Faster | Intel i7: STJ | Odinson | Faster |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Read a tiny event | 139 ns | **14.8 ns** | 9.4× | 282 ns | **28 ns** | 9.9× |
| Write it | 32 ns | **13.1 ns** | 2.5× | 60 ns | **25 ns** | 2.4× |
| Read an order with eight lines | 4.7 µs | **1.0 µs** | 4.6× | 9.1 µs | **2.1 µs** | 4.3× |
| Write it | 1.5 µs | **0.75 µs** | 2.0× | 3.2 µs | **1.2 µs** | 2.5× |
| Read a large object, 79 properties in 31 KB | 101 µs | **30 µs** | 3.3× | 204 µs | **60 µs** | 3.4× |
| Write it | 45 µs | **20 µs** | 2.2× | 92 µs | **35 µs** | 2.6× |
| Read a discussion, replies 60 levels deep, 13 KB | 53 µs | **11 µs** | 4.9× | 100 µs | **20 µs** | 4.9× |
| Write it | 12 µs | **5.5 µs** | 2.2× | 22 µs | **8.4 µs** | 2.6× |
| Read 60 objects, each inside the one before | 21 µs | **1.8 µs** | 11.3× | 40 µs | **2.8 µs** | 14.1× |
| Write them | 3.0 µs | **1.0 µs** | 3.0× | 5.5 µs | **1.3 µs** | 4.2× |
| Read a hundred messages in Japanese, 36 KB | 165 µs | **67 µs** | 2.5× | 265 µs | **110 µs** | 2.4× |
| Write them | 43 µs | **13 µs** | 3.3× | 67 µs | **22 µs** | 3.0× |
| Read a thousand orders | 5.1 ms | **1.2 ms** | 4.1× | 9.9 ms | **2.4 ms** | 4.2× |
| Write them | 1.5 ms | **0.75 ms** | 1.97× | 3.1 ms | **1.3 ms** | 2.4× |

Both libraries stop at 64 levels, so 60 is close to the deepest that either of them takes.

## Less garbage

Reading allocates your objects and little else. The bytes allocated for each operation:

| | System.Text.Json | Odinson | The result alone |
| --- | ---: | ---: | ---: |
| Read a tiny event | 104 | **24** | 24 |
| Read an order with eight lines | 3,576 | **1,944** | 1,888 |
| Read a large object | 54,600 | **54,056** | 50,392 |
| Read a discussion, replies 60 levels deep | 51,112 | **25,136** | 25,136 |
| Read a thousand orders | 3,121,216 | **1,960,688** | 1,896,320 |
| Write any of them to a buffer | 0 | 0 | |

What Odinson allocates beyond the result are lists that grow while they are read. The types
are records, except the large object. With plain classes both allocate
[about the same for a tiny event and a thousand orders](benchmarks/README.md#classes-instead-of-records).

## A fraction of the size

Made for WebAssembly, Native AOT and anywhere else you ship every byte. The size of a
complete WebAssembly program that reads and writes 10 or 30 different record types, with 3
to 12 members each:

| | System.Text.Json | Odinson | Smaller |
| --- | ---: | ---: | ---: |
| 10 types, compiled for speed (`-O3`) | 2,763 KB | **657 KB** | 4.2× |
| 30 types, compiled for speed | 4,371 KB | **868 KB** | 5.0× |
| 10 types, compiled for size (`-Oz`) | 1,342 KB | **315 KB** | 4.3× |
| 30 types, compiled for size | 2,018 KB | **375 KB** | 5.4× |

Without JSON the same program is 52 to 58 KB at `-O3` and 32 to 36 KB at `-Oz`.

Each further type adds about 10 KB at `-O3` and 3 KB at `-Oz`. With System.Text.Json it
adds 80 KB and 34 KB.

<details>
<summary>How these were measured</summary>

- **Versions:** .NET 11.0.1 for Native AOT, [NetWasm](https://github.com/zion-sati/NetWasm)
  0.18.1 for WebAssembly, run in Wasmtime 50.0.1. System.Text.Json is the one that comes
  with each.
- **Times:** from UTF-8 bytes to the object and from the object to a buffer that is used
  again. Native AOT on an Apple M1 and an Intel Core i7-7820HQ, both in a Linux virtual
  machine with nothing else running. The median of six runs, each of which gives its best
  round. Odinson's runs agree within 7%, and System.Text.Json's within 16%, except two on the M1
  that took longer: one for writing the tiny event and one for reading an order.
- **Records and classes:** the types are positional records, like the example at the top. Only
  the large object and the messages are classes. A message has members that its type doesn't
  have, which both libraries pass over. With plain classes System.Text.Json is faster and allocates
  less, and Odinson is 1.99 to 9.1 times faster:
  [the numbers for classes](benchmarks/README.md#classes-instead-of-records).
- **Order of properties:** they come in the order of the class, as both libraries write them,
  and Odinson looks for the next one first. When they come in another order, reading the
  large object takes Odinson about a third longer: 41 µs on the M1 and 77 µs on the i7. That
  is still 2.5 and 2.7 times faster than System.Text.Json, which hardly minds the order.
- **Allocations:** what .NET counts for the thread during one operation, the same on both
  machines. The result alone is what stays in memory when only the object is kept.
- **Size:** uncompressed modules, from `measure-size.sh`. The members are numbers, text,
  dates, GUIDs, enums, lists and a nested record, in a different selection and order for each
  type. If the types were alike, the compiler would merge their code and the numbers would
  look better than your program's.
- **Compressed size:** with Brotli 11, 131 KB against 300 KB for 10 types compiled for speed
  and 143 KB against 336 KB for 30, and 104 KB against 246 KB and 111 KB against 277 KB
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

**Objects that know their parent.** A cycle is an error, as in System.Text.Json. With
[`IgnoreCycles`](docs/usage.md#objects-that-contain-themselves) on the type it is null.

**Streams of any length.** `FromJsonArrayAsync` and `FromJsonLinesAsync` read one element
at a time and hold no more than that. `WriteJsonArrayAsync` and `WriteJsonLinesAsync` send
elements while they come. Only waiting for bytes is asynchronous, so there is one parser
for each type, not two.

**Wrong JSON without exceptions.** [`TryFromJson`](docs/usage.md#without-exceptions) says with
its result whether it worked, and if you like also what is wrong and at which byte.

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
