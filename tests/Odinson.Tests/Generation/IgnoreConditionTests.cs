using System.Text.Json;
using System.Text.Json.Serialization;

namespace Odinson.Tests.Generation;

// Of a whole type. System.Text.Json has them for all types at once, or for one with the attribute, from .NET 11 on.
public sealed class IgnoreConditionTests
{
    private static readonly JsonSerializerOptions s_withoutNulls = new() { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };
    private static readonly JsonSerializerOptions s_withoutDefaults = new() { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault };

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MembersAreLeftOutAsInSystemTextJson(bool isFull)
    {
        Judge.Write(Fill(new NullsLeftOut(), isFull), s_withoutNulls);
        Judge.Write(Fill(new DefaultsLeftOut(), isFull), s_withoutDefaults);
        Judge.Everything(Fill(new NothingLeftOut(), isFull));
        Judge.Write(isFull ? new NullsLeftOutValue(1, "a", 2) : default, s_withoutNulls);
    }

    [Fact]
    public void AnotherTypeInsideKeepsItsOwn()
    {
        var value = new NullsLeftOut { Inner = new Dense() };

        Assert.Equal("""{"Number":0,"Time":"00:00:00","Day":0,"Inner":{"Text":null,"Number":0},"AlwaysThere":null,"AlwaysANumber":0}""", value.ToJson());
    }

    [Fact]
    public void WhatIsLeftOutInWritingIsStillRead()
    {
        NullsLeftOut read = NullsLeftOut.FromJson("""{"Number":1,"Text":"a","Maybe":2,"List":[null]}""")!;

        Assert.Equal((1, "a", 2), (read.Number, read.Text, read.Maybe));
        Assert.Equal([null], read.List!);
    }

    [Fact]
    public void ACycleIsLeftOutOrNull()
    {
        var link = new SparseLink { Id = 1 };
        link.Next = link;
        link.All = [link, new SparseLink { Id = 2, Next = link }, null];

        Judge.Write(link, new JsonSerializerOptions { ReferenceHandler = ReferenceHandler.IgnoreCycles, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull });
    }

    [Fact]
    public void AListedTypeCanHaveOne()
    {
        Assert.Equal("""{"Weight":1}""", new Parcel<string> { Weight = 1 }.ToJson());
        Assert.Equal("""{"Content":"a","Weight":1}""", new Parcel<string> { Content = "a", Weight = 1 }.ToJson());
    }

    // .NET 10 lets nobody put the attribute there, but the generator sees it.
    [Theory]
    [InlineData("WhenWritingNull", "WhenWritingNull")]
    [InlineData("WhenWritingDefault", "WhenWritingDefault")]
    [InlineData("Never", "Never")]
    public void TheAttributeOnTheTypeDoesTheSame(string onType, string option)
    {
        Assert.Equal(CodeOf($"[Json(DefaultIgnoreCondition = JsonIgnoreCondition.{option})]"), CodeOf($"[Json, JsonIgnore(Condition = JsonIgnoreCondition.{onType})]"));

        // It comes before the option.
        string other = onType == "Never" ? "WhenWritingNull" : "Never";
        Assert.Equal(CodeOf($"[Json(DefaultIgnoreCondition = JsonIgnoreCondition.{option})]"),
            CodeOf($"[Json(DefaultIgnoreCondition = JsonIgnoreCondition.{other}), JsonIgnore(Condition = JsonIgnoreCondition.{onType})]"));
    }

    [Fact]
    public void TheAttributeOnTheTypeCanCloseOneWay()
    {
        string write = CodeOf("[Json, JsonIgnore(Condition = JsonIgnoreCondition.WhenWriting)]"), read = CodeOf("[Json, JsonIgnore(Condition = JsonIgnoreCondition.WhenReading)]");

        Assert.DoesNotContain("value.Text is", write);
        Assert.Contains("Text = ", write);
        Assert.DoesNotContain("Text = ", read);
    }

    [Fact]
    public void ADerivedTypeDoesNotInheritIt()
    {
        const string Base = "class B { public string? X { get; set; } } ";

        Assert.Equal(CodeOf("[Json]", Base, ": B"), CodeOf("[Json]", "[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] " + Base, ": B"));
        Assert.NotEqual(CodeOf("[Json]", Base, ": B"), CodeOf("[Json(DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]", Base, ": B"));
    }

    // The constructor needs the value, so it gets it, as in System.Text.Json.
    [Fact]
    public void AConstructorsParameterIsReadInAnyCase()
    {
        Assert.Equal(new ReadByConstructor(5, "x"), ReadByConstructor.FromJson("""{"Number":5,"Text":"x"}"""));
        Judge.Read<ReadByConstructor>("""{"Number":5,"Text":"x"}""");
    }

    private static string CodeOf(string attributes, string before = "", string bases = "")
    {
        var compiled = new Compiled($"{before}{attributes} partial class A {bases} {{ public int Number {{ get; set; }} public string? Text {{ get; set; }} [JsonIgnore(Condition = JsonIgnoreCondition.Never)] public string? Own {{ get; set; }} }}");
        Assert.Empty(compiled.Diagnostics);
        return compiled.Result.GeneratedSources.Single().SourceText.ToString();
    }

    private static T Fill<T>(T value, bool isFull)
        where T : Sparse
    {
        if (isFull)
        {
            value.Number = value.AlwaysANumber = value.OwnDefault = 1;
            value.Maybe = 0;
            value.Time = TimeSpan.FromSeconds(1);
            value.Day = DayOfWeek.Friday;
            value.Text = value.AlwaysThere = value.OwnNull = value.Hidden = "a";
            value.Field = string.Empty;
            value.List = [null, "b"];
            value.Map = new() { ["a"] = null };
            value.Inner = new Dense { Text = "b", Number = 1 };
        }

        return value;
    }
}

[Json]
public partial record ReadByConstructor([property: JsonIgnore(Condition = JsonIgnoreCondition.WhenReading)] int Number, string? Text);
