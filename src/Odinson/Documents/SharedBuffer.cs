using System.Buffers;

namespace Odinson.Documents;

// The whole process shares the pool, and a document can hold passwords. So nothing goes back with its content.
internal static class SharedBuffer
{
    public static void Return(byte[] buffer, int used)
    {
        buffer.AsSpan(0, used).Clear();
        ArrayPool<byte>.Shared.Return(buffer);
    }

    public static void Return(char[] buffer, int used)
    {
        buffer.AsSpan(0, used).Clear();
        ArrayPool<char>.Shared.Return(buffer);
    }
}
