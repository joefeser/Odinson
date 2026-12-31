namespace Odinson.Reading;

// Why reading stopped. The reader keeps the first one.
internal enum JsonError
{
    None,
    UnexpectedEnd,
    UnexpectedByte,
    DataAfterValue,
    TooDeep,
    ControlCharacterInString,
    InvalidEscape,
    InvalidText,
    InvalidNumber,
    NumberOutOfRange,
    InvalidValue,
    UnknownMember,
    MissingMembers,
    UnlistedKind,
    MissingKind,
    SecondKind,
    ConverterReadWrong,
    ConverterFailed,
}
