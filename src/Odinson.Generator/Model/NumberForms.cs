using System;

namespace Odinson.Generator.Model;

// How a number may stand in JSON. The values are those of System.Text.Json's JsonNumberHandling.
[Flags]
internal enum NumberForms
{
    Plain = 0,
    ReadFromString = 1,
    WriteAsString = 2,

    // NaN and the infinities in strings.
    Named = 4,
}
