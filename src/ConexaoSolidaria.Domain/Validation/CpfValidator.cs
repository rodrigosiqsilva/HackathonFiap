using System.Text.RegularExpressions;

namespace ConexaoSolidaria.Domain.Validation;

public static class CpfValidator
{
    public static string Normalizar(string? cpf)
    {
        if (string.IsNullOrWhiteSpace(cpf))
            return string.Empty;

        return Regex.Replace(cpf, @"[^\d]", string.Empty);
    }

    public static bool EhValido(string? cpf)
    {
        var digits = Normalizar(cpf);

        if (digits.Length != 11)
            return false;

        if (digits.Distinct().Count() == 1)
            return false;

        int soma1 = 0;
        for (int i = 0; i < 9; i++)
            soma1 += (digits[i] - '0') * (10 - i);

        int resto1 = soma1 % 11;
        int dv1 = resto1 < 2 ? 0 : 11 - resto1;

        if ((digits[9] - '0') != dv1)
            return false;

        int soma2 = 0;
        for (int i = 0; i < 10; i++)
            soma2 += (digits[i] - '0') * (11 - i);

        int resto2 = soma2 % 11;
        int dv2 = resto2 < 2 ? 0 : 11 - resto2;

        return (digits[10] - '0') == dv2;
    }
}
