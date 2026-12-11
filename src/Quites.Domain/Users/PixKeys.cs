using System.Text.RegularExpressions;

namespace Quites.Domain.Users;

/// <summary>
/// Pix keys (Brazil's instant payments), in the normalized form the Central Bank's payment code uses:
/// CPF (11 digits) or CNPJ (14 digits) with valid check digits, phone "+55" with area code and number,
/// e-mail in lower case, or random key (a lower-case UUID).
/// </summary>
public static partial class PixKeys
{
    /// <summary>The longest key the Pix payment code accepts (an e-mail).</summary>
    public const int MaxLength = 77;

    public static bool IsValid(string? key)
    {
        if (string.IsNullOrEmpty(key) || key.Length > MaxLength)
        {
            return false;
        }

        if (Digits().IsMatch(key))
        {
            return key.Length switch
            {
                11 => IsValidCpf(key),
                14 => IsValidCnpj(key),
                _ => false,
            };
        }

        return Phone().IsMatch(key) || RandomKey().IsMatch(key) || Email().IsMatch(key);
    }

    private static bool IsValidCpf(string cpf)
    {
        if (cpf.Distinct().Count() == 1)
        {
            return false;
        }

        return CheckDigit(cpf[..9], [10, 9, 8, 7, 6, 5, 4, 3, 2]) == cpf[9] - '0'
            && CheckDigit(cpf[..10], [11, 10, 9, 8, 7, 6, 5, 4, 3, 2]) == cpf[10] - '0';
    }

    private static bool IsValidCnpj(string cnpj)
    {
        if (cnpj.Distinct().Count() == 1)
        {
            return false;
        }

        return CheckDigit(cnpj[..12], [5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2]) == cnpj[12] - '0'
            && CheckDigit(cnpj[..13], [6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2]) == cnpj[13] - '0';
    }

    private static int CheckDigit(string digits, int[] weights)
    {
        var sum = digits.Select((c, i) => (c - '0') * weights[i]).Sum();
        var rest = sum % 11;
        return rest < 2 ? 0 : 11 - rest;
    }

    [GeneratedRegex(@"^\d+$")]
    private static partial Regex Digits();

    [GeneratedRegex(@"^\+55\d{10,11}$")]
    private static partial Regex Phone();

    [GeneratedRegex(@"^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$")]
    private static partial Regex RandomKey();

    [GeneratedRegex(@"^[a-z0-9._%+\-]+@[a-z0-9.\-]+\.[a-z]{2,}$")]
    private static partial Regex Email();
}
