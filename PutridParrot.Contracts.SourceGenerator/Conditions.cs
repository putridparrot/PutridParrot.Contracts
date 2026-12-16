using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace PutridParrot.Contracts.SourceGenerator;

/// <summary>A value that has condition attributes.</summary>
/// <param name="Type">Its declared type.</param>
/// <param name="Expression">How generated code refers to it.</param>
/// <param name="Name">How messages refer to it.</param>
/// <param name="Container">The type that contains the member.</param>
internal sealed record CheckedValue(
    ITypeSymbol Type, string Expression, string Name, INamedTypeSymbol Container, Compilation Compilation);

/// <summary>Turns a condition attribute into a check, or explains why it can't be used.</summary>
internal static class Conditions
{
    public const string Namespace = "PutridParrot.Contracts";
    private const string Global = "global::" + Namespace + ".";

    /// <summary>The check for one attribute.</summary>
    /// <param name="Name">The method name on Guard; ContractConditions has the same name with an "Is" prefix.</param>
    /// <param name="Bounds">Extra arguments, with a leading comma.</param>
    /// <param name="Description">Completes the sentence "the return value must ...".</param>
    /// <param name="SkipsNull">Whether to check only the value of a nullable that has one.</param>
    private sealed record Check(string Name, string Bounds, string Description, bool SkipsNull);

    public static bool IsCondition(AttributeData attribute) =>
        attribute.AttributeClass?.BaseType is { Name: "ContractConditionAttribute" } type
        && type.ContainingNamespace.ToDisplayString() == Namespace;

    /// <summary>Whether a value that meets the condition is known not to be null.</summary>
    public static bool ExcludesNull(AttributeData attribute) => attribute.AttributeClass!.Name is
        "NonNullAttribute" or "NotNullOrEmptyAttribute" or "NotNullOrWhiteSpaceAttribute" or "NotEmptyAttribute" or "MaxLengthAttribute";

    public static string? Precondition(
        AttributeData attribute, CheckedValue value, Location location, List<DiagnosticInfo> diagnostics)
    {
        var expression = value.Expression;
        if (IsCustom(attribute))
        {
            if (ResolveCustom(attribute, value, location, diagnostics) is not { } custom)
                return null;

            var message = custom.Message ?? $"Value must satisfy {custom.Method}.";
            var statement = $"{Global}ContractConditions.CheckArgument({custom.Call}, {Literal(message)}, {Literal(value.Name)});";
            return custom.SkipsNull ? $"if ({expression} is not null) {statement}" : statement;
        }

        if (Resolve(attribute, value, location, diagnostics) is not { } check)
            return null;

        var argument = check.SkipsNull ? $"{expression}.Value" : expression;
        var call = $"{Global}Guard.{check.Name}({argument}{check.Bounds}, {Literal(value.Name)});";
        return check.SkipsNull ? $"if ({expression}.HasValue) {call}" : call;
    }

    public static string? Postcondition(
        AttributeData attribute, CheckedValue value, Location location, List<DiagnosticInfo> diagnostics)
    {
        var expression = value.Expression;
        string condition, description;
        string? message = null;
        if (IsCustom(attribute))
        {
            if (ResolveCustom(attribute, value, location, diagnostics) is not { } custom)
                return null;

            condition = custom.SkipsNull ? $"{expression} is null || {custom.Call}" : custom.Call;
            description = $"satisfy {custom.Method}";
            message = custom.Message;
        }
        else
        {
            if (Resolve(attribute, value, location, diagnostics) is not { } check)
                return null;

            var argument = check.SkipsNull ? $"{expression}.Value" : expression;
            condition = $"{Global}ContractConditions.Is{check.Name}({argument}{check.Bounds})";
            if (check.SkipsNull)
                condition = $"!{expression}.HasValue || {condition}";
            description = check.Description;
        }

        var messageLiteral = message is null ? "null" : Literal(message);
        return $"{Global}Contract.Ensures({condition}, {messageLiteral}, {Literal($"the return value must {description}")});";
    }

    public static string Literal(string text) => SymbolDisplay.FormatLiteral(text, quote: true);

    /// <summary>A name as it must be written in source.</summary>
    public static string Identifier(string name) =>
        SyntaxFacts.GetKeywordKind(name) == SyntaxKind.None ? name : "@" + name;

    private static bool IsCustom(AttributeData attribute) => attribute.AttributeClass!.Name == "SatisfiesAttribute";

