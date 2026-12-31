# Moving from System.Text.Json

You can move one type at a time. Both libraries read and write the same JSON, use the same
attributes and throw the same `JsonException`, so an `Order` written by one is read by the
other.

## Steps

1. Add `[Json]` and `partial` to the type, and to the types of its members.
2. Build. A message says so if a type uses something that Odinson can't do yet, and
   [the list](reference.md#compiler-messages) says what to do about it.
3. Replace the calls, as in the table below.
4. Remove the type from your `JsonSerializerContext`. Remove the context when it is empty.

```csharp
using System.Text.Json;
using Odinson;

var order = new Order(7, "Zoë");
string theirs = JsonSerializer.Serialize(order);
string ours = order.ToJson();
Console.WriteLine(ours);
Console.WriteLine(theirs == ours);
Console.WriteLine(Order.FromJson(theirs) == JsonSerializer.Deserialize<Order>(ours));

[Json]
public partial record Order(int Id, string Customer);
```

```text
{"Id":7,"Customer":"Zo\u00EB"}
True
True
```

## What to replace by what

| System.Text.Json | Odinson |
| --- | --- |
| `JsonSerializer.Deserialize<Order>(json)` for text, bytes or a stream | `Order.FromJson(json)` |
| `JsonSerializer.DeserializeAsync<Order>(stream)` | `Order.FromJsonAsync(stream)` |
| `JsonSerializer.DeserializeAsyncEnumerable<Order>(stream)` | `Order.FromJsonArrayAsync(stream)` |
| The same with `topLevelValues: true` | `Order.FromJsonLinesAsync(stream)` |
| `JsonSerializer.Deserialize<Order[]>(bytes)` | `Order.FromJsonArray(bytes)` |
| `JsonSerializer.Serialize(order)` | `order.ToJson()` |
| `JsonSerializer.SerializeToUtf8Bytes(order)` | `order.ToJsonUtf8Bytes()` |
| `JsonSerializer.Serialize(stream, order)` | `order.WriteJson(stream)` |
| `JsonSerializer.SerializeAsync(stream, order)` | `order.WriteJsonAsync(stream)` |
| `JsonSerializer.SerializeAsync(stream, orders)` for a list or an `IAsyncEnumerable` | `Order.WriteJsonArrayAsync(stream, orders)`, with `orders.ToAsyncEnumerable()` for a list |
| `JsonSerializer.Serialize(utf8JsonWriter, order)` | `order.WriteJson(buffer)`, with the buffer that the writer had |
| `JsonSerializerContext` and `[JsonSerializable]` | Nothing |
| `class XConverter : JsonConverter<X>` | [A class with two static methods](usage.md#your-own-formats) |
| `JsonElement`, `JsonDocument` | [`JsonAny`](usage.md#json-you-dont-know). There is nothing to dispose |
| `JsonNode`, to change a document | A `[Json]` type with `[JsonExtensionData]` |

| Option | Odinson |
| --- | --- |
| `PropertyNamingPolicy` | `[Json(PropertyNamingPolicy = …)]` on the type |
| `UseStringEnumConverter`, or a `JsonStringEnumConverter` in `Converters` | `[Json(UseStringEnumConverter = true)]` on the type |
| `DefaultIgnoreCondition` | `[JsonIgnore(Condition = …)]` on the members |
| `UnmappedMemberHandling` | `[JsonUnmappedMemberHandling]` on the type |
| `IncludeFields` | `[JsonInclude]` on the fields |
| `PropertyNameCaseInsensitive`, `WriteIndented`, `AllowTrailingCommas`, `ReadCommentHandling`, `Encoder` | Not there. Stay with System.Text.Json where you need them |
| `ReferenceHandler.IgnoreCycles` | `[Json(ReferenceHandler = JsonKnownReferenceHandler.IgnoreCycles)]` on [the types that can be part of a cycle](usage.md#objects-that-contain-themselves) |
| `ReferenceHandler.Preserve` | Not there, and an error when you build. Stay with System.Text.Json for documents with `$id` and `$ref` |
| `JsonSerializerDefaults.Web`, which ASP.NET Core uses | `CamelCase` naming. Names are still compared exactly, and a number in a string is an error |

## What is different

- **You mark types, so they must be yours.** For a type from another library, write your own
  with the same members, or [a converter](usage.md#your-own-formats).
- **A type is read and written as it is declared.** Generic methods that serialize any `T`,
  `object` members and types known only at run time stay with System.Text.Json.
- **A single huge object needs more memory.** `FromJsonAsync` has the whole document in memory
  before it reads. System.Text.Json reads it in pieces. For many values, both read one at a
  time.
- **An object that contains itself** is a `JsonException` in both libraries, after 64 levels.
  With a `JsonSerializerContext`, System.Text.Json can throw an `InvalidOperationException`
  instead. With `IgnoreCycles` both write the same nulls, and Odinson also finds a cycle that
  goes through a converter.
- **JSON lines need white space between values.** `1 2` is two values, `nullnull` is an error.
- **A collection without a setter** isn't filled by either library. Odinson says so when you
  build.
- **An enum with two names for one value**, from a library: when you build, only the alphabetical
  order of the names is known, so `HttpStatusCode` 300 is written as `Ambiguous` and not as
  `MultipleChoices`. Both are read. In your own enums the first one counts, in both libraries.
- **Enum converters with settings**, such as a naming policy: use `[JsonStringEnumMemberName]`.
- **`$type` may stand anywhere**, as with `AllowOutOfOrderMetadataProperties`. Other names that
  begin with `$` are ordinary unknown members, not errors. Interfaces can't have a list of
  derived types.
- **Messages of exceptions** have other words. Path, line and position are the same.
