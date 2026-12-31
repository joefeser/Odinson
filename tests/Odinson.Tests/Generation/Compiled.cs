using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Odinson.Generator;

namespace Odinson.Tests.Generation;

// A small program, compiled with the generator.
internal sealed class Compiled
{
    private const string Usings = """
        global using System;
        global using System.Collections.Generic;
        global using System.Text.Json.Serialization;
        global using JsonAttribute = Odinson.JsonAttribute;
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

    public Compiled(string source, LanguageVersion version = LanguageVersion.CSharp14)
    {
        _options = new CSharpParseOptions(version);
        _compilation = CSharpCompilation.Create("Sample", [Parse(Usings, "Usings.cs"), Parse(source, "Sample.cs")], References,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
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

    private SyntaxTree Parse(string source, string path) => CSharpSyntaxTree.ParseText(source, _options, path);

    private void Run()
    {
        _driver = _driver.RunGeneratorsAndUpdateCompilation(_compilation, out Compilation output, out _);
        Problems = [.. output.GetDiagnostics().Where(static diagnostic => diagnostic.Severity >= DiagnosticSeverity.Warning)];
    }
}
