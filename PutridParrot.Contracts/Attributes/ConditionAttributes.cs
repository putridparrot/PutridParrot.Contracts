namespace PutridParrot.Contracts;

/// <summary>
/// Base class for conditions on a property, or the parameters and return value of a member, marked with
/// <see cref="GenerateContractAttribute"/>. They have no effect on other members.
/// </summary>
[AttributeUsage(AttributeTargets.Parameter | AttributeTargets.ReturnValue | AttributeTargets.Property)]
public abstract class ContractConditionAttribute : Attribute
{
    private protected ContractConditionAttribute()
    {
    }
}

/// <summary>The value must not be null.</summary>
public sealed class NonNullAttribute : ContractConditionAttribute;

/// <summary>The string must not be null or empty.</summary>
public sealed class NotNullOrEmptyAttribute : ContractConditionAttribute;

/// <summary>The string must not be null, empty or white space.</summary>
public sealed class NotNullOrWhiteSpaceAttribute : ContractConditionAttribute;

/// <summary>The sequence must not be null or empty, or the GUID must not be all zeros.</summary>
public sealed class NotEmptyAttribute : ContractConditionAttribute;

/// <summary>The number must be greater than zero. A null <see cref="Nullable{T}"/> is accepted.</summary>
public sealed class PositiveAttribute : ContractConditionAttribute;

/// <summary>The number must be zero or greater. A null <see cref="Nullable{T}"/> is accepted.</summary>
public sealed class NonNegativeAttribute : ContractConditionAttribute;

/// <summary>The number must not be infinite or NaN. A null <see cref="Nullable{T}"/> is accepted.</summary>
public sealed class FiniteAttribute : ContractConditionAttribute;

/// <summary>The value must be a named member of its enum. A null <see cref="Nullable{T}"/> is accepted.</summary>
public sealed class DefinedAttribute : ContractConditionAttribute;

/// <summary>
/// The number must be between two bounds, both included. A null <see cref="Nullable{T}"/> is accepted.
/// </summary>
public sealed class InRangeAttribute : ContractConditionAttribute
{
    /// <summary>Sets whole-number bounds.</summary>
    public InRangeAttribute(long minimum, long maximum)
    {
        Minimum = minimum;
        Maximum = maximum;
    }

    /// <summary>Sets fractional bounds.</summary>
    public InRangeAttribute(double minimum, double maximum)
    {
        Minimum = minimum;
        Maximum = maximum;
    }

    /// <summary>The lowest valid value.</summary>
    public object Minimum { get; }

    /// <summary>The highest valid value.</summary>
    public object Maximum { get; }
}

/// <summary>The number must not be zero or NaN. A null <see cref="Nullable{T}"/> is accepted.</summary>
public sealed class NotZeroAttribute : ContractConditionAttribute;

/// <summary>The number must be no lower than a bound. A null <see cref="Nullable{T}"/> is accepted.</summary>
public sealed class AtLeastAttribute : ContractConditionAttribute
{
    /// <summary>Sets a whole-number bound.</summary>
    public AtLeastAttribute(long minimum) => Minimum = minimum;

    /// <summary>Sets a fractional bound.</summary>
    public AtLeastAttribute(double minimum) => Minimum = minimum;

    /// <summary>The lowest valid value.</summary>
    public object Minimum { get; }
}

/// <summary>The number must be no higher than a bound. A null <see cref="Nullable{T}"/> is accepted.</summary>
public sealed class AtMostAttribute : ContractConditionAttribute
{
    /// <summary>Sets a whole-number bound.</summary>
    public AtMostAttribute(long maximum) => Maximum = maximum;

    /// <summary>Sets a fractional bound.</summary>
    public AtMostAttribute(double maximum) => Maximum = maximum;

    /// <summary>The highest valid value.</summary>
    public object Maximum { get; }
}

/// <summary>The string must not be null, and must have at most the given number of characters.</summary>
public sealed class MaxLengthAttribute(int maximum) : ContractConditionAttribute
{
    /// <summary>The greatest valid length.</summary>
    public int Maximum { get; } = maximum;
}

/// <summary>
/// The value must satisfy a method of your own: a static method that takes the value and returns bool.
/// If the value can be null but the method's parameter can't, null is accepted without calling it.
/// </summary>
[AttributeUsage(AttributeTargets.Parameter | AttributeTargets.ReturnValue | AttributeTargets.Property, AllowMultiple = true)]
public sealed class SatisfiesAttribute : ContractConditionAttribute
{
    /// <summary>Uses a method of the type that contains the member.</summary>
    public SatisfiesAttribute(string method) => Method = method;

    /// <summary>Uses a method of another type.</summary>
    public SatisfiesAttribute(Type type, string method)
    {
        Type = type;
        Method = method;
    }

    /// <summary>The type that has the method, or null for the type that contains the member.</summary>
    public Type? Type { get; }

    /// <summary>The name of the method.</summary>
    public string Method { get; }

    /// <summary>The message to report if the condition fails.</summary>
    public string? Message { get; set; }
}
