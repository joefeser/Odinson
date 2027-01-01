using System.Diagnostics;
using System.Runtime;
using System.Runtime.CompilerServices;

namespace Odinson.Benchmarks;

// Runs an operation until the JIT has its final code: until it has compiled nothing for half a second. By then it has measured
// how the methods are used and compiled them again with that. Native AOT needs one run, for what is created at the first use.
internal static class WarmUp
{
    private static readonly TimeSpan Quiet = TimeSpan.FromSeconds(0.5);

    public static void Run(Action operation)
    {
        long since = Stopwatch.GetTimestamp(), compiled = 0;
        do
        {
            operation();
            if (RuntimeFeature.IsDynamicCodeCompiled && JitInfo.GetCompiledMethodCount() is var now && now != compiled)
            {
                compiled = now;
                since = Stopwatch.GetTimestamp();
            }
        }
        while (RuntimeFeature.IsDynamicCodeCompiled && Stopwatch.GetElapsedTime(since) < Quiet);
    }
}
