using System.Buffers;

namespace Odinson.Documents;

// Bytes that have arrived and are not used yet, in a buffer from the shared pool. A struct, so that reading a document
// allocates nothing for it.
internal struct InputBuffer
{
    private byte[] _bytes;
    private int _start;
    private int _end;

    // Whether a part of the buffer was handed out and nobody has said yet how much of it was filled.
    private bool _isHandedOut;

    public InputBuffer(int size) => _bytes = ArrayPool<byte>.Shared.Rent(size);

    public readonly ReadOnlySpan<byte> Unread => _bytes.AsSpan(_start, _end - _start);

    // Room for at least one more byte.
    public Memory<byte> GetFree()
    {
        if (_end == _bytes.Length)
            MakeRoom();
        _isHandedOut = true;
        return _bytes.AsMemory(_end);
    }

    public void Fill(int count)
    {
        _end += count;
        _isHandedOut = false;
    }

    public void Use(int count) => _start += count;

    public void Return()
    {
        byte[] bytes = _bytes;
        int used = _isHandedOut ? bytes.Length : _end;
        _bytes = [];
        _start = _end = 0;
        _isHandedOut = false;
        if (bytes.Length > 0)
            SharedBuffer.Return(bytes, used);
    }

    // Moving costs as much as was read at most, because more than half of the buffer is free then.
    private void MakeRoom()
    {
        ReadOnlySpan<byte> unread = Unread;
        if (unread.Length <= _bytes.Length / 2)
        {
            unread.CopyTo(_bytes);

            // Return clears only what is in use, which this no longer is.
            _bytes.AsSpan(unread.Length, _end - unread.Length).Clear();
        }
        else
        {
            byte[] larger = ArrayPool<byte>.Shared.Rent(checked((int)Math.Min(2L * _bytes.Length, Array.MaxLength)));
            if (larger.Length == _bytes.Length)
                throw new InvalidOperationException("A JSON value is larger than an array can be.");
            unread.CopyTo(larger);
            SharedBuffer.Return(_bytes, _end);
            _bytes = larger;
        }

        _end -= _start;
        _start = 0;
    }
}
