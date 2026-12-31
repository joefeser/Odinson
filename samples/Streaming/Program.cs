using System.Runtime.CompilerServices;
using Odinson;

// A log of a million entries as JSON lines, written and read without ever having it in memory.
string path = Path.Combine(Path.GetTempPath(), "odinson-sample.jsonl");
try
{
    await using (FileStream file = File.Create(path))
        await Entry.WriteJsonLinesAsync(file, Produce(1_000_000));
    Console.WriteLine($"{new FileInfo(path).Length / 1_000_000} MB written");

    int slow = 0;
    await using (FileStream file = File.OpenRead(path))
    {
        await foreach (Entry? entry in Entry.FromJsonLinesAsync(file))
        {
            if (entry!.Milliseconds > 990)
                slow++;
        }
    }

    Console.WriteLine($"{slow} slow requests");

    // Stop when you have what you need: the rest of the file isn't read.
    await using (FileStream file = File.OpenRead(path))
    {
        await foreach (Entry? entry in Entry.FromJsonLinesAsync(file))
        {
            if (entry!.Milliseconds > 990)
            {
                Console.WriteLine($"The first one: {entry}");
                break;
            }
        }
    }
}
finally
{
    File.Delete(path);
}

static async IAsyncEnumerable<Entry?> Produce(int count, [EnumeratorCancellation] CancellationToken cancellationToken = default)
{
    for (int i = 0; i < count; i++)
    {
        // As if the entries came from somewhere else.
        if (i % 10_000 == 0)
            await Task.Yield();
        cancellationToken.ThrowIfCancellationRequested();
        yield return new Entry(i, $"/items/{i % 100}", i * 7L % 1000);
    }
}

[Json]
public partial record Entry(int Id, string Path, long Milliseconds);
