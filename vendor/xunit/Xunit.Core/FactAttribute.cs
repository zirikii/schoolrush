using System;

namespace Xunit;

/// <summary>
/// Marks a method as an xUnit fact. Compatible with the public xUnit attribute shape.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
public sealed class FactAttribute : Attribute
{
    public string? DisplayName { get; set; }
    public string? Skip { get; set; }
}
