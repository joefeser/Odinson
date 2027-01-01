using System.IO.Pipelines;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Odinson.Tests.Generation;

public sealed class CycleTests
{
    private static readonly JsonSerializerOptions s_ignoresCycles = new() { ReferenceHandler = ReferenceHandler.IgnoreCycles };

    public static TheoryData<string> Cycles => ["itself", "two objects", "list", "dictionary", "array"];

    [Theory]
    [MemberData(nameof(Cycles))]
    public async Task ACycleIsAnError(string kind)
    {
        var place = new Place { Id = 1 };
        var other = new Place { Id = 2, Next = place };
        switch (kind)
        {
            case "itself": place.Next = place; break;
            case "two objects": place.Next = other; break;
            // Twice, so that visiting everything again and again would never end.
            case "list": place.Near = [place, place, other]; break;
            case "dictionary": place.Roads = new() { ["a"] = place, ["b"] = place, ["c"] = other }; break;
            case "array": place.Views = [place, place, other]; break;
        }

        Assert.Throws<JsonException>(() => JsonSerializer.Serialize(place));
        Assert.Throws<JsonException>(() => place.ToJson());
        Assert.Throws<JsonException>(() => place.ToJsonUtf8Bytes());
        Assert.Throws<JsonException>(() => place.WriteJson(new MemoryStream()));
        Assert.Throws<JsonException>(() => place.TryWriteJson(new byte[1 << 16], out _));
        await Assert.ThrowsAsync<JsonException>(async () => await place.WriteJsonAsync(new Pipe().Writer));
        await Assert.ThrowsAsync<JsonException>(async () => await Place.WriteJsonArrayAsync(new MemoryStream(), Each(new Place(), place)));

        // Nothing of the document has gone out.
        var stream = new MemoryStream();
        await Assert.ThrowsAsync<JsonException>(async () => await place.WriteJsonAsync(stream));
        Assert.Equal(0, stream.Length);
    }

    [Fact]
    public void AnObjectTwiceIsNoCycle()
    {
        var shared = new Place { Id = 2, Next = new Place { Id = 3 } };
        Judge.Write(new Place { Id = 1, Next = shared, Near = [shared, shared], Roads = new() { ["a"] = shared }, Views = [shared, shared] });
    }

    [Fact]
    public void ALinkBackThatIsLeftOutMakesNoCycle()
    {
        var place = new Place { Id = 1, Next = new Place { Id = 2 } };
        place.Next.Behind = place;
        Judge.Everything(place);
    }

    [Fact]
    public void AnIgnoredCycleIsNull()
    {
        var town = new Town { Id = 1 };
        var other = new Town { Id = 2, Next = town, Center = new Spot() };
        town.Next = town;
        town.Near = [town, null, other, other];
        town.Roads = new() { ["a"] = town, ["b"] = other };
        town.Views = [other, town];
        town.Friends = new HashSet<Town>(ReferenceEqualityComparer.Instance) { town, other };
        town.Way = new Way(1, town, town.Near);
        town.Detour = new Way(2, other, null);
        town.Ways = [town.Way, new Way(3, other, [town])];
        town.Groups = [town.Near, [town, other]];
        Judge.Write(town, s_ignoresCycles);
        Judge.Write(town.Way, s_ignoresCycles);
    }

    // A member that is left out when it is null is left out then too, with its name.
    [Fact]
    public void AnIgnoredCycleCountsAsNullForTheConditions()
    {
        var town = new Town { Id = 1 };
        town.Capital = town;
        town.Suburbs = [new Town { Id = 2, Capital = town }];
        town.Suburbs[0]!.Suburbs = town.Suburbs;
        town.Tunnel = new Way(1, town, town.Suburbs);
        Judge.Write(town, s_ignoresCycles);
        Assert.DoesNotContain("Capital", town.ToJson(), StringComparison.Ordinal);
    }

