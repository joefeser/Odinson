using Microsoft.CodeAnalysis;

namespace Odinson.Tests.Generation;

// An editor runs the generator at every key. What an edit does not concern must not be made again.
public sealed class CachingTests
{
    private const string Source = "[Json] partial class A { public List<int>? X { get; set; } [JsonIgnore] public object? Y { get; set; } }";

    [Fact]
    public void AnEditElsewhereMakesNothingAgain()
    {
        var compiled = new Compiled(Source);
        compiled.Add("class Other;");

        AssertReasons(compiled, IncrementalStepRunReason.Unchanged, IncrementalStepRunReason.Cached);
    }

    [Fact]
    public void AnEditThatChangesNoMemberWritesNothingAgain()
    {
        var compiled = new Compiled(Source);
        compiled.Replace(Source + " // more");

        AssertReasons(compiled, IncrementalStepRunReason.Unchanged, IncrementalStepRunReason.Cached);
    }

    [Fact]
    public void AnEditOfAMemberCounts()
    {
        var compiled = new Compiled(Source);
        compiled.Replace(Source.Replace("X", "Z"));

        AssertReasons(compiled, IncrementalStepRunReason.Modified, IncrementalStepRunReason.Modified);
        Assert.Contains("\"Z\"u8", compiled.Result.GeneratedSources.Single().SourceText.ToString());
    }

    private static void AssertReasons(Compiled compiled, IncrementalStepRunReason types, IncrementalStepRunReason output)
    {
        Assert.Contains(compiled.Result.TrackedSteps["Types"].Single().Outputs.Single().Reason, new[] { types, IncrementalStepRunReason.Cached }.Take(types == IncrementalStepRunReason.Modified ? 1 : 2));
        Assert.Equal(output, compiled.Result.TrackedOutputSteps.Single().Value.Single().Outputs.Single().Reason);
    }
}
