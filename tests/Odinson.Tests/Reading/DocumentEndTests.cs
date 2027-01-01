using System.Runtime.InteropServices;
using System.Text;
using Odinson.Tests.Generation;

namespace Odinson.Tests.Reading;

// The reader looks at many bytes at once. None of them may be behind the document: here the next one can't be read at all.
public sealed class DocumentEndTests
{
    [Fact]
    public void NothingBehindADocumentIsRead()
    {
        // Windows has no mmap, and the code is the same there.
        if (OperatingSystem.IsWindows())
            return;
        using var area = new EndedMemory();
        foreach (string document in Documents())
        {
            byte[] json = Encoding.UTF8.GetBytes(document);
            for (int length = 0; length <= json.Length; length++)
            {
                Span<byte> atEnd = area.Last(length);
                json.AsSpan(0, length).CopyTo(atEnd);
                bool isRead = JsonExtensions.TryFromJson<Sought>(atEnd, out _, out JsonError error, out int position);
                Assert.Equal(JsonExtensions.TryFromJson<Sought>(json.AsSpan(0, length), out _, out JsonError expected, out int expectedPosition), isRead);
                Assert.Equal((expected, expectedPosition), (error, position));
            }
        }
    }

    private static IEnumerable<string> Documents()
    {
        string[] names = ["id", "text", "inner", "a", "a name of more than sixteen bytes", "q\\\"q", "日本"];
        string[] values = ["1", "-1.25e+10", "true", "null", "\"\"", "\"a text of more than sixteen bytes\"", "\"\\u3042\\n\"", "{\"id\":2,\"b\":[1,{}]}", "[[],{\"text\":\"\"}]"];
        foreach (string between in new[] { "", " ", "\n  ", "\n" + new string(' ', 14) })
        {
            foreach (string name in names)
            {
                foreach (string value in values)
                    yield return $"{{{between}\"id\":7,{between}\"{name}\":{value},{between}\"text\": \"t\"}}";
            }
        }
    }

    // A few pages, and one behind them that can't be read.
    private sealed unsafe class EndedMemory : IDisposable
    {
        private const int ReadAndWrite = 3, Nothing = 0, PrivateOnLinux = 0x22, PrivateOnMac = 0x1002;

        private readonly int _room = Environment.SystemPageSize;
        private readonly byte* _start;

        public EndedMemory()
        {
            _start = Map(null, 2 * _room, ReadAndWrite, OperatingSystem.IsMacOS() ? PrivateOnMac : PrivateOnLinux, -1, 0);
            Assert.NotEqual(-1, (nint)_start);
            Assert.Equal(0, Protect(_start + _room, _room, Nothing));
        }

        public Span<byte> Last(int length) => new(_start + _room - length, length);

        public void Dispose() => _ = Unmap(_start, 2 * _room);

        [DllImport("libc", EntryPoint = "mmap")]
        private static extern byte* Map(void* address, nint length, int access, int kind, int file, nint offset);

        [DllImport("libc", EntryPoint = "mprotect")]
        private static extern int Protect(void* address, nint length, int access);

        [DllImport("libc", EntryPoint = "munmap")]
        private static extern int Unmap(void* address, nint length);
    }
}
