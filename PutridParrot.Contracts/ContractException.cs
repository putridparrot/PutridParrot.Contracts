namespace PutridParrot.Contracts;

/// <summary>The kind of contract that failed.</summary>
public enum ContractKind
{
    /// <summary>A condition that a method promises when it returns.</summary>
    Postcondition,

    /// <summary>A condition that must always hold for an object.</summary>
    Invariant,

    /// <summary>Code that should never run.</summary>
    Unreachable
}

/// <summary>
/// Thrown when a postcondition or invariant fails, or unreachable code runs. It indicates a bug in
/// the code that made the promise, not in its caller, so it is not normally caught.
/// </summary>
public sealed class ContractException : Exception
{
    /// <summary>Creates the exception.</summary>
    /// <param name="kind">The kind of contract that failed.</param>
    /// <param name="condition">The source text of the failed condition, if known.</param>
    /// <param name="message">The exception message.</param>
    public ContractException(ContractKind kind, string? condition, string message)
        : base(message)
    {
        Kind = kind;
        Condition = condition;
    }

    /// <summary>The kind of contract that failed.</summary>
    public ContractKind Kind { get; }

    /// <summary>The source text of the failed condition, if known.</summary>
    public string? Condition { get; }
}
