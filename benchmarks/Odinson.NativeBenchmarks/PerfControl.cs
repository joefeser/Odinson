namespace Odinson.Benchmarks;

// Switches the counters of a waiting `perf stat --control` on and off, so that they see only the part in between.
internal sealed class PerfControl : IDisposable
{
    private readonly StreamWriter? _commands;
    private readonly StreamReader? _answers;

    public PerfControl(string? commandPipe, string? answerPipe)
    {
        if (commandPipe is null || answerPipe is null)
            return;
        _commands = new StreamWriter(commandPipe) { AutoFlush = true };
        _answers = new StreamReader(answerPipe);
        Send("enable");
    }

    public void Dispose()
    {
        if (_commands is null)
            return;
        Send("disable");
        _commands.Dispose();
        _answers!.Dispose();
    }

    private void Send(string command)
    {
        _commands!.Write(command + "\n");
        _answers!.ReadLine();
    }
}
