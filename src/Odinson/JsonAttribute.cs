using System.Text.Json.Serialization;

namespace Odinson;

/// <summary>Generates a JSON reader and writer for a partial type.</summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, Inherited = false)]
public sealed class JsonAttribute : Attribute
{
    /// <summary>How member names become JSON names. JsonPropertyName overrides it.</summary>
    public JsonKnownNamingPolicy PropertyNamingPolicy { get; set; }

    /// <summary>Whether the enums in this type's members are written by name. A JsonConverter on a member overrides it.</summary>
    public bool UseStringEnumConverter { get; set; }
}
