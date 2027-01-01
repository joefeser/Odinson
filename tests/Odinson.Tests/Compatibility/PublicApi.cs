using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace Odinson.Tests.Compatibility;

// The public and protected members of an assembly as text, one line for each. What a program can tell apart is in it: types,
// how parameters are passed, default values, constants and nullability. "hidden" is what only generated code should call.
internal static class PublicApi
{
    private const BindingFlags Declared = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    private static readonly NullabilityInfoContext Nullability = new();

    // Without the types that the compiler makes for extension members. Their names say nothing, and each member is listed as the
    // static method that it also is.
    public static string[] Describe(Assembly assembly) =>
        [.. assembly.GetExportedTypes().Where(static type => !type.IsSpecialName).OrderBy(static type => type.FullName, StringComparer.Ordinal).SelectMany(DescribeType)];

    private static IEnumerable<string> DescribeType(Type type)
    {
        string kind = type.IsEnum ? "enum" : type.IsInterface ? "interface" : type.IsValueType ? "struct" : "class";
        string modifiers = Words((type.IsAbstract && type.IsSealed, "static"), (type.IsAbstract && !type.IsSealed && type.IsClass, "abstract"),
            (type.IsSealed && !type.IsAbstract && type.IsClass, "sealed"), (Has<IsReadOnlyAttribute>(type), "readonly"), (type.IsByRefLike, "ref"));
        IEnumerable<Type> bases = type.GetInterfaces();
        if (type.BaseType is { } parent && parent != typeof(object) && parent != typeof(ValueType))
            bases = bases.Prepend(parent);
        string[] names = [.. bases.Select(Name).Order(StringComparer.Ordinal)];
        yield return $"{Hidden(type)}{modifiers}{kind} {type.Namespace}.{Name(type)}{(names.Length == 0 ? "" : $" : {string.Join(", ", names)}")}{Constraints(type.GetGenericArguments())}";
        foreach (string member in type.GetMembers(Declared).OrderBy(static member => member.Name, StringComparer.Ordinal).ThenBy(static member => member.ToString(), StringComparer.Ordinal).Select(DescribeMember).OfType<string>())
            yield return $"  {member}";
    }

    private static string? DescribeMember(MemberInfo member) => member switch
    {
        MethodInfo { IsSpecialName: false } method when IsSeen(method) => $"{Hidden(method)}{Modifiers(method)}{Return(method)} {method.Name}{Arguments(method)}({Parameters(method)}){Constraints(method.GetGenericArguments())}",
        MethodInfo { IsSpecialName: true } method when IsSeen(method) && method.Name.StartsWith("op_", StringComparison.Ordinal) => $"{Modifiers(method)}{Return(method)} {method.Name}({Parameters(method)})",
        ConstructorInfo constructor when IsSeen(constructor) => $"{Hidden(constructor)}{Modifiers(constructor)}new({Parameters(constructor)})",
        PropertyInfo property when property.GetAccessors(nonPublic: true).FirstOrDefault(IsSeen) is { } accessor => $"{Hidden(property)}{Modifiers(accessor)}{Type(property.PropertyType, Nullability.Create(property))} {(property.GetIndexParameters() is { Length: > 0 } index ? $"this[{Join(index)}]" : property.Name)} {{ {Words((IsSeen(property.GetMethod), "get;"), (IsSeen(property.SetMethod), IsInit(property) ? "init;" : "set;"))}}}",
        FieldInfo { IsSpecialName: false } field when field.IsPublic || field.IsFamily || field.IsFamilyOrAssembly => $"{Hidden(field)}{Words((field.IsLiteral, "const"), (field.IsStatic && !field.IsLiteral, "static"), (field.IsInitOnly, "readonly"))}{Type(field.FieldType, Nullability.Create(field))} {field.Name}{(field.IsLiteral ? $" = {Value(field.GetRawConstantValue())}" : "")}",
        EventInfo @event when IsSeen(@event.AddMethod) => $"{Hidden(@event)}event {Name(@event.EventHandlerType!)} {@event.Name}",
        _ => null,
    };

