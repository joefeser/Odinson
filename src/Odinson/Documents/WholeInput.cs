using System.Buffers;

namespace Odinson.Documents;

// The bytes of one document, which arrive in pieces. A buffer of up to a megabyte is from the shared pool. A larger one is
// not, because the pool would keep it. It has the size that the stream announces, or grows by a megabyte at a time, as the
// old and the new half of a buffer that doubles would both be in memory. A struct, so that a small document allocates
// nothing for it.
internal struct WholeInput
{
    private const int SmallSize = 4096;
    private const int LargeSize = 1024 * 1024;

    private byte[] _bytes = [];
    private int _length;
    private bool _isShared;

    // Whether the rest of the buffer was handed out and nobody has said yet how much of it was filled.
    private bool _isHandedOut;

    // Large buffers that are full. The last one is in _bytes.
    private Full? _full;
    private long _fullLength;

    private readonly Stream _stream;

    public WholeInput(Stream stream)
    {
        _stream = stream;
        Take(SmallSize);
    }

    // Room for at least one more byte.
    public Memory<byte> GetFree()
    {
        if (_length == _bytes.Length)
            MakeRoom();
        _isHandedOut = true;
        return _bytes.AsMemory(_length);
    }

    public void Fill(int count)
    {
        _length += count;
        _isHandedOut = false;
    }

    // The document in one piece.
    public ReadOnlySpan<byte> Join()
    {
        if (_full is null)
            return _bytes.AsSpan(0, _length);
        byte[] all = GC.AllocateUninitializedArray<byte>(checked((int)(_fullLength + _length)));
        int position = (int)_fullLength;
        _bytes.AsSpan(0, _length).CopyTo(all.AsSpan(position));
        for (Full? full = _full; full is not null; full = full.Before)
        {
            position -= full.Bytes.Length;
            full.Bytes.AsSpan().CopyTo(all.AsSpan(position));
        }

        _full = null;
        _bytes = all;
        return all;
    }

    public void Return()
    {
        if (_isShared)
            SharedBuffer.Return(_bytes, _isHandedOut ? _bytes.Length : _length);
        this = default;
    }

    // How many bytes are left to read, as far as the stream knows. Only a hint: what counts is where the stream ends.
    private static long Announced(Stream stream)
    {
        try
        {
            if (!stream.CanSeek)
                return 0;
            long length = stream.Length;
            long position = stream.Position;
            return length > position ? length - position : 0;
        }
        catch (Exception)
        {
            // If the stream is unusable, reading from it says so.
            return 0;
        }
    }

    private void MakeRoom()
    {
        byte[] full = _bytes;
        if (_isShared)
        {
            // One byte more than announced, so that the read that finds the end needs no new room.
            Take((int)Math.Clamp(full.Length + Announced(_stream) + 1, 2 * full.Length, Array.MaxLength));
            full.AsSpan().CopyTo(_bytes);
            SharedBuffer.Return(full, full.Length);
            return;
        }

        _full = new Full(full, _full);
        _fullLength += full.Length;
        _length = 0;
        Take(LargeSize);
    }

    private void Take(int size)
    {
        _isShared = size < LargeSize;
        _bytes = _isShared ? ArrayPool<byte>.Shared.Rent(size) : GC.AllocateUninitializedArray<byte>(size);
    }

    private sealed class Full(byte[] bytes, Full? before)
    {
        public byte[] Bytes => bytes;

        public Full? Before => before;
    }
}
