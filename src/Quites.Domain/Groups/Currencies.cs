using Quites.Domain.Common;

namespace Quites.Domain.Groups;

/// <summary>
/// The currencies a group can use (ISO 4217 codes) and how many decimal places each one has.
/// Amounts are always stored with two decimals; a currency without cents (e.g. JPY) just keeps them at zero.
/// </summary>
public static class Currencies
{
    public const string Default = "BRL";

    private static readonly Dictionary<string, int> DecimalPlacesByCode = new(StringComparer.Ordinal)
    {
        ["BRL"] = 2, ["USD"] = 2, ["EUR"] = 2, ["GBP"] = 2, ["CAD"] = 2, ["AUD"] = 2, ["CHF"] = 2,
        ["ARS"] = 2, ["MXN"] = 2, ["COP"] = 2, ["PEN"] = 2, ["UYU"] = 2, ["CNY"] = 2,
        ["CLP"] = 0, ["PYG"] = 0, ["JPY"] = 0, ["KRW"] = 0,
    };

    public static IReadOnlyCollection<string> Supported => DecimalPlacesByCode.Keys;

    public static bool IsSupported(string? code) =>
        code is not null && DecimalPlacesByCode.ContainsKey(code.Trim().ToUpperInvariant());

    /// <summary>2 for most currencies, 0 for those without cents.</summary>
    public static int DecimalPlaces(string code) =>
        DecimalPlacesByCode.TryGetValue(code, out var places)
            ? places
            : throw new DomainException($"The currency '{code}' is not supported.");

    /// <summary>Returns the code in upper case, or throws if the currency is not supported.</summary>
    internal static string Required(string? code)
    {
        var normalized = code?.Trim().ToUpperInvariant() ?? string.Empty;
        return DecimalPlacesByCode.ContainsKey(normalized)
            ? normalized
            : throw new DomainException($"The currency '{code}' is not supported.");
    }
}