    /// <summary>Finds the method named by [Satisfies], and writes a call to it.</summary>
    private static (string Call, string Method, string? Message, bool SkipsNull)? ResolveCustom(
        AttributeData attribute, CheckedValue value, Location location, List<DiagnosticInfo> diagnostics)
    {
        var arguments = attribute.ConstructorArguments;
        if (arguments.Length == 0 || arguments[arguments.Length - 1].Value is not string name)
            return null; // the attribute itself doesn't compile

        var isNullableValue = value.Type.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T;
        var container = arguments.Length == 2 ? arguments[0].Value as INamedTypeSymbol : value.Container;
        if (container is { IsUnboundGenericType: false } && Find(container) is { } method)
        {
            var parameter = method.Parameters[0].Type;
            var acceptsNull = parameter.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T
                              || !parameter.IsValueType && parameter.NullableAnnotation != NullableAnnotation.NotAnnotated;
            var canBeNull = isNullableValue
                            || !value.Type.IsValueType && value.Type.NullableAnnotation == NullableAnnotation.Annotated;
            var skipsNull = canBeNull && !acceptsNull;

            var argument = skipsNull && isNullableValue ? $"{value.Expression}.Value" : value.Expression;
            var type = method.ContainingType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            var message = attribute.NamedArguments.FirstOrDefault(a => a.Key == "Message").Value.Value as string;
            return ($"{type}.{Identifier(name)}({argument})", name, message, skipsNull);
        }

        diagnostics.Add(DiagnosticInfo.Create(
            Diagnostics.InvalidCondition, location, value.Name, name, value.Type.ToDisplayString()));
        return null;

        IMethodSymbol? Find(INamedTypeSymbol declaring)
        {
            for (var current = declaring; current is not null; current = current.BaseType)
            {
                var candidates = current.GetMembers(name).OfType<IMethodSymbol>().Where(IsUsable).ToArray();
                if (candidates.Length > 0)
                {
                    return candidates.FirstOrDefault(
                               m => SymbolEqualityComparer.Default.Equals(m.Parameters[0].Type, value.Type))
                           ?? candidates[0];
                }
            }

            return null;
        }

        bool IsUsable(IMethodSymbol method) =>
            method is { IsStatic: true, MethodKind: MethodKind.Ordinary, TypeParameters.Length: 0, Parameters.Length: 1 }
            && method.ReturnType.SpecialType == SpecialType.System_Boolean
            && method.RefKind == RefKind.None
            && method.Parameters[0].RefKind is RefKind.None or RefKind.In
            && value.Compilation.IsSymbolAccessibleWithin(method, value.Container)
            && (value.Compilation.HasImplicitConversion(value.Type, method.Parameters[0].Type)
                || isNullableValue && value.Compilation.HasImplicitConversion(
                    ((INamedTypeSymbol)value.Type).TypeArguments[0], method.Parameters[0].Type));
    }

    private static Check? Resolve(
        AttributeData attribute, CheckedValue value, Location location, List<DiagnosticInfo> diagnostics)
    {
        var declared = value.Type;
        var name = attribute.AttributeClass!.Name;
        name = name.Substring(0, name.Length - "Attribute".Length);

        var isNullable = declared.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T;
        var type = isNullable ? ((INamedTypeSymbol)declared).TypeArguments[0] : declared;

        switch (name)
        {
            case "NonNull":
                return isNullable || declared.IsReferenceType
                    ? new Check("NotNull", "", "not be null", false)
                    : Reject("its type must be a reference type or a nullable value type");

            case "NotNullOrEmpty":
                return declared.SpecialType == SpecialType.System_String
                    ? new Check(name, "", "not be null or empty", false)
                    : Reject("its type must be string");

            case "NotNullOrWhiteSpace":
                return declared.SpecialType == SpecialType.System_String
                    ? new Check(name, "", "not be null, empty or white space", false)
                    : Reject("its type must be string");

            case "NotEmpty":
                return Implements(type, i => i.SpecialType == SpecialType.System_Collections_IEnumerable)
                       || type is { Name: "Guid", ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } }
                    ? new Check(name, "", "not be empty", isNullable)
                    : Reject("its type must be a sequence or Guid");

            case "Positive":
                return IsNumber(type, "INumber")
                    ? new Check(name, "", "be positive", isNullable)
                    : Reject("its type must be a number that can be compared");

            case "NonNegative":
                return IsNumber(type, "INumber")
                    ? new Check(name, "", "not be negative", isNullable)
                    : Reject("its type must be a number that can be compared");

            case "Finite":
                return IsNumber(type, "INumberBase")
                    ? new Check(name, "", "be a finite number", isNullable)
                    : Reject("its type must be a number");

            case "Defined":
                return type.TypeKind == TypeKind.Enum
                       || type is ITypeParameterSymbol { HasValueTypeConstraint: true } parameter
                       && parameter.ConstraintTypes.Any(c => c.SpecialType == SpecialType.System_Enum)
                    ? new Check(name, "", $"be defined by {type.Name}", isNullable)
                    : Reject("its type must be an enum");

            case "NotZero":
                return IsNumber(type, "INumberBase")
                    ? new Check(name, "", "be a number other than zero", isNullable)
                    : Reject("its type must be a number");

            case "MaxLength":
                if (declared.SpecialType != SpecialType.System_String)
                    return Reject("its type must be string");
                if (attribute.ConstructorArguments.FirstOrDefault().Value is not int length)
                    return null; // the attribute itself doesn't compile
                return length >= 0
                    ? new Check(name, $", {length}", $"have a length of at most {length}", false)
                    : RejectBounds();

            case "AtLeast":
            case "AtMost":
            case "InRange":
                if (!IsRangeType(type))
                    return Reject("its type must be a built-in number");
                var bounds = attribute.ConstructorArguments.Select(a => a.Value).OfType<object>().ToArray();
                if (bounds.Length != (name == "InRange" ? 2 : 1))
                    return null; // the attribute itself doesn't compile

                var literals = bounds.Select(b => Bound(b, type)).OfType<string>().ToArray();
                if (literals.Length != bounds.Length
                    || bounds.Length == 2 && Convert.ToDouble(bounds[0]) > Convert.ToDouble(bounds[1]))
                    return RejectBounds();

                var format = name switch
                {
                    "AtLeast" => "be at least {0}",
                    "AtMost" => "be at most {0}",
                    _ => "be between {0} and {1}"
                };
                return new Check(
                    name,
                    string.Concat(literals.Select(l => ", " + l)),
                    string.Format(CultureInfo.InvariantCulture, format, bounds),
                    isNullable);

            default:
                return null;
        }