    [Fact]
    public void RandomObjects()
    {
        var random = new Random(11);
        for (int i = 0; i < 2000; i++)
        {
            Town[] towns = [.. Enumerable.Range(0, random.Next(1, 4)).Select(static id => new Town { Id = id })];
            List<Town?>[] lists = [.. Enumerable.Range(0, 2).Select(_ => Pick(3).ToList())];
            foreach (Town town in towns)
            {
                town.Next = One();
                town.Capital = One();
                town.Near = OneList();
                town.Suburbs = OneList();
                town.Way = new Way(1, One(), OneList());
                town.Detour = random.Next(3) == 0 ? new Way(2, One(), null) : null;
                town.Roads = random.Next(3) == 0 ? Pick(2).Index().ToDictionary(static item => $"{item.Index}", static item => item.Item) : null;
                town.Views = random.Next(3) == 0 ? [.. Pick(2)] : null;
                town.Groups = random.Next(4) == 0 ? [lists[0], lists[0]] : null;
            }

            Assert.Equal(JsonSerializer.Serialize(towns[0], s_ignoresCycles), towns[0].ToJson());

            Town? One() => random.Next(2) == 0 ? towns[random.Next(towns.Length)] : null;
            List<Town?>? OneList() => random.Next(3) == 0 ? lists[random.Next(lists.Length)] : null;
            IEnumerable<Town?> Pick(int most) => Enumerable.Range(0, random.Next(most + 1)).Select(_ => One()).ToArray();
        }
    }

    [Fact]
    public void ADerivedType()
    {
        var root = new Folder();
        var inner = new Folder { Parent = root, Entries = [] };
        inner.Entries.Add(new Link { Parent = inner, Target = root });
        inner.Entries.Add(new Link { Parent = inner, Target = new Folder { Parent = root, Entries = inner.Entries } });
        root.Entries = [inner, new Link { Parent = root }];
        Judge.Write<Entry>(root, s_ignoresCycles);
        Judge.Write(root, s_ignoresCycles);
    }

    // Different objects are no cycle, however many there are.
    [Fact]
    public void TheDepthStaysLimited()
    {
        Judge.Write(Chain(64), s_ignoresCycles);
        Folder tooDeep = Chain(65);
        Assert.Throws<JsonException>(() => JsonSerializer.Serialize(tooDeep, s_ignoresCycles));
        Assert.Throws<JsonException>(() => tooDeep.ToJson());

        // The deepest one leads back to the first.
        Folder ring = Chain(64);
        Entry last = ring;
        while (last.Parent is { } next)
            last = next;
        last.Parent = ring;
        Judge.Write(ring, s_ignoresCycles);

        static Folder Chain(int count)
        {
            var folder = new Folder();
            for (int i = 1; i < count; i++)
                folder = new Folder { Parent = folder };
            return folder;
        }
    }

    // Unlike System.Text.Json, which starts anew in a converter and stops at the greatest depth.
    [Fact]
    public void ACycleThroughAConverterIsNullToo()
    {
        var half = new Half { Id = 1, Other = new Half { Id = 2 } };
        half.Other.Other = half;
        Assert.Equal("""{"Id":1,"Other":[{"Id":2,"Other":[null,1]},1]}""", half.ToJson());
    }

    [Fact]
    public async Task EachValueStartsAnew()
    {
        var town = new Town { Id = 1 };
        town.Near = [town];
        string one = JsonSerializer.Serialize(town, s_ignoresCycles);

        var array = new MemoryStream();
        await Town.WriteJsonArrayAsync(array, Each(town, null, town));
        Assert.Equal($"[{one},null,{one}]", System.Text.Encoding.UTF8.GetString(array.ToArray()));

        var lines = new MemoryStream();
        await Town.WriteJsonLinesAsync(lines, Each(town, town));
        Assert.Equal($"{one}\n{one}\n", System.Text.Encoding.UTF8.GetString(lines.ToArray()));
    }

    [Fact]
    public void ReadingIsAsEver() => Judge.Read<Town>("""{"Id":1,"Next":{"Id":2,"Next":null},"Near":[{"Id":3},null],"Way":{"Length":4,"To":{"Id":5}}}""");

    private static async IAsyncEnumerable<T> Each<T>(params T[] values)
    {
        foreach (T value in values)
        {
            await Task.Yield();
            yield return value;
        }
    }
}
