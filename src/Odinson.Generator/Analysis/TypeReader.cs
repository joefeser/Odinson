using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Odinson.Generator.Model;

namespace Odinson.Generator.Analysis;

// Turns a [Json] type into its model, or into diagnostics that say why not.
internal sealed class TypeReader(Compilation compilation, CancellationToken cancellation)
{
    private readonly List<DiagnosticModel> _diagnostics = [];

    // The [Json] types in the members that are written.
    private readonly HashSet<ITypeSymbol> _contained = new(SymbolEqualityComparer.Default);

    public GenerationResult Read(INamedTypeSymbol type)
    {
        CheckType(type);
        TypeModel? model = HasErrors ? null : CreateModel(type);
        return new GenerationResult(HasErrors ? null : model, new EquatableArray<DiagnosticModel>([.. _diagnostics]));
    }

    private bool HasErrors => _diagnostics.Any(static diagnostic => Diagnostics.Find(diagnostic.Id).DefaultSeverity == DiagnosticSeverity.Error);

    private void CheckType(INamedTypeSymbol type)
    {
        if (((CSharpCompilation)compilation).LanguageVersion < LanguageVersion.CSharp13)
            Report(Diagnostics.OldLanguage, type);

        string? reason = type switch
        {
            { IsStatic: true } => "it is static",
            { IsAbstract: true } when !DerivedTypesReader.HasList(type) => "it is abstract and has no list of derived types",
            { IsRefLikeType: true } => "it is a ref struct",
            { IsFileLocal: true } => "it is local to its file",
            _ when Outward(type).Any(static level => level.IsGenericType) => "it is generic, or inside a generic type",
            _ when ValueClassifier.IsCollection(type) => "it is a collection",
            _ => null,
        };
        if (reason is not null)
            Report(Diagnostics.UnsupportedType, type, type.Name, reason);

        foreach (INamedTypeSymbol level in Outward(type))
        {
            if (!Declarations(level).Any(static declaration => declaration.Modifiers.Any(SyntaxKind.PartialKeyword)))
                Report(Diagnostics.NotPartial, level, level.Name);
        }

        var attributes = new JsonAttributes(type);
        CheckAttributes(type, attributes);
        if (attributes.Has("JsonConverter"))
            Report(Diagnostics.UnsupportedAttribute, type, type.Name, "JsonConverter");
    }