        Check? Reject(string reason)
        {
            diagnostics.Add(DiagnosticInfo.Create(Diagnostics.NotApplicable, location, name, value.Name, reason));
            return null;
        }

        Check? RejectBounds()
        {
            diagnostics.Add(DiagnosticInfo.Create(
                Diagnostics.InvalidRange, location, name, value.Name, type.ToDisplayString()));
            return null;
        }
    }

    private static bool Implements(ITypeSymbol type, Func<INamedTypeSymbol, bool> predicate) =>
        type is INamedTypeSymbol named && predicate(named)
        || type.AllInterfaces.Any(predicate)
        || type is ITypeParameterSymbol parameter && parameter.ConstraintTypes.Any(c => Implements(c, predicate));

    private static bool IsNumber(ITypeSymbol type, string interfaceName) =>
        Implements(type, i =>
            i.Name == interfaceName
            && i.TypeArguments.Length == 1
            && SymbolEqualityComparer.Default.Equals(i.TypeArguments[0], type)
            && i.ContainingNamespace.ToDisplayString() == "System.Numerics");

    private static bool IsRangeType(ITypeSymbol type) =>
        type.SpecialType is SpecialType.System_Single or SpecialType.System_Double or SpecialType.System_Decimal
        || IntegerLimits(type) is not null;

    private static (decimal Minimum, decimal Maximum)? IntegerLimits(ITypeSymbol type) => type.SpecialType switch
    {
        SpecialType.System_SByte => (sbyte.MinValue, sbyte.MaxValue),
        SpecialType.System_Byte => (byte.MinValue, byte.MaxValue),
        SpecialType.System_Int16 => (short.MinValue, short.MaxValue),
        SpecialType.System_UInt16 => (ushort.MinValue, ushort.MaxValue),
        SpecialType.System_Int32 => (int.MinValue, int.MaxValue),
        SpecialType.System_UInt32 => (uint.MinValue, uint.MaxValue),
        SpecialType.System_Int64 => (long.MinValue, long.MaxValue),
        SpecialType.System_UInt64 => (ulong.MinValue, ulong.MaxValue),
        // Constants of native integers are limited to 32 bits
        SpecialType.System_IntPtr => (int.MinValue, int.MaxValue),
        SpecialType.System_UIntPtr => (uint.MinValue, uint.MaxValue),
        _ => null
    };

    /// <summary>A bound as a constant of the given type, or null if the type can't represent it.</summary>
    private static string? Bound(object value, ITypeSymbol type)
    {
        string literal;
        if (value is double number)
        {
            if (double.IsNaN(number))
                return null;

            var isFloatingPoint = type.SpecialType is SpecialType.System_Single or SpecialType.System_Double;
            if (double.IsInfinity(number))
            {
                if (!isFloatingPoint)
                    return null;
                literal = number > 0 ? "double.PositiveInfinity" : "double.NegativeInfinity";
            }
            else
            {
                // Comfortably inside the range of decimal
                if (!isFloatingPoint && Math.Abs(number) > 1e28)
                    return null;
                if (type.SpecialType == SpecialType.System_Single && Math.Abs(number) > float.MaxValue)
                    return null;
                if (IntegerLimits(type) is { } limits
                    && (Math.Floor(number) != number || (decimal)number < limits.Minimum || (decimal)number > limits.Maximum))
                    return null;

                literal = number.ToString("R", CultureInfo.InvariantCulture) + "D";
            }
        }
        else
        {
            var whole = Convert.ToInt64(value);
            if (IntegerLimits(type) is { } limits && (whole < limits.Minimum || whole > limits.Maximum))
                return null;
            literal = whole.ToString(CultureInfo.InvariantCulture);
        }

        return $"({type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)})({literal})";
    }
}
