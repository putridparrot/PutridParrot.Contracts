using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace PutridParrot.Contracts.SourceGenerator;

/// <summary>Reads marked members into models.</summary>
internal static class Parser
{
    public const string ResultVariable = "__result";

    private const string InvariantAttribute = Conditions.Namespace + ".InvariantAttribute";
    private const string CoreMarker = Conditions.Namespace + ".ContractCore";

    private static readonly SymbolDisplayFormat TypeFormat =
        SymbolDisplayFormat.FullyQualifiedFormat.AddMiscellaneousOptions(
            SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

    private static readonly SymbolDisplayFormat DeclarationFormat = new(
        genericsOptions: SymbolDisplayGenericsOptions.IncludeTypeParameters,
        miscellaneousOptions: SymbolDisplayMiscellaneousOptions.EscapeKeywordIdentifiers);

    public static Result<MemberModel> ParseMember(GeneratorAttributeSyntaxContext context, CancellationToken cancellation)
    {
        var diagnostics = new List<DiagnosticInfo>();
        var compilation = context.SemanticModel.Compilation;
        MemberModel? model = (context.TargetSymbol, context.TargetNode) switch
        {
            (IPropertySymbol property, BasePropertyDeclarationSyntax syntax) =>
                ParseProperty(property, syntax, compilation, diagnostics, cancellation),
            (IMethodSymbol method, ConstructorDeclarationSyntax syntax) =>
                ParseConstructor(method, syntax, compilation, diagnostics, cancellation),
            (IMethodSymbol method, MethodDeclarationSyntax syntax) =>
                ParseMethod(method, syntax, compilation, diagnostics, cancellation),
            _ => null
        };
        return new(model, new(diagnostics));
    }

    private static MethodModel? ParseMethod(
        IMethodSymbol method,
        MethodDeclarationSyntax syntax,
        Compilation compilation,
        List<DiagnosticInfo> diagnostics,
        CancellationToken cancellation)
    {
        var location = syntax.Identifier.GetLocation();
        if (!method.IsPartialDefinition || method.PartialImplementationPart is not null)
        {
            diagnostics.Add(DiagnosticInfo.Create(
                Diagnostics.NotPartial, location, $"'{method.Name}' must be a partial method without a body"));
            return null;
        }

        if (ParseType(method.ContainingType, location, compilation, diagnostics, cancellation) is not { } type)
            return null;

        var parameters = syntax.ParameterList.Parameters;
        var preconditions = new List<string>();
        foreach (var parameter in method.Parameters)
            preconditions.AddRange(Preconditions(parameter, parameters, location, compilation, diagnostics, cancellation));

        var coreName = method.Name + "Core";
        var core = FindCore(method, coreName);
        if (core is null)
        {
            diagnostics.Add(DiagnosticInfo.Create(
                Diagnostics.MissingCore, location,
                $"Add a method '{coreName}' to '{method.ContainingType.Name}' with the same parameters, return type and type parameters as '{method.Name}'"));
        }

        var isAsync = IsAwaitable(method.ReturnType);
        var resultType = isAsync
            ? ((INamedTypeSymbol)method.ReturnType).TypeArguments.FirstOrDefault()
            : method.ReturnsVoid ? null : method.ReturnType;

        var postconditions = new List<string>();
        foreach (var attribute in method.GetReturnTypeAttributes().Where(Conditions.IsCondition))
        {
            var attributeLocation = LocationOf(attribute, location, cancellation);
            if (resultType is null)
            {
                diagnostics.Add(DiagnosticInfo.Create(
                    Diagnostics.NotApplicable, attributeLocation, ShortName(attribute), "return",
                    isAsync ? "the task has no result" : "the method returns nothing"));
                continue;
            }

            var result = new CheckedValue(resultType, ResultVariable, "return", method.ContainingType, compilation);
            if (Conditions.Postcondition(attribute, result, attributeLocation, diagnostics) is { } check)
                postconditions.Add(check);
        }

        var checksInvariants = !method.IsStatic && HasInvariants(method.ContainingType, type);
        if (checksInvariants && isAsync && method.ContainingType.IsValueType)
        {
            // The check would need to capture "this", which structs don't allow
            diagnostics.Add(DiagnosticInfo.Create(Diagnostics.NotCheckedAfterAsync, location, method.Name, coreName));
            checksInvariants = false;
        }

        var refReturn = method.RefKind switch
        {
            RefKind.Ref => "ref ",
            RefKind.RefReadOnly => "ref readonly ",
            _ => ""
        };
        var typeParameters = method.TypeParameters.Length == 0
            ? ""
            : $"<{string.Join(", ", syntax.TypeParameterList!.Parameters.Select(p => p.Identifier.Text))}>";
        var returnType = method.ReturnType.ToDisplayString(TypeFormat);
        var header = Modifiers(syntax.Modifiers)
                     + refReturn
                     + returnType
                     + $" {syntax.Identifier.Text}{typeParameters}({ParameterList(method, parameters)})";

        string? coreCall = null;
        if (core is not null)
        {
            var arguments = string.Join(", ", method.Parameters.Select(p =>
                ArgumentModifier(core.Parameters[p.Ordinal].RefKind) + parameters[p.Ordinal].Identifier.Text));
            coreCall = $"{coreName}{typeParameters}({arguments})";
        }

        return new MethodModel(
            type,
            header,
            new(method.TypeParameters.Select((p, i) => Constraints(p, i, syntax)).OfType<string>()),
            new(preconditions),
            coreCall,
            isAsync ? returnType : null,
            resultType is not null,
            refReturn,
            new(postconditions),
            checksInvariants);
    }

    private static PropertyModel? ParseProperty(
        IPropertySymbol property,
        BasePropertyDeclarationSyntax syntax,
        Compilation compilation,
        List<DiagnosticInfo> diagnostics,
        CancellationToken cancellation)
    {
        var location = property.Locations[0];
        var reason = property switch
        {
            { IsIndexer: true } => "indexers are not supported",
            { ContainingType.TypeKind: TypeKind.Interface } => "an interface can't store its value",
            { SetMethod: null } => "it must have a set or init accessor",
            _ => null
        };
        if (reason is not null)
        {
            diagnostics.Add(DiagnosticInfo.Create(
                Diagnostics.NotApplicable, location, "GenerateContract", property.Name, reason));
            return null;
        }

        if (!property.IsPartialDefinition || property.PartialImplementationPart is not null)
        {
            diagnostics.Add(DiagnosticInfo.Create(
                Diagnostics.NotPartial, location, $"'{property.Name}' must be a partial property without accessor bodies"));
            return null;
        }

        if (ParseType(property.ContainingType, location, compilation, diagnostics, cancellation) is not { } type)
            return null;

        var value = new CheckedValue(property.Type, "value", property.Name, property.ContainingType, compilation);
        var preconditions = new List<string>();
        foreach (var attribute in property.GetAttributes().Where(Conditions.IsCondition))
        {
            if (Conditions.Precondition(attribute, value, LocationOf(attribute, location, cancellation), diagnostics) is { } check)
                preconditions.Add(check);
        }

        // An object initializer may not have finished when init runs
        var checksInvariants = !property.IsStatic
                               && !property.SetMethod!.IsInitOnly
                               && HasInvariants(property.ContainingType, type);

        return new PropertyModel(
            type,
            $"{Modifiers(syntax.Modifiers)}{property.Type.ToDisplayString(TypeFormat)} {((PropertyDeclarationSyntax)syntax).Identifier.Text}",
            Accessor(SyntaxKind.GetAccessorDeclaration),
            Accessor(SyntaxKind.SetAccessorDeclaration) ?? Accessor(SyntaxKind.InitAccessorDeclaration)!,
            new(preconditions),
            checksInvariants);

        string? Accessor(SyntaxKind kind) =>
            syntax.AccessorList?.Accessors.FirstOrDefault(a => a.IsKind(kind)) is { } accessor
                ? Modifiers(accessor.Modifiers) + accessor.Keyword.Text
                : null;
    }

    private static ConstructorModel? ParseConstructor(
        IMethodSymbol constructor,
        ConstructorDeclarationSyntax syntax,
        Compilation compilation,
        List<DiagnosticInfo> diagnostics,
        CancellationToken cancellation)
    {
        var location = syntax.Identifier.GetLocation();
        var containingType = constructor.ContainingType;
        if (!constructor.IsPartialDefinition || constructor.PartialImplementationPart is not null)
        {
            diagnostics.Add(DiagnosticInfo.Create(
                Diagnostics.NotPartial, location, $"'{containingType.Name}' must be a partial constructor without a body"));
            return null;
        }

        if (ParseType(containingType, location, compilation, diagnostics, cancellation) is not { } type)
            return null;

        var core = containingType.InstanceConstructors.FirstOrDefault(c =>
            c.Parameters.Length == constructor.Parameters.Length + 1
            && c.Parameters[c.Parameters.Length - 1].Type.ToDisplayString() == CoreMarker
            && ParametersMatch(c, constructor));
        if (core is null)
        {
            diagnostics.Add(DiagnosticInfo.Create(
                Diagnostics.MissingCore, location,
                $"Add a private constructor to '{containingType.Name}' with the same parameters, followed by a ContractCore"));
        }

        var parameters = syntax.ParameterList.Parameters;
        var preconditions = new List<string>();
        var checkedParameters = new List<string>();
        var checkedArguments = new List<string>();
        var coreArguments = new List<string>();
        foreach (var parameter in constructor.Parameters)
        {
            var name = parameters[parameter.Ordinal].Identifier.Text;
            var checks = Preconditions(parameter, parameters, location, compilation, diagnostics, cancellation);
            if (checks.Count > 0)
            {
                preconditions.AddRange(checks);
                checkedParameters.Add($"{parameter.Type.ToDisplayString(TypeFormat)} {name}");
                checkedArguments.Add(name);
            }

            if (core is null)
                continue;

            // The compiler can't see that the separate check has excluded null
            var modifier = ArgumentModifier(core.Parameters[parameter.Ordinal].RefKind);
            var excludesNull = modifier.Length == 0
                               && !parameter.Type.IsValueType
                               && parameter.Type.NullableAnnotation == NullableAnnotation.Annotated
                               && parameter.GetAttributes().Any(a => Conditions.IsCondition(a) && Conditions.ExcludesNull(a));
            coreArguments.Add(modifier + name + (excludesNull ? "!" : ""));
        }

        return new ConstructorModel(
            type,
            $"{Modifiers(syntax.Modifiers)}{syntax.Identifier.Text}({ParameterList(constructor, parameters)})",
            core is null ? null : new EquatableArray<string>(coreArguments),
            string.Join(", ", checkedParameters),
            string.Join(", ", checkedArguments),
            new(preconditions),
            HasInvariants(containingType, type));
    }

    private static List<string> Preconditions(
        IParameterSymbol parameter,
        SeparatedSyntaxList<ParameterSyntax> declarations,
        Location location,
        Compilation compilation,
        List<DiagnosticInfo> diagnostics,
        CancellationToken cancellation)
    {
        var checks = new List<string>();
        var value = new CheckedValue(
            parameter.Type, declarations[parameter.Ordinal].Identifier.Text, parameter.Name, parameter.ContainingType, compilation);
        foreach (var attribute in parameter.GetAttributes().Where(Conditions.IsCondition))
        {
            var attributeLocation = LocationOf(attribute, location, cancellation);
            if (parameter.RefKind == RefKind.Out)
            {
                diagnostics.Add(DiagnosticInfo.Create(
                    Diagnostics.NotApplicable, attributeLocation, ShortName(attribute), parameter.Name,
                    "an out parameter has no value to check"));
            }
            else if (Conditions.Precondition(attribute, value, attributeLocation, diagnostics) is { } check)
            {
                checks.Add(check);
            }
        }

        return checks;
    }

    private static string Modifiers(SyntaxTokenList modifiers) => string.Concat(modifiers.Select(m => m.Text + " "));

    private static string ParameterList(IMethodSymbol method, SeparatedSyntaxList<ParameterSyntax> declarations) =>
        string.Join(", ", method.Parameters.Select(p =>
        {
            var declaration = declarations[p.Ordinal];
            return $"{Modifiers(declaration.Modifiers)}{p.Type.ToDisplayString(TypeFormat)} {declaration.Identifier.Text}";
        }));

    public static Result<InvariantModel> ParseInvariant(
        GeneratorAttributeSyntaxContext context, CancellationToken cancellation)
    {
        var member = context.TargetSymbol;
        var diagnostics = new List<DiagnosticInfo>();
        var location = member.Locations[0];

        if (!IsValidInvariantMember(member))
        {
            diagnostics.Add(DiagnosticInfo.Create(
                Diagnostics.NotApplicable, location, "Invariant", member.Name,
                "it must be an instance property or parameterless method that returns bool"));
            return new(null, new(diagnostics));
        }

        if (ParseType(member.ContainingType, location, context.SemanticModel.Compilation, diagnostics, cancellation) is not { } type)
            return new(null, new(diagnostics));

        var name = Conditions.Identifier(member.Name);
        var isReadOnly = member is IMethodSymbol { IsReadOnly: true } or IPropertySymbol { GetMethod.IsReadOnly: true };
        var message = context.Attributes[0].ConstructorArguments.FirstOrDefault().Value as string;
        var expression = member is IMethodSymbol ? $"{name}()" : name;
        return new(new InvariantModel(type, expression, message, isReadOnly), default);
    }

    private static bool IsValidInvariant(ISymbol member) =>
        IsValidInvariantMember(member)
        && member.GetAttributes().Any(a => a.AttributeClass?.ToDisplayString() == InvariantAttribute);

    private static bool IsValidInvariantMember(ISymbol member) =>
        !member.IsStatic && member switch
        {
            IMethodSymbol { Parameters.Length: 0, TypeParameters.Length: 0 } method =>
                method.ReturnType.SpecialType == SpecialType.System_Boolean,
            IPropertySymbol { IsIndexer: false, GetMethod: not null } property =>
                property.Type.SpecialType == SpecialType.System_Boolean,
            _ => false
        };

    private static bool HasInvariants(INamedTypeSymbol type, TypeModel model) =>
        model.BaseHasInvariants || type.GetMembers().Any(IsValidInvariant);

    /// <summary>Whether a base class has, or will have, a CheckInvariants method.</summary>
    private static bool BaseHasInvariants(INamedTypeSymbol type, Compilation compilation)
    {
        for (var current = type.BaseType; current is not null; current = current.BaseType)
        {
            // In this assembly the method is still to be generated; in others it exists, but the
            // private members that it checks may have been removed from the reference
            var isFound = SymbolEqualityComparer.Default.Equals(current.ContainingAssembly, type.ContainingAssembly)
                ? current.GetMembers().Any(IsValidInvariant)
                : current.GetMembers("CheckInvariants").Any(m =>
                    m is IMethodSymbol { IsStatic: false, ReturnsVoid: true, Parameters.Length: 0, TypeParameters.Length: 0 }
                    && compilation.IsSymbolAccessibleWithin(m, type));
            if (isFound)
                return true;
        }

        return false;
    }

    private static TypeModel? ParseType(
        INamedTypeSymbol type,
        Location location,
        Compilation compilation,
        List<DiagnosticInfo> diagnostics,
        CancellationToken cancellation)
    {
        var declarations = new List<string>();
        var names = new List<string>();
        for (var current = type; current is not null; current = current.ContainingType)
        {
            var isPartial = current.DeclaringSyntaxReferences
                .Select(r => r.GetSyntax(cancellation))
                .OfType<TypeDeclarationSyntax>()
                .Any(d => d.Modifiers.Any(SyntaxKind.PartialKeyword));
            if (!isPartial)
            {
                diagnostics.Add(DiagnosticInfo.Create(
                    Diagnostics.NotPartial, location, $"Type '{current.Name}' must be partial"));
                return null;
            }

            var keyword = current switch
            {
                { TypeKind: TypeKind.Interface } => "interface",
                { IsRecord: true, TypeKind: TypeKind.Struct } => "record struct",
                { IsRecord: true } => "record",
                { TypeKind: TypeKind.Struct } => "struct",
                _ => "class"
            };
            declarations.Insert(0, $"partial {keyword} {current.ToDisplayString(DeclarationFormat)}");
            names.Insert(0, current.MetadataName.Replace('`', '_'));
        }

        var containingNamespace = type.ContainingNamespace;
        var hasNamespace = !containingNamespace.IsGlobalNamespace;
        if (hasNamespace)
            names.Insert(0, containingNamespace.ToDisplayString());

        return new TypeModel(
            string.Join(".", names) + ".Contracts.g.cs",
            hasNamespace
                ? containingNamespace.ToDisplayString(
                    SymbolDisplayFormat.FullyQualifiedFormat.WithGlobalNamespaceStyle(SymbolDisplayGlobalNamespaceStyle.Omitted))
                : null,
            new(declarations),
            type is { TypeKind: TypeKind.Class, IsSealed: false },
            BaseHasInvariants(type, compilation));
    }

    private static IMethodSymbol? FindCore(IMethodSymbol method, string name)
    {
        return method.ContainingType.GetMembers(name).OfType<IMethodSymbol>().FirstOrDefault(Matches);

        bool Matches(IMethodSymbol candidate)
        {
            if (candidate.Parameters.Length != method.Parameters.Length
                || candidate.TypeParameters.Length != method.TypeParameters.Length
                || method.IsStatic && !candidate.IsStatic
                || candidate.RefKind != method.RefKind)
                return false;

            // Compare generic methods using the same type parameters
            if (method.TypeParameters.Length > 0)
                candidate = candidate.Construct([.. method.TypeParameters]);

            return SymbolEqualityComparer.Default.Equals(candidate.ReturnType, method.ReturnType)
                   && ParametersMatch(candidate, method);
        }
    }

    /// <summary>Whether a core member can take the parameters of a generated one.</summary>
    private static bool ParametersMatch(IMethodSymbol core, IMethodSymbol method) =>
        core.Parameters.Zip(method.Parameters, (a, b) =>
            SymbolEqualityComparer.Default.Equals(a.Type, b.Type)
            && (a.RefKind == b.RefKind || a.RefKind == RefKind.None && b.RefKind != RefKind.Out)).All(x => x);

    private static string ArgumentModifier(RefKind kind) => kind switch
    {
        RefKind.None => "",
        RefKind.Ref => "ref ",
        RefKind.Out => "out ",
        _ => "in "
    };

    private static bool IsAwaitable(ITypeSymbol type) =>
        type.Name is "Task" or "ValueTask" && type.ContainingNamespace?.ToDisplayString() == "System.Threading.Tasks";

    private static string? Constraints(ITypeParameterSymbol parameter, int index, MethodDeclarationSyntax syntax)
    {
        var constraints = new List<string>();
        if (parameter.HasUnmanagedTypeConstraint)
            constraints.Add("unmanaged");
        else if (parameter.HasValueTypeConstraint)
            constraints.Add("struct");
        else if (parameter.HasReferenceTypeConstraint)
            constraints.Add(parameter.ReferenceTypeConstraintNullableAnnotation == NullableAnnotation.Annotated ? "class?" : "class");
        else if (parameter.HasNotNullConstraint)
            constraints.Add("notnull");

        constraints.AddRange(parameter.ConstraintTypes.Select(t => t.ToDisplayString(TypeFormat)));
        if (parameter.HasConstructorConstraint)
            constraints.Add("new()");

        var name = syntax.TypeParameterList!.Parameters[index].Identifier;

        // Newer than the Roslyn version used here, so only visible as text
        var clause = syntax.ConstraintClauses.FirstOrDefault(c => c.Name.Identifier.ValueText == name.ValueText);
        if (clause is not null && clause.Constraints.Any(c => c.ToString().StartsWith("allows", StringComparison.Ordinal)))
            constraints.Add("allows ref struct");

        return constraints.Count == 0 ? null : $"where {name.Text} : {string.Join(", ", constraints)}";
    }

    private static string ShortName(AttributeData attribute) => attribute.AttributeClass!.Name.Replace("Attribute", "");

    private static Location LocationOf(AttributeData attribute, Location fallback, CancellationToken cancellation) =>
        attribute.ApplicationSyntaxReference?.GetSyntax(cancellation).GetLocation() ?? fallback;
}
