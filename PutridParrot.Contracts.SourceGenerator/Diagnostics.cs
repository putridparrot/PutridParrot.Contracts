using Microsoft.CodeAnalysis;

namespace PutridParrot.Contracts.SourceGenerator;

internal static class Diagnostics
{
    private const string Category = "PutridParrot.Contracts";

    public static readonly DiagnosticDescriptor NotPartial = new(
        "PPC001",
        "Contracts need a partial declaration",
        "{0}",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor MissingCore = new(
        "PPC002",
        "Core method or constructor is missing",
        "{0}",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor NotApplicable = new(
        "PPC003",
        "Contract attribute cannot be used here",
        "[{0}] cannot be used on '{1}': {2}",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor InvalidRange = new(
        "PPC004",
        "Contract bounds are not valid",
        "The [{0}] bounds on '{1}' are out of order, or not valid for type '{2}'",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor NotCheckedAfterAsync = new(
        "PPC005",
        "Invariants are not checked after an async method of a struct",
        "'{0}' is an asynchronous method of a struct, so invariants are not checked when it completes; check them in '{1}' instead",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor InvalidCondition = new(
        "PPC006",
        "Method for a custom condition is not valid",
        "[Satisfies] on '{0}' needs an accessible, static, non-generic method '{1}' that takes one parameter of type '{2}' and returns bool",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);
}
