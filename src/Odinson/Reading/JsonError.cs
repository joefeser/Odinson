namespace Odinson;

/// <summary>Why reading JSON stopped. Later versions may add values, so a switch needs a default case.</summary>
public enum JsonError
{
    /// <summary>There was no error.</summary>
    None = 0,

    /// <summary>The JSON ends too early.</summary>
    UnexpectedEnd = 1,

    /// <summary>The JSON has something else here than the type expects.</summary>
    UnexpectedByte = 2,

    /// <summary>There is more data after the JSON value.</summary>
    DataAfterValue = 3,

    /// <summary>The JSON is nested more than 64 levels deep.</summary>
    TooDeep = 4,

    /// <summary>A string contains a control character that is not escaped.</summary>
    ControlCharacterInString = 5,

    /// <summary>A string contains an invalid escape.</summary>
    InvalidEscape = 6,

    /// <summary>A string contains invalid UTF-8 or half of a surrogate pair.</summary>
    InvalidText = 7,

    /// <summary>This is not a number of the expected kind.</summary>
    InvalidNumber = 8,

    /// <summary>The number does not fit the type.</summary>
    NumberOutOfRange = 9,

    /// <summary>The string does not have the form that the type needs.</summary>
    InvalidValue = 10,

    /// <summary>The type has no member of this name.</summary>
    UnknownMember = 11,

    /// <summary>The object lacks required members.</summary>
    MissingMember = 12,

    /// <summary>The object does not say which derived type it is, says it twice, or says one that is not listed.</summary>
    InvalidDerivedType = 13,

    /// <summary>A converter can't use the value, or read too much or not enough. The place is the value, or behind
    /// it if the exception came from other JSON that the converter read.</summary>
    ConverterFailed = 14,
}
