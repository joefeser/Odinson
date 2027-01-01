using System.Collections.Immutable;
using System.Reflection;
using System.Runtime.Loader;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Emit;
using Odinson.Generator;

namespace Odinson.Tests.Generation;

// A small program, compiled with the generator.
internal sealed class Compiled
{
    private const string Usings = """
        global using System;
        global using System.Collections.Generic;
        global using System.IO;
        global using System.Linq;
        global using System.Threading;
        global using System.Threading.Tasks;
        global using System.Text.Json.Serialization;
        global using JsonAttribute = Odinson.JsonAttribute;
        global using JsonReader = Odinson.JsonReader;
        global using JsonWriter = Odinson.JsonWriter;
        """;

    private static readonly ImmutableArray<MetadataReference> References =
    [
        .. ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
            .Where(static path => Path.GetFileName(path).StartsWith("System.", StringComparison.Ordinal) || Path.GetFileName(path) == "Odinson.dll")
            .Select(static path => MetadataReference.CreateFromFile(path)),
    ];

    private readonly CSharpParseOptions _options;
    private Compilation _compilation;
    private GeneratorDriver _driver;
    private byte[]? _library;

    public Compiled(string source, LanguageVersion version = LanguageVersion.CSharp14)
        : this(source, version, Usings)
    {
    }

    // With the namespaces that a new project imports. A source without statements gives a library.
    public Compiled(string source, string more)
        : this(source, LanguageVersion.CSharp14, Usings, more)
    {
    }

    // As in a project without implicit usings: the package's own alias, and what the source itself imports.
    public static Compiled OnItsOwn(string source) => new(source, LanguageVersion.CSharp14, ["global using JsonAttribute = Odinson.JsonAttribute;"]);

    // As a project called Sample that refers to a library, which is compiled with the generator too.
    public static Compiled Against(string library, string source)
    {
        var first = new Compiled(library);
        Assert.Empty(first.Problems);
        using var image = new MemoryStream();
        first.Emit(image, "Library");
        return new(source, LanguageVersion.CSharp14, [Usings], [MetadataReference.CreateFromImage(image.ToArray())]) { _library = image.ToArray() };
    }

    private Compiled(string source, LanguageVersion version, params string[] others)
        : this(source, version, others, [])
    {
    }

    private Compiled(string source, LanguageVersion version, string[] others, MetadataReference[] libraries)
    {
        _options = new CSharpParseOptions(version);
        SyntaxTree sample = Parse(source, "Sample.cs");
        OutputKind kind = sample.GetRoot().ChildNodes().Any(static node => node is GlobalStatementSyntax) ? OutputKind.ConsoleApplication : OutputKind.DynamicallyLinkedLibrary;
        _compilation = CSharpCompilation.Create("Sample", [.. others.Select((other, i) => Parse(other, $"Other{i}.cs")), sample], [.. References, .. libraries],
            // The SDK switches these off too: a library for .NET 10 is used on a later .NET.
            new CSharpCompilationOptions(kind, nullableContextOptions: NullableContextOptions.Enable)
                .WithSpecificDiagnosticOptions([new("CS1701", ReportDiagnostic.Suppress), new("CS1702", ReportDiagnostic.Suppress)]));
        _driver = CSharpGeneratorDriver.Create([new OdinsonGenerator().AsSourceGenerator()], parseOptions: _options,
            driverOptions: new GeneratorDriverOptions(IncrementalGeneratorOutputKind.None, trackIncrementalGeneratorSteps: true));
        Run();
    }

    public GeneratorRunResult Result => _driver.GetRunResult().Results.Single();

    public IEnumerable<string> Diagnostics => Result.Diagnostics.Select(static diagnostic => $"{diagnostic.Id} {diagnostic.GetMessage()}");

    // Errors and warnings of the whole program, generated code included.
    public ImmutableArray<Diagnostic> Problems { get; private set; }

    public void Add(string source)
    {
        _compilation = _compilation.AddSyntaxTrees(Parse(source, "Added.cs"));
        Run();
    }

    public void Replace(string source)
    {
        _compilation = _compilation.ReplaceSyntaxTree(_compilation.SyntaxTrees.Single(static tree => tree.FilePath == "Sample.cs"), Parse(source, "Sample.cs"));
        Run();
    }

    public Assembly Load()
    {
        using var image = new MemoryStream();
        Emit(image, "Sample");
        image.Position = 0;
        var context = new AssemblyLoadContext(null);
        if (_library is not null)
            context.LoadFromStream(new MemoryStream(_library));
        return context.LoadFromStream(image);
    }

    private void Emit(MemoryStream image, string name)
    {
        Compilation output = _compilation.AddSyntaxTrees(Result.GeneratedSources.Select(static source => source.SyntaxTree)).WithAssemblyName(name);
        EmitResult emitted = output.Emit(image);
        Assert.True(emitted.Success, string.Join('\n', emitted.Diagnostics));
    }

    private SyntaxTree Parse(string source, string path) => CSharpSyntaxTree.ParseText(source, _options, path);

    private void Run()
    {
        _driver = _driver.RunGeneratorsAndUpdateCompilation(_compilation, out Compilation output, out _);
        Problems = [.. output.GetDiagnostics().Where(static diagnostic => diagnostic.Severity >= DiagnosticSeverity.Warning)];
    }
}
