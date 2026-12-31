using System.Text.Json.Serialization;

namespace Odinson.Benchmarks;

// Hardly anything but structure: folders in folders.
[Json]
public partial record Folder(int Id, Folder? First, Folder? Second, Folder?[]? More);

[JsonSerializable(typeof(Folder))]
internal sealed partial class FolderContext : JsonSerializerContext;

internal static class SampleFolders
{
    // Each folder in the one before it.
    public static Folder CreateChain(int depth)
    {
        var folder = new Folder(depth, null, null, null);
        for (int id = depth - 1; id > 0; id--)
            folder = new Folder(id, folder, null, null);
        return folder;
    }

    // The same number of folders in each one that is not at the bottom.
    public static Folder CreateTree(int width, int depth) =>
        new(depth, null, null, depth == 1 ? null : [.. Enumerable.Range(0, width).Select(_ => CreateTree(width, depth - 1))]);
}
