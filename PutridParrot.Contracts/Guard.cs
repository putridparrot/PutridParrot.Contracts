using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace PutridParrot.Contracts;

/// <summary>
/// Checks arguments. Each method returns the value when it is valid, and otherwise throws an
/// <see cref="ArgumentException"/>, or a type derived from it, that names the argument.
/// </summary>
public static class Guard
{
    /// <summary>Requires a value that is not null.</summary>
    /// <exception cref="ArgumentNullException">The value is null.</exception>
    public static T NotNull<T>(
        [NotNull] T? value, [CallerArgumentExpression(nameof(value))] string? name = null)
        where T : class
    {
        if (value is null)
            ThrowHelper.ArgumentNull(name);
        return value;
    }

    /// <summary>Requires a value that is not null.</summary>
    /// <exception cref="ArgumentNullException">The value is null.</exception>
    public static T NotNull<T>(
        [NotNull] T? value, [CallerArgumentExpression(nameof(value))] string? name = null)
        where T : struct
    {
        if (value is null)
            ThrowHelper.ArgumentNull(name);
        return value.Value;
    }

    /// <summary>Requires a string that is not null or empty.</summary>
    /// <exception cref="ArgumentNullException">The string is null.</exception>
    /// <exception cref="ArgumentException">The string is empty.</exception>
    public static string NotNullOrEmpty(
        [NotNull] string? value, [CallerArgumentExpression(nameof(value))] string? name = null)
    {
        if (value is null)
            ThrowHelper.ArgumentNull(name);
        if (value.Length == 0)
            ThrowHelper.Argument("Value must not be empty.", name);
        return value;
    }

    /// <summary>Requires a string that is not null, empty or white space.</summary>
    /// <exception cref="ArgumentNullException">The string is null.</exception>
    /// <exception cref="ArgumentException">The string is empty or white space.</exception>
    public static string NotNullOrWhiteSpace(
        [NotNull] string? value, [CallerArgumentExpression(nameof(value))] string? name = null)
    {
        if (value is null)
            ThrowHelper.ArgumentNull(name);
        if (!ContractConditions.IsNotNullOrWhiteSpace(value))
            ThrowHelper.Argument("Value must not be empty or white space.", name);
        return value;
    }

    /// <summary>
    /// Requires a sequence that is not null or empty. A sequence that does not know its size is
    /// enumerated as far as its first item.
    /// </summary>
    /// <exception cref="ArgumentNullException">The sequence is null.</exception>
    /// <exception cref="ArgumentException">The sequence is empty.</exception>
    public static T NotEmpty<T>(
        [NotNull] T? value, [CallerArgumentExpression(nameof(value))] string? name = null)
        where T : IEnumerable
    {
        if (value is null)
            ThrowHelper.ArgumentNull(name);
        if (!ContractConditions.IsNotEmpty(value))
            ThrowHelper.Argument("Value must not be empty.", name);
        return value;
    }

    /// <summary>Requires a GUID that is not <see cref="Guid.Empty"/>.</summary>
    /// <exception cref="ArgumentException">The GUID is empty.</exception>
    public static Guid NotEmpty(Guid value, [CallerArgumentExpression(nameof(value))] string? name = null)
    {
        if (!ContractConditions.IsNotEmpty(value))
            ThrowHelper.Argument("Value must not be empty.", name);
        return value;
    }

    /// <summary>Requires a number greater than zero. NaN is rejected.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The number is not greater than zero.</exception>
    public static T Positive<T>(T value, [CallerArgumentExpression(nameof(value))] string? name = null)
        where T : INumber<T>
    {
        if (!ContractConditions.IsPositive(value))
            ThrowHelper.OutOfRange(value, "Value must be positive.", name);
        return value;
    }

