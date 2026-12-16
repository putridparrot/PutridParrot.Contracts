using System.Collections;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace PutridParrot.Contracts.SourceGenerator;

// The models hold no symbols or syntax, and compare by value, so that unrelated edits reuse earlier output.

/// <summary>The type that generated members belong to.</summary>
/// <param name="Declarations">Partial declarations, outermost first, such as "partial class Account".</param>
/// <param name="CanBeInherited">Whether derived classes may need to call CheckInvariants.</param>
/// <param name="BaseHasInvariants">Whether a base class has a CheckInvariants method to call.</param>
internal sealed record TypeModel(
    string HintName,
    string? Namespace,
    EquatableArray<string> Declarations,
    bool CanBeInherited,
    bool BaseHasInvariants);

/// <summary>A member to generate.</summary>
/// <param name="Header">The declaration, without its body.</param>
/// <param name="Preconditions">Statements that check arguments or a new value.</param>
internal abstract record MemberModel(
    TypeModel Type, string Header, EquatableArray<string> Preconditions, bool ChecksInvariants);

/// <summary>A method to generate.</summary>
/// <param name="CoreCall">The call to the Core method, or null if it is missing.</param>
/// <param name="TaskType">The return type, if it is a task that must complete before the checks.</param>
/// <param name="HasResult">Whether the method, or the task it returns, has a result.</param>
internal sealed record MethodModel(
    TypeModel Type,
    string Header,
    EquatableArray<string> Constraints,
    EquatableArray<string> Preconditions,
    string? CoreCall,
    string? TaskType,
    bool HasResult,
    string RefReturn,
    EquatableArray<string> Postconditions,
    bool ChecksInvariants) : MemberModel(Type, Header, Preconditions, ChecksInvariants);

/// <summary>A property to generate.</summary>
/// <param name="Getter">The get accessor with any modifiers, or null if there is none.</param>
/// <param name="Setter">The set or init accessor with any modifiers.</param>
internal sealed record PropertyModel(
    TypeModel Type,
    string Header,
    string? Getter,
    string Setter,
    EquatableArray<string> Preconditions,
    bool ChecksInvariants) : MemberModel(Type, Header, Preconditions, ChecksInvariants);

/// <summary>A constructor to generate.</summary>
/// <param name="CoreArguments">Arguments for the core constructor, or null if it is missing.</param>
/// <param name="CheckParameters">Declarations of the parameters that have preconditions.</param>
/// <param name="CheckArguments">Names of the parameters that have preconditions.</param>
internal sealed record ConstructorModel(
    TypeModel Type,
    string Header,
    EquatableArray<string>? CoreArguments,
    string CheckParameters,
    string CheckArguments,
    EquatableArray<string> Preconditions,
    bool ChecksInvariants) : MemberModel(Type, Header, Preconditions, ChecksInvariants);

/// <summary>An invariant to check.</summary>
internal sealed record InvariantModel(TypeModel Type, string Expression, string? Message, bool IsReadOnly);

/// <summary>Everything to generate for one type.</summary>
internal sealed record TypeContracts(
    TypeModel Type, EquatableArray<MemberModel> Members, EquatableArray<InvariantModel> Invariants);

/// <summary>A model, if one could be made, and any problems found.</summary>
internal sealed record Result<T>(T? Model, EquatableArray<DiagnosticInfo> Diagnostics) where T : class;

/// <summary>A diagnostic without its syntax tree, which would keep the old compilation alive.</summary>
internal sealed record DiagnosticInfo(
    DiagnosticDescriptor Descriptor, string FilePath, TextSpan Span, EquatableArray<string> Arguments)
{
    public static DiagnosticInfo Create(DiagnosticDescriptor descriptor, Location location, params string[] arguments) =>
        new(descriptor, location.SourceTree?.FilePath ?? "", location.SourceSpan, new(arguments));

    /// <summary>
    /// Uses a location in the current syntax tree where possible, so that #pragma and .editorconfig apply.
    /// </summary>
    public Diagnostic ToDiagnostic(Compilation compilation)
    {
        var tree = compilation.SyntaxTrees.FirstOrDefault(t => t.FilePath == FilePath && Span.End <= t.Length);
        var location = tree is null ? Location.None : Location.Create(tree, Span);
        return Diagnostic.Create(Descriptor, location, Arguments.ToArray<object>());
    }
}

/// <summary>An array that compares by its items.</summary>
internal readonly struct EquatableArray<T>(IEnumerable<T> items) : IEquatable<EquatableArray<T>>, IEnumerable<T>
    where T : IEquatable<T>
{
    private readonly T[]? _items = items.ToArray();

    private T[] Items => _items ?? [];

    public int Count => Items.Length;

    public bool Equals(EquatableArray<T> other) => Items.SequenceEqual(other.Items);

    public override bool Equals(object? obj) => obj is EquatableArray<T> other && Equals(other);

    public override int GetHashCode() => Items.Aggregate(17, (hash, item) => unchecked(hash * 31 + item.GetHashCode()));

    public IEnumerator<T> GetEnumerator() => ((IEnumerable<T>)Items).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