    private static bool IsSeen(MethodBase? method) => method is not null && (method.IsPublic || method.IsFamily || method.IsFamilyOrAssembly);

    private static bool IsInit(PropertyInfo property) => property.SetMethod?.ReturnParameter.GetRequiredCustomModifiers().Contains(typeof(IsExternalInit)) == true;

    private static string Modifiers(MethodBase method) => Words((method.IsFamily || method.IsFamilyOrAssembly, "protected"), (method.IsStatic, "static"),
        (method.IsAbstract, "abstract"), (method.IsVirtual && !method.IsAbstract && !method.IsFinal, "virtual"), (Has<IsReadOnlyAttribute>(method), "readonly"));

    private static string Return(MethodInfo method) => Type(method.ReturnType, Nullability.Create(method.ReturnParameter));

    private static string Arguments(MethodInfo method) => method.IsGenericMethod ? $"<{string.Join(", ", method.GetGenericArguments().Select(static type => type.Name))}>" : "";

    private static string Parameters(MethodBase method) => Join(method.GetParameters());

    private static string Join(ParameterInfo[] parameters) => string.Join(", ", parameters.Select(static parameter =>
    {
        bool isReference = parameter.ParameterType.IsByRef;
        string passing = Words((Has<ParamArrayAttribute>(parameter) || Has<ParamCollectionAttribute>(parameter), "params"), (IsScoped(parameter), "scoped"),
            (parameter.IsOut, "out"), (isReference && Has<IsReadOnlyAttribute>(parameter), "in"), (isReference && !parameter.IsOut && !Has<IsReadOnlyAttribute>(parameter), "ref"));
        return $"{passing}{Type(parameter.ParameterType, Nullability.Create(parameter))} {parameter.Name}{(parameter.HasDefaultValue ? $" = {Value(parameter.RawDefaultValue)}" : "")}";
    }));

    // The compiler makes this attribute's class itself, so it is not one to refer to.
    private static bool IsScoped(ParameterInfo parameter) => parameter.GetCustomAttributesData().Any(static data => data.AttributeType.Name == "ScopedRefAttribute");

    private static string Constraints(Type[] arguments) => string.Concat(arguments.Where(static argument => argument.IsGenericParameter).Select(static argument =>
    {
        IEnumerable<string> parts = argument.GetGenericParameterConstraints().Select(Name);
        if (argument.GenericParameterAttributes != GenericParameterAttributes.None)
            parts = parts.Prepend(argument.GenericParameterAttributes.ToString());
        string all = string.Join(", ", parts);
        return all.Length == 0 ? "" : $" where {argument.Name} : {all}";
    }));

    private static string Type(Type type, NullabilityInfo nullability)
    {
        if (type.IsByRef)
            type = type.GetElementType()!;
        string mark = !type.IsValueType && nullability.ReadState == NullabilityState.Nullable ? "?" : "";
        if (type.IsArray)
            return $"{Type(type.GetElementType()!, nullability.ElementType!)}[]{mark}";
        return type.IsGenericType && nullability.GenericTypeArguments.Length > 0
            ? $"{Plain(type)}<{string.Join(", ", type.GetGenericArguments().Zip(nullability.GenericTypeArguments, Type))}>{mark}"
            : Name(type) + mark;
    }

    private static string Name(Type type) => type.IsGenericType ? $"{Plain(type)}<{string.Join(", ", type.GetGenericArguments().Select(Name))}>" : type.Name;

    private static string Plain(Type type) => type.Name.Split('`')[0];

    private static string Value(object? value) => value is null ? "default" : Convert.ToString(value, CultureInfo.InvariantCulture)!;

    private static string Hidden(MemberInfo member) => member.GetCustomAttribute<EditorBrowsableAttribute>()?.State == EditorBrowsableState.Never ? "hidden " : "";

    private static bool Has<T>(ICustomAttributeProvider member)
        where T : Attribute => member.IsDefined(typeof(T), inherit: false);

    private static string Words(params ReadOnlySpan<(bool Applies, string Word)> words)
    {
        string text = "";
        foreach ((bool applies, string word) in words)
            text += applies ? $"{word} " : "";
        return text;
    }
}