    private TypeModel CreateModel(INamedTypeSymbol type)
    {
        var attributes = new JsonAttributes(type);
        IMethodSymbol? constructor = ConstructorSelector.Select(type);
        if (constructor is null && !type.IsAbstract)
            Report(Diagnostics.NoConstructor, type, type.Name);

        var settings = new JsonSettings(type);
        if (settings.ReferenceHandler is not (CycleReader.Unspecified or CycleReader.IgnoreCycles))
            Report(Diagnostics.UnsupportedReferenceHandler, type, type.Name);
        var members = new List<(int Order, MemberModel Member)>();
        var unread = new List<string>();
        var extra = new ExtraMemberReader(attributes);
        var bound = new HashSet<IParameterSymbol>(SymbolEqualityComparer.Default);
        foreach (FoundMember found in new MemberFinder(compilation, type).Find())
        {
            cancellation.ThrowIfCancellationRequested();
            IParameterSymbol? parameter = constructor?.Parameters.FirstOrDefault(parameter => IsFor(parameter, found));
            if (parameter is not null)
                bound.Add(parameter);
            if (ExtraMemberReader.IsMarked(found))
            {
                if (extra.Read(found, isParameter: parameter is not null) is { } problem)
                    Report(Diagnostics.UnusableExtraMembers, found.Symbol, $"{type.Name}.{found.Symbol.Name}", problem);
                continue;
            }

            MemberModel? member = CreateMember(type, attributes, found, parameter, settings);
            if (member is not null)
                members.Add((found.Attributes.Argument<int>("JsonPropertyOrder"), member));
            if (member is null or { Read: ReadMode.None })
                unread.Add(NameOf(found, settings));
        }

        foreach (IParameterSymbol parameter in constructor?.Parameters.Where(parameter => !bound.Contains(parameter)) ?? [])
            Report(Diagnostics.UnboundParameter, parameter, type.Name, parameter.Name);
        foreach (IGrouping<string, MemberModel> same in members.Select(static item => item.Member).GroupBy(static member => member.JsonName).Where(static group => group.Count() > 1))
            Report(Diagnostics.SameName, type, type.Name, same.Key);
        foreach (string name in DerivedTypesReader.MemberNames(type).Where(name => members.Any(item => item.Member.JsonName == name)))
            Report(Diagnostics.UnusableDerivedTypes, type, type.Name, $"its member '{name}' has the name of the one that says the type");

        var derived = new DerivedTypesReader(type, attributes);
        DerivedTypesModel? derivedTypes = derived.Read();
        if (derived.Problem is { } trouble)
            Report(Diagnostics.UnusableDerivedTypes, type, type.Name, trouble);

        ReportMix(type, settings.ReferenceHandler, _contained.Concat(derived.JsonTypes));

        INamedTypeSymbol[] listedBases = [.. Bases(type).Where(level => ValueClassifier.HasJsonAttribute(level) && DerivedTypesReader.IsListed(level) && ShowsInternals(level))];
        return new TypeModel(SymbolNames.Of(type), $"{FileName(type)}.Json.g.cs", type.IsValueType)
        {
            Namespace = type.ContainingNamespace.IsGlobalNamespace ? null : type.ContainingNamespace.ToDisplayString(SymbolDisplayFormat.CSharpErrorMessageFormat),
            Declarations = new EquatableArray<string>([.. Outward(type).Reverse().Select(Declare)]),
            Members = new EquatableArray<MemberModel>([.. members.OrderBy(static item => item.Order).Select(static item => item.Member)]),
            HasConstructorParameters = constructor is { Parameters.IsEmpty: false },
            RejectsUnknownMembers = attributes.Argument<int>("JsonUnmappedMemberHandling") == 1,
            ExtraMembers = extra.Member,
            UnreadNames = new EquatableArray<string>([.. unread]),
            IsAbstract = type.IsAbstract,
            DerivedTypes = derivedTypes,
            IsListed = DerivedTypesReader.IsListed(type),
            HidesListedWriting = listedBases.Length > 0,
            HidesListedReading = listedBases.Any(static level => !level.IsAbstract),
            HidesBaseMethods = Bases(type).Any(ValueClassifier.HasJsonAttribute),
            IgnoresCycles = settings.ReferenceHandler == CycleReader.IgnoreCycles && members.Any(static item => item.Member is { Value.CanHoldObjects: true, Write: not WriteMode.Never }),
        };
    }

    private void ReportMix(INamedTypeSymbol type, int handler, IEnumerable<ITypeSymbol> contained)
    {
        var cycles = new CycleReader(compilation, handler, cancellation);
        foreach (string other in contained.Where(other => !cycles.Fits(other)).Select(static other => other.Name).Distinct().OrderBy(static name => name, StringComparer.Ordinal))
            Report(Diagnostics.MixedReferenceHandling, type, type.Name, other);
    }

    // Whether what is internal in the type can be used in this compilation.
    private bool ShowsInternals(INamedTypeSymbol type) =>
        SymbolEqualityComparer.Default.Equals(type.ContainingAssembly, compilation.Assembly) || type.ContainingAssembly.GivesAccessTo(compilation.Assembly);

    private static string NameOf(FoundMember found, JsonSettings settings) =>
        found.Attributes.Argument<string>("JsonPropertyName") ?? NamingPolicy.Apply(settings.PropertyNamingPolicy, found.Symbol.Name);

