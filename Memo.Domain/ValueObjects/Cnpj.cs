namespace Memo.Domain.ValueObjects;

/// <summary>Regras do CNPJ, numérico ou alfanumérico (12 caracteres + 2 dígitos verificadores).</summary>
public static class Cnpj
{
    private const int Length = 14;
    private const int BaseLength = 12;

    /// <summary>Remove a máscara e padroniza as letras em maiúsculas.</summary>
    public static string Normalize(string? value) =>
        new string((value ?? string.Empty)
            .Where(character => character is not ('.' or '/' or '-' or ' '))
            .ToArray()).ToUpperInvariant();

    public static bool IsValid(string? value)
    {
        string cnpj = Normalize(value);
        if (cnpj.Length != Length || cnpj.Distinct().Count() == 1)
            return false;
        if (!cnpj[..BaseLength].All(char.IsAsciiLetterOrDigit) || !cnpj[BaseLength..].All(char.IsAsciiDigit))
            return false;

        return cnpj[BaseLength] == CheckDigit(cnpj[..BaseLength]) &&
            cnpj[BaseLength + 1] == CheckDigit(cnpj[..(BaseLength + 1)]);
    }

    private static char CheckDigit(string digits)
    {
        int sum = 0;
        for (int index = 0; index < digits.Length; index++)
        {
            // Pesos de 2 a 9, da direita para a esquerda.
            int weight = (digits.Length - 1 - index) % 8 + 2;
            sum += (digits[index] - '0') * weight;
        }

        int remainder = sum % 11;
        return (char)('0' + (remainder < 2 ? 0 : 11 - remainder));
    }
}
