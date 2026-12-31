namespace Odinson.Tests.Streams;

[Json]
public sealed partial record Row(int A, string? B = null, int[]? C = null);

[Json]
public readonly partial record struct Cell(int A);
