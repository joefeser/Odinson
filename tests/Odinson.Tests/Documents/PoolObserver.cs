using System.Collections.Concurrent;
using System.Diagnostics.Tracing;

namespace Odinson.Tests.Documents;

// Counts for each buffer of the shared pools how often it was rented and not given back by the code that the test called. The
// test host uses the pools too, from threads of its own.
internal sealed class PoolObserver : EventListener
{
    private const int Rented = 1;
    private const int Returned = 3;

    private readonly ConcurrentDictionary<(int Pool, int Buffer), int> _open = new();
    private int _rented;

    // Goes with the test's code from thread to thread.
    private static readonly AsyncLocal<PoolObserver?> s_current = new();

    public PoolObserver() => s_current.Value = this;

    public void AssertAllWentBackOnce()
    {
        Assert.NotEqual(0, _rented);
        Assert.All(_open, static buffer => Assert.Equal(0, buffer.Value));
    }

    protected override void OnEventSourceCreated(EventSource eventSource)
    {
        if (eventSource.Name == "System.Buffers.ArrayPoolEventSource")
            EnableEvents(eventSource, EventLevel.Verbose);
    }

    protected override void OnEventWritten(EventWrittenEventArgs eventData)
    {
        if (eventData.EventId is not (Rented or Returned) || s_current.Value != this)
            return;
        bool isRented = eventData.EventId == Rented;
        var buffer = ((int)eventData.Payload![2]!, (int)eventData.Payload[0]!);
        _open.AddOrUpdate(buffer, isRented ? 1 : -1, (_, count) => count + (isRented ? 1 : -1));
        if (isRented)
            Interlocked.Increment(ref _rented);
    }
}
