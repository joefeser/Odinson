namespace Odinson.Generator.Model;

// An enum that JSON holds by name. The names are in the order in which they are looked at.
internal sealed record EnumModel(ulong Maximum, bool IsSigned, bool CanCombine, EquatableArray<EnumNameModel> Names);

// IsExact: the name is not found in another case.
internal sealed record EnumNameModel(string Text, ulong Value, bool IsExact);
