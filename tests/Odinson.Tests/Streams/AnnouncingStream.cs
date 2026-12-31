namespace Odinson.Tests.Streams;

// Says that it is this long, whether that is true or not. Null: asking for the length throws.
internal sealed class AnnouncingStream(byte[] bytes, long? announced) : MemoryStream(bytes)
{
    public int LargestRequest { get; private set; }

    public override long Length => announced ?? throw new IOException("Nobody knows.");

    public override int Read(byte[] buffer, int offset, int count)
    {
        LargestRequest = Math.Max(LargestRequest, count);
        return base.Read(buffer, offset, count);
    }
}
