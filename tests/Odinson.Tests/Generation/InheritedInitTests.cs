using System.Reflection;

namespace Odinson.Tests.Generation;

// An init-only setter is called through an accessor. That of a generic class is found by its open form only, and from a class
// with the same type parameters and constraints.
public sealed class InheritedInitTests
{
    [Fact]
    public void AGenericBase()
    {
        Judge.Everything(new OfReferences { Items = [new("a", 2)], First = new("b", 1), ByName = new() { ["c"] = new("d", 3) }, Next = 5, Own = 6 });
        Judge.Everything(new OfReferences());
        Judge.Everything(new OfValues { Items = [1, 2], First = -3, ByName = new() { ["c"] = 4 }, Next = 5, Own = 6 });
        Judge.Everything(new OfValues());
        Judge.Everything(new OfNullables { Items = [1, null], First = null, Next = 5 });
        Judge.Everything(new OfLists { Items = [[1], null!], First = [2] });
    }

    // The initializer sets a required member, so there is no accessor.
    [Fact]
    public void ARequiredMemberOfAGenericBase()
    {
        Judge.Everything(new OfRequired { Id = 7, Name = "a", Rest = [1] });
        Judge.Read<OfRequired>("""{"Name":"a"}""");
    }

    [Fact]
    public void ABaseInsideAGenericClass()
    {
        Judge.Everything(new OfNested { Outer = "a", Inner = 5, Both = new() { ["k"] = [6] } });
        Judge.Everything(new OfBaseOfBase { Items = [[1]], First = [2], Level = ["x"] });
    }

    [Fact]
    public void TheMemberForUnknownOnes()
    {
        const string Extra = """{"Value":1,"Other":[2]}""";
        Assert.Equal(Extra, OfExtra.FromJson(Extra)!.ToJson());
    }

    [Theory]
    [InlineData("int", "3")]
    [InlineData("string", "\"a\"")]
    [InlineData("B", "{\"N\":1}")]
    [InlineData("int?", "null")]
    [InlineData("List<B?>", "[null,{\"N\":1}]")]
    public void ABaseOfAnotherAssembly(string argument, string json)
    {
        Compiled compiled = Compiled.Against("""
            [Json] public partial class B { public int N { get; set; } }
            public class Page<T> { public T? First { get; init; } public T[]? Items { get; init; } public class Part<U> { public Dictionary<string, T>? Left { get; init; } public U? Right { get; init; } } }
            """,
            "[Json] public partial class A : Page<" + argument + "> { public int Own { get; init; } } [Json] public partial class C : Page<" + argument + ">.Part<long>;" +
            "public static class S { public static string Run() => A.FromJson(" + Quote($"{{\"First\":{json},\"Items\":[{json}],\"Own\":4}}") + ")!.ToJson() + C.FromJson(" + Quote($"{{\"Left\":{{\"k\":{json}}},\"Right\":5}}") + ")!.ToJson(); }");

        Assert.Empty(compiled.Diagnostics);
        Assert.Empty(compiled.Problems);
        Assert.Equal($$"""{"Own":4,"First":{{json}},"Items":[{{json}}]}{"Left":{"k":{{json}}},"Right":5}""", Run(compiled));
    }

    [Theory]
    [InlineData("", "string", "\"a\"")]
    [InlineData("where T : struct", "int", "1")]
    [InlineData("where T : unmanaged", "int", "1")]
    [InlineData("where T : class", "string", "\"a\"")]
    [InlineData("where T : class?", "string", "\"a\"")]
    [InlineData("where T : notnull", "string", "\"a\"")]
    [InlineData("where T : B, new()", "B", "{\"N\":1}")]
    [InlineData("where T : System.IComparable<T>, System.IFormattable", "int", "1")]
    public void AnyConstraint(string constraints, string argument, string json)
    {
        var compiled = new Compiled($$"""
            [Json] public partial class B { public int N { get; set; } }
            public class P<T> {{constraints}} { public T X { get; init; } = default!; }
            [Json] public partial class A : P<{{argument}}>;
            public static class S { public static string Run() => A.FromJson({{Quote($"{{\"X\":{json}}}")}})!.ToJson(); }
            """);

        Assert.Empty(compiled.Diagnostics);
        Assert.Empty(compiled.Problems);
        Assert.Equal($$"""{"X":{{json}}}""", Run(compiled));
    }

