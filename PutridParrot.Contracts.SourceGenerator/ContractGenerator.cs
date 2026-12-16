using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace PutridParrot.Contracts.SourceGenerator;

/// <summary>
/// Implements partial members marked with [GenerateContract], and adds CheckInvariants to types that
/// have members marked with [Invariant].
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class ContractGenerator : IIncrementalGenerator
{
    /// <summary>The name of the step that produces one model for each type, used to test caching.</summary>
    internal const string TypesStep = "ContractTypes";

    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var members = context.SyntaxProvider.ForAttributeWithMetadataName(
            Conditions.Namespace + ".GenerateContractAttribute",
            static (node, _) => node is MethodDeclarationSyntax or ConstructorDeclarationSyntax or BasePropertyDeclarationSyntax,
            Parser.ParseMember);

        var invariants = context.SyntaxProvider.ForAttributeWithMetadataName(
            Conditions.Namespace + ".InvariantAttribute",
            static (node, _) => node is MethodDeclarationSyntax or PropertyDeclarationSyntax,
            Parser.ParseInvariant);

        var types = members.SelectMany(static (r, _) => ToArray(r.Model)).Collect()
            .Combine(invariants.SelectMany(static (r, _) => ToArray(r.Model)).Collect())
            .SelectMany(static (models, _) => GroupByType(models.Left, models.Right))
            .WithTrackingName(TypesStep);

        context.RegisterSourceOutput(types, static (output, type) =>
            output.AddSource(type.Type.HintName, SourceText.From(Emitter.Emit(type), Encoding.UTF8)));

        ReportDiagnostics(context, members.SelectMany(static (r, _) => r.Diagnostics));
        ReportDiagnostics(context, invariants.SelectMany(static (r, _) => r.Diagnostics));
    }

    private static ImmutableArray<T> ToArray<T>(T? model) where T : class =>
        model is null ? ImmutableArray<T>.Empty : ImmutableArray.Create(model);

    private static IEnumerable<TypeContracts> GroupByType(
        ImmutableArray<MemberModel> members, ImmutableArray<InvariantModel> invariants)
    {
        var membersByType = members.ToLookup(m => m.Type);
        var invariantsByType = invariants.ToLookup(i => i.Type);
        return members.Select(m => m.Type)
            .Concat(invariants.Select(i => i.Type))
            .Distinct()
            .Select(type => new TypeContracts(type, new(membersByType[type]), new(invariantsByType[type])));
    }

    private static void ReportDiagnostics(
        IncrementalGeneratorInitializationContext context, IncrementalValuesProvider<DiagnosticInfo> diagnostics) =>
        context.RegisterSourceOutput(
            diagnostics.Combine(context.CompilationProvider),
            static (output, item) => output.ReportDiagnostic(item.Left.ToDiagnostic(item.Right)));
}
