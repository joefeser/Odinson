using BenchmarkDotNet.Running;
using Odinson.Benchmarks;

if (args is ["repeat", var name, var times])
    Repeat.Run(name, int.Parse(times, System.Globalization.CultureInfo.InvariantCulture));
else
    BenchmarkSwitcher.FromAssembly(typeof(JsonBenchmarks).Assembly).Run(args);
