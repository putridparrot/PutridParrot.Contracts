using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace PutridParrot.Contracts;

/// <summary>Keeps throwing code out of the checks, so that the checks are small enough to inline.</summary>
internal static class ThrowHelper
{
    [DoesNotReturn]
    public static void ArgumentNull(string? name) => throw new ArgumentNullException(name);

    [DoesNotReturn]
    public static void Argument(string message, string? name) => throw new ArgumentException(message, name);

    [DoesNotReturn]
    public static void OutOfRange<T>(T value, string message, string? name) =>
        throw new ArgumentOutOfRangeException(name, value, message);

    [DoesNotReturn]
    public static void NotAtLeast<T>(T value, T minimum, string? name) =>
        OutOfRange(value, Invariant($"Value must be at least {minimum}."), name);

    [DoesNotReturn]
    public static void NotAtMost<T>(T value, T maximum, string? name) =>
        OutOfRange(value, Invariant($"Value must be at most {maximum}."), name);

    [DoesNotReturn]
    public static void NotInRange<T>(T value, T minimum, T maximum, string? name) =>
        OutOfRange(value, Invariant($"Value must be between {minimum} and {maximum}."), name);

    [DoesNotReturn]
    public static void NotOrdered<T>(T low, T high, string? lowName, string? highName) =>
        Argument(Invariant($"{lowName} must not be greater than {highName}, but {lowName} = {low} and {highName} = {high}."), lowName);

    [DoesNotReturn]
    public static void TooLong(int length, int maximum, string? name) =>
        Argument(Invariant($"Value must have a length of at most {maximum}, but has {length}."), name);

    [DoesNotReturn]
    public static void NotDefined<T>(T value, string? name) where T : struct, Enum =>
        OutOfRange(value, $"Value is not defined by {typeof(T).Name}.", name);

    [DoesNotReturn]
    public static void Requires(string? message, string? condition) =>
        throw new ArgumentException(Describe("Precondition failed", message, condition));

    [DoesNotReturn]
    public static void Contract(ContractKind kind, string? message, string? condition)
    {
        var summary = kind switch
        {
            ContractKind.Postcondition => "Postcondition failed",
            ContractKind.Invariant => "Invariant failed",
            _ => "Unreachable code was reached"
        };
        throw new ContractException(kind, condition, Describe(summary, message, condition));
    }

    [DoesNotReturn]
    public static void EnsuresResult<T>(T result, string? message, string? condition) =>
        Contract(
            ContractKind.Postcondition,
            message ?? Invariant($"the result was {(result is null ? "null" : result)}"),
            condition);

    private static string Describe(string summary, string? message, string? condition) =>
        (condition, message) switch
        {
            (null, null) => $"{summary}.",
            (null, _) => $"{summary}: {message}",
            (_, null) => $"{summary}: {condition}",
            _ => $"{summary}: {condition} ({message})"
        };

    private static string Invariant(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
}
