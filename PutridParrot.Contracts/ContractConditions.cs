using System.Collections;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;

namespace PutridParrot.Contracts;

/// <summary>
/// The conditions behind <see cref="Guard"/> and the contract attributes. Generated code uses this
/// type; prefer <see cref="Guard"/> and <see cref="Contract"/> in your own code.
/// </summary>
/// <remarks>NaN never satisfies a numeric condition.</remarks>
[EditorBrowsable(EditorBrowsableState.Never)]
public static class ContractConditions
{
    /// <summary>The value is not null.</summary>
    public static bool IsNotNull<T>([NotNullWhen(true)] T value) => value is not null;

    /// <summary>The string is not null or empty.</summary>
    public static bool IsNotNullOrEmpty([NotNullWhen(true)] string? value) => !string.IsNullOrEmpty(value);

    /// <summary>The string is not null, empty or white space.</summary>
    public static bool IsNotNullOrWhiteSpace([NotNullWhen(true)] string? value) => !string.IsNullOrWhiteSpace(value);

    /// <summary>The GUID is not all zeros.</summary>
    public static bool IsNotEmpty(Guid value) => value != Guid.Empty;

    /// <summary>The sequence is not null and has at least one item.</summary>
    public static bool IsNotEmpty<T>([NotNullWhen(true)] T? value) where T : IEnumerable
    {
        switch (value)
        {
            case null:
                return false;
            case string text:
                return text.Length > 0;
            case ICollection collection:
                return collection.Count > 0;
        }

        var enumerator = value.GetEnumerator();
        try
        {
            return enumerator.MoveNext();
        }
        finally
        {
            (enumerator as IDisposable)?.Dispose();
        }
    }

    /// <summary>The number is greater than zero.</summary>
    public static bool IsPositive<T>(T value) where T : INumber<T> => value > T.Zero;

    /// <summary>The number is zero or greater.</summary>
    public static bool IsNonNegative<T>(T value) where T : INumber<T> => value >= T.Zero;

    /// <summary>The number is neither zero nor NaN.</summary>
    public static bool IsNotZero<T>(T value) where T : INumberBase<T> => !T.IsZero(value) && !T.IsNaN(value);

    /// <summary>The number is neither infinite nor NaN.</summary>
    public static bool IsFinite<T>(T value) where T : INumberBase<T> => T.IsFinite(value);

    /// <summary>The value is between two bounds, both included.</summary>
    public static bool IsInRange<T>(T value, T minimum, T maximum) where T : struct, IComparable<T> =>
        IsInOrder(minimum, value) && IsInOrder(value, maximum);

    /// <summary>The value is no lower than a bound.</summary>
    public static bool IsAtLeast<T>(T value, T minimum) where T : struct, IComparable<T> => IsInOrder(minimum, value);

    /// <summary>The value is no higher than a bound.</summary>
    public static bool IsAtMost<T>(T value, T maximum) where T : struct, IComparable<T> => IsInOrder(value, maximum);

    /// <summary>The string is not null and has at most the given number of characters.</summary>
    public static bool IsMaxLength([NotNullWhen(true)] string? value, int maximum) =>
        value is not null && value.Length <= maximum;

    /// <summary>Throws if an argument does not satisfy a custom condition.</summary>
    /// <exception cref="ArgumentException">The condition is false.</exception>
    public static void CheckArgument([DoesNotReturnIf(false)] bool condition, string message, string name)
    {
        if (!condition)
            ThrowHelper.Argument(message, name);
    }

    /// <summary>The first value is not greater than the second, and neither is NaN.</summary>
    public static bool IsInOrder<T>(T low, T high) where T : struct, IComparable<T> =>
        !IsNaN(low) && !IsNaN(high) && low.CompareTo(high) <= 0;

    /// <summary>The value is a named member of its enum.</summary>
    public static bool IsDefined<T>(T value) where T : struct, Enum => Enum.IsDefined(value);

    // CompareTo sorts NaN below every other number, so ranges have to exclude it.
    // The JIT removes these type checks for other value types.
    private static bool IsNaN<T>(T value) where T : struct => value switch
    {
        double number => double.IsNaN(number),
        float number => float.IsNaN(number),
        Half number => Half.IsNaN(number),
        _ => false
    };
}
