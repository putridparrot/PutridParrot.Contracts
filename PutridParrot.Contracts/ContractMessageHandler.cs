using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;

namespace PutridParrot.Contracts;

/// <summary>
/// Builds an interpolated contract message only when the condition has failed. The compiler uses this
/// type; it is not intended to be used directly.
/// </summary>
[EditorBrowsable(EditorBrowsableState.Never)]
[InterpolatedStringHandler]
public ref struct ContractMessageHandler
{
    private DefaultInterpolatedStringHandler _handler;

    /// <summary>Creates the handler; <paramref name="shouldAppend"/> is false when the condition holds.</summary>
    public ContractMessageHandler(int literalLength, int formattedCount, bool condition, out bool shouldAppend)
    {
        shouldAppend = !condition;
        _handler = condition
            ? default
            : new DefaultInterpolatedStringHandler(literalLength, formattedCount, CultureInfo.InvariantCulture);
    }

    /// <summary>Appends literal text.</summary>
    public void AppendLiteral(string value) => _handler.AppendLiteral(value);

    /// <summary>Appends a value.</summary>
    public void AppendFormatted<T>(T value) => _handler.AppendFormatted(value);

    /// <summary>Appends a formatted value.</summary>
    public void AppendFormatted<T>(T value, string? format) => _handler.AppendFormatted(value, format);

    /// <summary>Appends an aligned value.</summary>
    public void AppendFormatted<T>(T value, int alignment) => _handler.AppendFormatted(value, alignment);

    /// <summary>Appends an aligned, formatted value.</summary>
    public void AppendFormatted<T>(T value, int alignment, string? format) =>
        _handler.AppendFormatted(value, alignment, format);

    /// <summary>Appends characters.</summary>
    public void AppendFormatted(scoped ReadOnlySpan<char> value) => _handler.AppendFormatted(value);

    internal string GetMessage() => _handler.ToStringAndClear();
}
