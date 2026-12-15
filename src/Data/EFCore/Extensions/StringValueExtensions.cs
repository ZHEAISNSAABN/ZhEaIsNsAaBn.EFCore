// ReSharper disable once CheckNamespace
namespace Microsoft.EntityFrameworkCore;

/// <summary>Small string checks. Stored-procedure parameter helpers live in the provider package (e.g. <c>SqlServerParameters</c>).</summary>
public static class StringValueExtensions
{
    /// <summary>Checks that a string has text other than whitespace, <c>"null"</c> or <c>"undefined"</c>.</summary>
    /// <param name="val">The string.</param>
    /// <returns><see langword="true"/> when it has real text.</returns>
    public static bool IsNotEmpty( this string? val ) => val.TrimValue() is not null;

    /// <summary>Checks that a value is a non-zero whole number.</summary>
    /// <param name="val">The value.</param>
    /// <returns><see langword="true"/> when it parses as a non-zero <see cref="int"/>.</returns>
    public static bool IsNotEmptyNumber( this object? val )
        => val?.ToString().TrimValue() is { } text && int.TryParse( text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number ) && number != 0;

    /// <summary>Trims a string; whitespace, <c>"null"</c> and <c>"undefined"</c> become <see langword="null"/>.</summary>
    /// <param name="val">The string.</param>
    /// <returns>The trimmed string, or <see langword="null"/>.</returns>
    public static string? TrimValue( this string? val )
    {
        if ( string.IsNullOrWhiteSpace( val ) ) { return null; }


        var trimmed = val.Trim();


        return trimmed is "null" or "undefined" ? null : trimmed;
    }
}
