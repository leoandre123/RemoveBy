using System;
using System.Diagnostics;

namespace RemoveBy;

/// <summary>
/// Marks code that should be removed by <see cref="Date"/>. The RemoveBy analyzer warns (RB0001) from that date on.
/// </summary>
/// <remarks>
/// <c>[Conditional]</c> on a symbol nobody defines, so the compiler drops every usage: nothing of it reaches the
/// compiled assembly, and the assembly does not reference this library.
/// </remarks>
[AttributeUsage(
    AttributeTargets.Class
    | AttributeTargets.Struct
    | AttributeTargets.Method
    | AttributeTargets.Property
    | AttributeTargets.Field
    | AttributeTargets.Constructor
    | AttributeTargets.Interface
    | AttributeTargets.Enum
    | AttributeTargets.Delegate,
    AllowMultiple = false,
    Inherited = false)]
[Conditional("REMOVEBY_ATTRIBUTE_KEEP")]
public sealed class RemoveByAttribute : Attribute
{
    /// <param name="date">The removal date as ISO <c>yyyy-MM-dd</c>, for example <c>"2027-03-31"</c>.</param>
    /// <param name="message">Why the code exists and why it can go, shown in the warning.</param>
    public RemoveByAttribute(string date, string message)
    {
        Date = date;
        Message = message;
    }

    /// <summary>The removal date as ISO <c>yyyy-MM-dd</c>.</summary>
    public string Date { get; }

    /// <summary>Why the code exists and why it can go.</summary>
    public string Message { get; }
}
