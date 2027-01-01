using System.Buffers;

namespace Odinson.Documents;

// A growing buffer from the shared pool.
internal class PooledOutput(int size = PooledOutput.InitialSize) : IBufferWriter<byte>, IDisposable
{
    protected const int InitialSize = 1024;

    // Clearing a larger buffer each time would make every small value after a large one slow.
    private const int LargestKept = 64 * 1024;

    private byte[] _buffer = ArrayPool<byte>.Shared.Rent(size);
    private int _length;

    // Whether a part of the buffer was handed out and nobody has said yet how much of it was written.
    private bool _isHandedOut;

    public ReadOnlySpan<byte> Written => _buffer.AsSpan(0, _length);

    public ReadOnlyMemory<byte> WrittenMemory => _buffer.AsMemory(0, _length);

    protected int Free => _buffer.Length - _length;

    // Starts again. The old content is cleared now, as Dispose only knows the new one. All of the buffer, as the start of a value
    // that did not fit may stand after what was written.
    public void Reset()
    {
        _buffer.AsSpan().Clear();
        _length = 0;
        if (_buffer.Length <= LargestKept)
            return;

        // If there is no memory for the new one, the old one stays and goes back once, in Dispose.
        byte[] smaller = ArrayPool<byte>.Shared.Rent(InitialSize);
        SharedBuffer.Return(_buffer, used: 0);
        _buffer = smaller;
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

    // Called when the buffer has less room than this.
    protected virtual void MakeRoom(int size)
    {
        byte[] larger = ArrayPool<byte>.Shared.Rent(Math.Max(checked(_length + size), (int)Math.Min(2L * _buffer.Length, Array.MaxLength)));
        Written.CopyTo(larger);

        // The whole buffer, as the start of a value that did not fit may stand after what was written.
        SharedBuffer.Return(_buffer, _buffer.Length);
        _buffer = larger;
    }

    private void Reserve(int size)
    {
        _isHandedOut = true;
        if (Free < size)
            MakeRoom(size);
    }
}
