using System.Buffers;

namespace Odinson.Documents;

// A growing buffer from the shared pool.
internal sealed class PooledOutput : IBufferWriter<byte>, IDisposable
{
    private const int InitialSize = 1024;

    private byte[] _buffer = ArrayPool<byte>.Shared.Rent(InitialSize);
    private int _length;

    // Whether a part of the buffer was handed out and nobody has said yet how much of it was written.
    private bool _isHandedOut;

    public ReadOnlySpan<byte> Written => _buffer.AsSpan(0, _length);

    public ReadOnlyMemory<byte> WrittenMemory => _buffer.AsMemory(0, _length);

    // Starts again. The old content is cleared now, as Dispose only knows the new one.
    public void Reset()
    {
        _buffer.AsSpan(0, _length).Clear();
        _length = 0;
    }

    public void Advance(int count)
    {
        _length += count;
        _isHandedOut = false;
    }

    public Memory<byte> GetMemory(int sizeHint = 0)
    {
        Reserve(Math.Max(sizeHint, 1));
        return _buffer.AsMemory(_length);
    }

    public Span<byte> GetSpan(int sizeHint = 0)
    {
        Reserve(Math.Max(sizeHint, 1));
        return _buffer.AsSpan(_length);
    }

    public void Dispose()
    {
        byte[] buffer = _buffer;
        int used = _isHandedOut ? buffer.Length : _length;
        _buffer = [];
        _length = 0;
        _isHandedOut = false;
        if (buffer.Length > 0)
            SharedBuffer.Return(buffer, used);
    }

    private void Reserve(int size)
    {
        _isHandedOut = true;
        if (_buffer.Length - _length >= size)
            return;
        byte[] larger = ArrayPool<byte>.Shared.Rent(Math.Max(checked(_length + size), (int)Math.Min(2L * _buffer.Length, Array.MaxLength)));
        Written.CopyTo(larger);

        // The whole buffer, as the start of a value that did not fit may stand after what was written.
        SharedBuffer.Return(_buffer, _buffer.Length);
        _buffer = larger;
    }
}
