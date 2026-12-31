using System.Buffers;

namespace Odinson.Documents;

// Finds where one value ends, while its bytes arrive in pieces. It looks at each byte once and remembers where it is in
// between. It does not check the value: whatever is wrong with it, the reader finds afterwards.
internal struct ValueScanner
{
    private const int MaxDepth = 64;

    private static readonly SearchValues<byte> s_structure = SearchValues.Create("\"{}[]"u8);
    private static readonly SearchValues<byte> s_scalarEnds = SearchValues.Create(" \t\r\n,:\"{}[]"u8);

    private State _state;
    private int _depth;

    private enum State
    {
        Start,
        Scalar,
        Structure,
        String,
        AfterBackslash,
    }

    // True if the value ends in these bytes, which follow those of the last call. Length counts them up to there.
    public bool TryFindEnd(ReadOnlySpan<byte> bytes, out int length)
    {
        length = 0;
        while (length < bytes.Length)
        {
            ReadOnlySpan<byte> rest = bytes[length..];
            bool isEnd = false;
            length += _state switch
            {
                State.Start => Start(rest[0]),
                State.Scalar => PassScalar(rest, out isEnd),
                State.Structure => PassStructure(rest, out isEnd),
                State.String => PassString(rest, out isEnd),
                _ => PassEscaped(),
            };
            if (isEnd)
                return true;
        }

        return false;
    }

    private int Start(byte first)
    {
        _state = first is (byte)'"' or (byte)'{' or (byte)'[' ? State.Structure : State.Scalar;

        // Whatever a scalar begins with belongs to it, so that every value has at least one byte.
        return _state == State.Scalar ? 1 : 0;
    }

    private static int PassScalar(ReadOnlySpan<byte> bytes, out bool isEnd)
    {
        int end = bytes.IndexOfAny(s_scalarEnds);
        isEnd = end >= 0;
        return isEnd ? end : bytes.Length;
    }

    private int PassStructure(ReadOnlySpan<byte> bytes, out bool isEnd)
    {
        isEnd = false;
        int next = bytes.IndexOfAny(s_structure);
        if (next < 0)
            return bytes.Length;
        switch (bytes[next])
        {
            case (byte)'"':
                _state = State.String;
                break;
            case (byte)'{' or (byte)'[':
                // The reader refuses a deeper value, so there is no point in waiting for its rest.
                isEnd = ++_depth > MaxDepth;
                break;
            default:
                isEnd = --_depth == 0;
                break;
        }

        return next + 1;
    }

    private int PassString(ReadOnlySpan<byte> bytes, out bool isEnd)
    {
        isEnd = false;
        int next = bytes.IndexOfAny((byte)'"', (byte)'\\');
        if (next < 0)
            return bytes.Length;
        if (bytes[next] == '\\')
        {
            _state = State.AfterBackslash;
        }
        else
        {
            _state = State.Structure;
            isEnd = _depth == 0;
        }

        return next + 1;
    }

    private int PassEscaped()
    {
        _state = State.String;
        return 1;
    }
}
