namespace Odinson.Reading;

// Where a value stands in a longer document that is read value by value, for the error messages.
internal readonly record struct JsonOrigin(long Line, long Column, long? Index);
