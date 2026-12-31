using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Odinson.Generator.Analysis;
using Odinson.Generator.Emission;
using Odinson.Generator.Model;

namespace Odinson.Generator;

/// <summary>Writes the JSON reader and writer of each type with [Json].</summary>
[Generator(LanguageNames.CSharp)]
public sealed class OdinsonGenerator : IIncrementalGenerator
{
    /// <inheritdoc/>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        IncrementalValuesProvider<GenerationResult> results = context.SyntaxProvider.ForAttributeWithMetadataName(
            WellKnownNames.JsonAttribute,
            static (node, _) => node is TypeDeclarationSyntax,
            static (match, cancellation) => new TypeReader(match.SemanticModel.Compilation, cancellation).Read((INamedTypeSymbol)match.TargetSymbol))
            .WithTrackingName("Types");

        context.RegisterSourceOutput(results, static (output, result) =>
        {
            foreach (DiagnosticModel diagnostic in result.Diagnostics)
                output.ReportDiagnostic(diagnostic.ToDiagnostic());
            if (result.Type is { } type)
                output.AddSource(type.FileName, TypeEmitter.Emit(type));
        });
    }
}
