using System.Buffers;

namespace Odinson.Tests.Writing;

// Hands out buffers of exactly the size asked for, so that a writer that uses more fails.
internal sealed class ExactOutput : IBufferWriter<byte>
{
    private readonly List<byte> _written = [];
    private byte[] _buffer = [];

    public ReadOnlySpan<byte> Written => _written.ToArray();

    public void Advance(int count) => _written.AddRange(_buffer.AsSpan(0, count));

    public Memory<byte> GetMemory(int sizeHint = 0) => _buffer = new byte[sizeHint];

    public Span<byte> GetSpan(int sizeHint = 0) => GetMemory(sizeHint).Span;
}