    private MemberModel? CreateMember(INamedTypeSymbol type, JsonAttributes typeAttributes, FoundMember found, IParameterSymbol? parameter, JsonSettings settings)
    {
        string shown = $"{type.Name}.{found.Symbol.Name}";
        CheckAttributes(found.Symbol, found.Attributes);
        if (found.Attributes.Has("JsonInclude") && !found.CanRead && !found.CanWrite)
            Report(Diagnostics.NotAccessible, found.Symbol, shown);
        int condition = JsonIgnoreConditions.Of(found.Attributes);
        if (found.IsRequired && condition is (JsonIgnoreConditions.Always or JsonIgnoreConditions.WhenReading))
            Report(Diagnostics.RequiredIsIgnored, found.Symbol, shown);
        if (condition == JsonIgnoreConditions.Always)
            return null;
        var converters = new ConverterReader(compilation, type);
        var classifier = new ValueClassifier(converters, settings.UseStringEnumConverter);
        if (classifier.Classify(found.Type, found.Attributes) is not { } classified)
        {
            if (converters.Problem is { } problem)
                Report(Diagnostics.UnusableConverter, found.Symbol, shown, problem.Converter, problem.Reason);
            else
                Report(Diagnostics.UnsupportedMember, found.Symbol, shown, found.Type.ToDisplayString(), UnsupportedTypeAdvice.For(classifier.Unsupported ?? found.Type, compilation.Assembly));
            return null;
        }

        if (JsonIgnoreConditions.IsWritten(found.Attributes))
            _contained.UnionWith(classifier.JsonTypes);
        if (NumberHandling.Apply(classified, found.Attributes, typeAttributes) is not { } value)
        {
            Report(Diagnostics.NoNumbers, found.Symbol, shown);
            return null;
        }

        if (condition == JsonIgnoreConditions.WhenWritingNull && !value.CanBeNull)
            Report(Diagnostics.UnsupportedAttribute, found.Symbol, shown, "JsonIgnore(Condition = WhenWritingNull) for a value that is never null");

        ReadMode read = condition == JsonIgnoreConditions.WhenReading ? ReadMode.None
            : parameter is not null ? ReadMode.Constructor
            : !found.CanRead ? ReadMode.None
            : found.IsRequired ? ReadMode.Initializer
            : ReadMode.Assignment;
        if (read == ReadMode.None && condition != JsonIgnoreConditions.WhenReading && value.Kind is ValueKind.List or ValueKind.Set or ValueKind.Dictionary)
            Report(Diagnostics.NotFilled, found.Symbol, shown);

        return new MemberModel(SymbolNames.Escape(found.Symbol.Name), NameOf(found, settings), value)
        {
            Read = read,
            Write = !found.CanWrite ? WriteMode.Never : JsonIgnoreConditions.ToWriteMode(condition, value.CanBeNull),
            IsRequired = read != ReadMode.None && (found.IsRequired || found.Attributes.Has("JsonRequired")),
            IsPlain = found.IsPlain,
            DefaultValue = parameter is null ? "default!" : DefaultValueFormatter.Format(parameter),
            InitOwner = read == ReadMode.Assignment && found.IsInitOnly ? SymbolNames.Of(found.Symbol.ContainingType) : null,
            IsInitOwnerValueType = found.Symbol.ContainingType.IsValueType,
            ParameterIndex = parameter?.Ordinal ?? -1,
        };
    }

    private void CheckAttributes(ISymbol symbol, JsonAttributes attributes)
    {
        foreach (string name in attributes.Unsupported)
            Report(Diagnostics.UnsupportedAttribute, symbol, symbol.Name, name);
    }

    private void Report(DiagnosticDescriptor descriptor, ISymbol symbol, params string[] arguments) =>
        _diagnostics.Add(DiagnosticModel.Create(descriptor, symbol.Locations.FirstOrDefault(static location => location.IsInSource), arguments));

    private static bool IsFor(IParameterSymbol parameter, FoundMember member) =>
        string.Equals(parameter.Name, member.Symbol.Name, StringComparison.OrdinalIgnoreCase) && SymbolEqualityComparer.Default.Equals(parameter.Type, member.Type);


    private static IEnumerable<INamedTypeSymbol> Outward(INamedTypeSymbol type)
    {
        for (INamedTypeSymbol? level = type; level is not null; level = level.ContainingType)
            yield return level;
    }

    private static IEnumerable<INamedTypeSymbol> Bases(INamedTypeSymbol type)
    {
        for (INamedTypeSymbol? level = type.BaseType; level is not null; level = level.BaseType)
            yield return level;
    }

    private static IEnumerable<TypeDeclarationSyntax> Declarations(INamedTypeSymbol type) =>
        type.DeclaringSyntaxReferences.Select(static reference => reference.GetSyntax()).OfType<TypeDeclarationSyntax>();

    private static string Declare(INamedTypeSymbol type)
    {
        string keyword = type.TypeKind switch
        {
            TypeKind.Interface => "interface",
            TypeKind.Struct => type.IsRecord ? "record struct" : "struct",
            _ => type.IsRecord ? "record" : "class",
        };
        return $"partial {keyword} {SymbolNames.Escape(type.Name)}";
    }

    private static string FileName(INamedTypeSymbol type) =>
        string.Join(".", Namespaces(type).Reverse().Concat(Outward(type).Reverse().Select(static level => level.Name)));

    private static IEnumerable<string> Namespaces(INamedTypeSymbol type)
    {
        for (INamespaceSymbol level = type.ContainingNamespace; !level.IsGlobalNamespace; level = level.ContainingNamespace)
            yield return level.Name;
    }
}
