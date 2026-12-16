using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace PutridParrot.Contracts;

/// <summary>
/// Checks preconditions, postconditions and invariants. Checks run in every build configuration, and
/// failures report the source text of the condition.
/// </summary>
public static class Contract
{
    /// <summary>Checks a precondition: something the caller must make true.</summary>
    /// <exception cref="ArgumentException">The condition is false.</exception>
    public static void Requires(
        [DoesNotReturnIf(false)] bool condition,
        string? message = null,
        [CallerArgumentExpression(nameof(condition))] string? expression = null)
    {
        if (!condition)
            ThrowHelper.Requires(message, expression);
    }

    /// <summary>Checks a precondition. The message is only built if the condition is false.</summary>
    /// <exception cref="ArgumentException">The condition is false.</exception>
    public static void Requires(
        [DoesNotReturnIf(false)] bool condition,
        [InterpolatedStringHandlerArgument(nameof(condition))] ref ContractMessageHandler message,
        [CallerArgumentExpression(nameof(condition))] string? expression = null)
    {
        if (!condition)
            ThrowHelper.Requires(message.GetMessage(), expression);
    }

    /// <summary>Checks a postcondition: something the method promises when it returns.</summary>
    /// <exception cref="ContractException">The condition is false.</exception>
    public static void Ensures(
        [DoesNotReturnIf(false)] bool condition,
        string? message = null,
        [CallerArgumentExpression(nameof(condition))] string? expression = null)
    {
        if (!condition)
            ThrowHelper.Contract(ContractKind.Postcondition, message, expression);
    }

    /// <summary>Checks a postcondition. The message is only built if the condition is false.</summary>
    /// <exception cref="ContractException">The condition is false.</exception>
    public static void Ensures(
        [DoesNotReturnIf(false)] bool condition,
        [InterpolatedStringHandlerArgument(nameof(condition))] ref ContractMessageHandler message,
        [CallerArgumentExpression(nameof(condition))] string? expression = null)
    {
        if (!condition)
            ThrowHelper.Contract(ContractKind.Postcondition, message.GetMessage(), expression);
    }

    /// <summary>Checks a method's result and returns it, so it can be used in a return statement.</summary>
    /// <exception cref="ContractException">The predicate returns false.</exception>
    public static T Ensures<T>(
        T result,
        Func<T, bool> predicate,
        string? message = null,
        [CallerArgumentExpression(nameof(predicate))] string? expression = null)
    {
        if (!predicate(result))
            ThrowHelper.EnsuresResult(result, message, expression);
        return result;
    }

    /// <summary>Checks an invariant: something that must always be true of an object.</summary>
    /// <exception cref="ContractException">The condition is false.</exception>
    public static void Invariant(
        [DoesNotReturnIf(false)] bool condition,
        string? message = null,
        [CallerArgumentExpression(nameof(condition))] string? expression = null)
    {
        if (!condition)
            ThrowHelper.Contract(ContractKind.Invariant, message, expression);
    }

    /// <summary>Checks an invariant. The message is only built if the condition is false.</summary>
    /// <exception cref="ContractException">The condition is false.</exception>
    public static void Invariant(
        [DoesNotReturnIf(false)] bool condition,
        [InterpolatedStringHandlerArgument(nameof(condition))] ref ContractMessageHandler message,
        [CallerArgumentExpression(nameof(condition))] string? expression = null)
    {
        if (!condition)
            ThrowHelper.Contract(ContractKind.Invariant, message.GetMessage(), expression);
    }

    /// <summary>Marks code that should never run.</summary>
    /// <exception cref="ContractException">Always thrown.</exception>
    [DoesNotReturn]
    public static void Unreachable(string? message = null) =>
        ThrowHelper.Contract(ContractKind.Unreachable, message, null);

    /// <summary>Marks an expression, such as a switch arm, that should never be evaluated.</summary>
    /// <exception cref="ContractException">Always thrown.</exception>
    [DoesNotReturn]
    public static T Unreachable<T>(string? message = null)
    {
        ThrowHelper.Contract(ContractKind.Unreachable, message, null);
        return default;
    }
}