    [Fact]
    public void AShadowedTypeParameterInNestedGenericBases()
    {
        var compiled = new Compiled("""
            #pragma warning disable CS0693
            public class Outer<T> where T : class, System.IComparable<T>
            {
                public class Base
                {
                    public T? OuterValue { get; init; }
                }

                public class Middle<U> : Base where U : T
                {
                    public class Inner<T> : Base where T : struct, System.IComparable<T>
                    {
                        public U? FromMiddle { get; init; }
                        public T? FromInner { get; init; }
                        public List<T?>? Items { get; init; }
                        public Dictionary<T, int>? Counts { get; init; }
                    }
                }
            }
            [Json] public partial class A : Outer<string>.Middle<string>.Inner<int>;
            public static class S
            {
                public static string Run() => A.FromJson("{\"OuterValue\":\"o\",\"FromMiddle\":\"a\",\"FromInner\":7,\"Items\":[1,null],\"Counts\":{\"2\":3}}")!.ToJson();
            }
            """);

        Assert.Empty(compiled.Diagnostics);
        Assert.Empty(compiled.Problems);
        Assert.Equal("""{"FromMiddle":"a","FromInner":7,"Items":[1,null],"Counts":{"2":3},"OuterValue":"o"}""", Run(compiled));
    }

    [Fact]
    public void ShadowedTypeParametersWithCollidingNamesAndKeywords()
    {
        var compiled = new Compiled("""
            #pragma warning disable CS0693
            public class Outer<T, T1>
            {
                public class Middle<T>
                {
                    public class Inner<T, T2>
                    {
                        public T? Value { get; init; }
                        public T2? Other { get; init; }
                    }
                }
            }
            public class OuterKey<@int>
            {
                public class InnerKey<@int>
                {
                    public @int? Value { get; init; }
                }
            }
            [Json] public partial class A : Outer<string, double>.Middle<long>.Inner<int, string>;
            [Json] public partial class B : OuterKey<string>.InnerKey<int>;
            public static class S
            {
                public static string Run() => A.FromJson("{\"Value\":5,\"Other\":\"x\"}")!.ToJson() + B.FromJson("{\"Value\":9}")!.ToJson();
            }
            """);

        Assert.Empty(compiled.Diagnostics);
        Assert.Empty(compiled.Problems);
        string generatedB = compiled.Result.GeneratedSources.Single(static source => source.HintName == "B.Json.g.cs").SourceText.ToString();
        Assert.Contains("SetterOfValue<@int, int1>", generatedB, StringComparison.Ordinal);
        Assert.Contains("OuterKey<@int>.InnerKey<int1> target, int1 value", generatedB, StringComparison.Ordinal);
        Assert.Equal("""{"Value":5,"Other":"x"}{"Value":9}""", Run(compiled));
    }

    [Fact]
    public void AShadowedTypeParameterInAnotherAssembly()
    {
        Compiled compiled = Compiled.Against("""
            #pragma warning disable CS0693
            public class Outer<T> where T : notnull
            {
                public class Middle<T> where T : System.IComparable<T>
                {
                    public class Inner<U>
                    {
                        public T? MiddleValue { get; init; }
                        public U? InnerValue { get; init; }
                        public Dictionary<T, U[]>? Both { get; init; }
                    }
                }
            }
            """,
            """
            [Json] public partial class A : Outer<string>.Middle<long>.Inner<int>;
            public static class S
            {
                public static string Run() => A.FromJson("{\"MiddleValue\":4,\"InnerValue\":5,\"Both\":{\"6\":[7,8]}}")!.ToJson();
            }
            """);

        Assert.Empty(compiled.Diagnostics);
        Assert.Empty(compiled.Problems);
        Assert.Equal("""{"MiddleValue":4,"InnerValue":5,"Both":{"6":[7,8]}}""", Run(compiled));
    }

    private static string Quote(string text) => $"\"{text.Replace("\"", "\\\"", StringComparison.Ordinal)}\"";

    private static string Run(Compiled compiled)
    {
        try
        {
            return (string)compiled.Load().GetType("S")!.GetMethod("Run")!.Invoke(null, null)!;
        }
        catch (TargetInvocationException error)
        {
            return error.InnerException!.ToString();
        }
    }
}
