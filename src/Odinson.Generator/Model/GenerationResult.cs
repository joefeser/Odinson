namespace Odinson.Generator.Model;

// The model is null if a diagnostic says why no code can be made.
internal sealed record GenerationResult(TypeModel? Type, EquatableArray<DiagnosticModel> Diagnostics);
