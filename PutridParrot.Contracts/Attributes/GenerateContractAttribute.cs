namespace PutridParrot.Contracts;

/// <summary>
/// Generates the body of a partial method, property or constructor, which checks the contract
/// attributes on it and the type's invariants.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item><description>
/// A method calls one that you write with the same signature and the name suffix <c>Core</c>. If it
/// returns a task, the result and invariants are checked when the task completes.
/// </description></item>
/// <item><description>A property checks each new value before storing it.</description></item>
/// <item><description>
/// A constructor checks its arguments, then calls one that you write with the same parameters followed
/// by a <see cref="ContractCore"/>.
/// </description></item>
/// </list>
/// </remarks>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Property | AttributeTargets.Constructor, Inherited = false)]
public sealed class GenerateContractAttribute : Attribute;

/// <summary>
/// Marks a parameterless instance method or property, returning bool, that must always be true. The
/// generator adds a <c>CheckInvariants</c> method that checks every invariant of the type and its base
/// classes. It is protected in a class that can be inherited, and otherwise private.
/// </summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Property, Inherited = false)]
public sealed class InvariantAttribute : Attribute
{
    /// <summary>Marks an invariant.</summary>
    public InvariantAttribute()
    {
    }

    /// <summary>Marks an invariant, with a message to report if it fails.</summary>
    public InvariantAttribute(string message) => Message = message;

    /// <summary>The message to report if the invariant fails.</summary>
    public string? Message { get; }
}
