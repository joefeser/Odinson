using System.ComponentModel;
using System.Reflection;
using Odinson.Tests.Generation;

namespace Odinson.Tests.Compatibility;

// Files that use Odinson often import System.Text.Json too. No name of ours may then mean two things.
public sealed class NameTests
{
    [Fact]
    public void EveryTypeCanBeNamedNextToSystemTextJson()
    {
        string[] names = [.. typeof(JsonReader).Assembly.GetExportedTypes()
            .Where(static type => type.GetCustomAttribute<EditorBrowsableAttribute>() is null && !type.IsSpecialName)
            .Select(static type => type.IsGenericType ? $"{type.Name.Split('`')[0]}<>" : type.Name)];
        var compiled = Compiled.OnItsOwn($$"""
            using System;
            using System.Text.Json;
            using System.Text.Json.Nodes;
            using System.Text.Json.Serialization;
            using System.Text.Json.Serialization.Metadata;
            using Odinson;

            [Json(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
            public partial record Order(int Id, JsonAny More);

            public static class Names
            {
                public static readonly Type[] All = [{{string.Join(", ", names.Select(static name => $"typeof({name})"))}}];
            }
            """);

        Assert.Contains("JsonAny", names);
        Assert.Empty(compiled.Diagnostics);
        Assert.Empty(compiled.Problems);
    }
}
