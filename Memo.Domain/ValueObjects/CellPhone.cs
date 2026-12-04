namespace Memo.Domain.ValueObjects;

/// <summary>Regras do celular brasileiro: DDD + 9 dígitos, começando por 9.</summary>
public static class CellPhone
{
    private const int Length = 11;

    /// <summary>Remove a máscara.</summary>
    public static string Normalize(string? value) =>
        new((value ?? string.Empty)
            .Where(character => character is not ('(' or ')' or '-' or ' '))
            .ToArray());

    public static bool IsValid(string? value)
    {
        string phone = Normalize(value);

        return phone.Length == Length &&
            phone.All(char.IsAsciiDigit) &&
            phone[0] != '0' && phone[1] != '0' &&
            phone[2] == '9';
    }
}
