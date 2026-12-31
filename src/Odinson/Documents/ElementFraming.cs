namespace Odinson.Documents;

// What stands around and between values that are written one after another.
internal sealed record ElementFraming(byte[] Start, byte[] Separator, byte[] Terminator, byte[] End, int Depth)
{
    public static ElementFraming Array { get; } = new([(byte)'['], [(byte)','], [], [(byte)']'], Depth: 1);

    public static ElementFraming Lines { get; } = new([], [], [(byte)'\n'], [], Depth: 0);
}