    /// <summary>Requires a number that is zero or greater. NaN is rejected.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The number is negative or NaN.</exception>
    public static T NonNegative<T>(T value, [CallerArgumentExpression(nameof(value))] string? name = null)
        where T : INumber<T>
    {
        if (!ContractConditions.IsNonNegative(value))
            ThrowHelper.OutOfRange(value, "Value must not be negative.", name);
        return value;
    }

    /// <summary>Requires a number that is not zero. NaN is rejected.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The number is zero or NaN.</exception>
    public static T NotZero<T>(T value, [CallerArgumentExpression(nameof(value))] string? name = null)
        where T : INumberBase<T>
    {
        if (!ContractConditions.IsNotZero(value))
            ThrowHelper.OutOfRange(value, "Value must be a number other than zero.", name);
        return value;
    }

    /// <summary>Requires a number that is neither infinite nor NaN.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The number is infinite or NaN.</exception>
    public static T Finite<T>(T value, [CallerArgumentExpression(nameof(value))] string? name = null)
        where T : INumberBase<T>
    {
        if (!ContractConditions.IsFinite(value))
            ThrowHelper.OutOfRange(value, "Value must be a finite number.", name);
        return value;
    }

    /// <summary>Requires a value, such as a number or date, no lower than <paramref name="minimum"/>.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is too low.</exception>
    public static T AtLeast<T>(T value, T minimum, [CallerArgumentExpression(nameof(value))] string? name = null)
        where T : struct, IComparable<T>
    {
        if (!ContractConditions.IsAtLeast(value, minimum))
            ThrowHelper.NotAtLeast(value, minimum, name);
        return value;
    }

    /// <summary>Requires a value, such as a number or date, no higher than <paramref name="maximum"/>.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is too high.</exception>
    public static T AtMost<T>(T value, T maximum, [CallerArgumentExpression(nameof(value))] string? name = null)
        where T : struct, IComparable<T>
    {
        if (!ContractConditions.IsAtMost(value, maximum))
            ThrowHelper.NotAtMost(value, maximum, name);
        return value;
    }

    /// <summary>Requires a value, such as a number or date, between two bounds, both included.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is outside the bounds.</exception>
    public static T InRange<T>(
        T value, T minimum, T maximum, [CallerArgumentExpression(nameof(value))] string? name = null)
        where T : struct, IComparable<T>
    {
        if (!ContractConditions.IsInRange(value, minimum, maximum))
            ThrowHelper.NotInRange(value, minimum, maximum, name);
        return value;
    }

    /// <summary>Requires two values in order; they may be equal.</summary>
    /// <exception cref="ArgumentException"><paramref name="low"/> is greater than <paramref name="high"/>.</exception>
    public static (T Low, T High) Ordered<T>(
        T low,
        T high,
        [CallerArgumentExpression(nameof(low))] string? lowName = null,
        [CallerArgumentExpression(nameof(high))] string? highName = null)
        where T : struct, IComparable<T>
    {
        if (!ContractConditions.IsInOrder(low, high))
            ThrowHelper.NotOrdered(low, high, lowName, highName);
        return (low, high);
    }

    /// <summary>Requires a string that is not null and has at most <paramref name="maximum"/> characters.</summary>
    /// <exception cref="ArgumentNullException">The string is null.</exception>
    /// <exception cref="ArgumentException">The string is too long.</exception>
    public static string MaxLength(
        [NotNull] string? value, int maximum, [CallerArgumentExpression(nameof(value))] string? name = null)
    {
        if (value is null)
            ThrowHelper.ArgumentNull(name);
        if (!ContractConditions.IsMaxLength(value, maximum))
            ThrowHelper.TooLong(value.Length, maximum, name);
        return value;
    }

    /// <summary>
    /// Requires a named member of an enum. A combination of flags is rejected unless it has its own name.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The value has no name in the enum.</exception>
    public static T Defined<T>(T value, [CallerArgumentExpression(nameof(value))] string? name = null)
        where T : struct, Enum
    {
        if (!ContractConditions.IsDefined(value))
            ThrowHelper.NotDefined(value, name);
        return value;
    }
}
