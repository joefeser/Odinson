using System.Reflection;

namespace Odinson.Benchmarks;

// Runs one benchmark a given number of times, for tools that count what a whole process does.
internal static class Repeat
{
    public static void Run(string name, int times)
    {
        var benchmarks = new JsonBenchmarks();
        benchmarks.Setup();
        MethodInfo method = typeof(JsonBenchmarks).GetMethod(name) ?? throw new ArgumentException($"There is no benchmark {name}.");
        long check = 0;
        if (method.ReturnType == typeof(int))
        {
            var run = method.CreateDelegate<Func<int>>(benchmarks);
            for (int i = 0; i < times; i++)
                check += run();
        }
        else
        {
            var run = method.CreateDelegate<Func<object?>>(benchmarks);
            for (int i = 0; i < times; i++)
                check += run() is null ? 0 : 1;
        }

        Console.WriteLine(check);
    }
}
