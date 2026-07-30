namespace SolicitacoesVenda.Api.Validation;

/// <summary>
/// Valida os digitos verificadores de CPF e CNPJ. Funcao pura: espera receber
/// uma string contendo apenas digitos (use <c>Documento.Normalizar</c> antes).
/// </summary>
public static class CpfCnpj
{
    public static bool EhValido(string? digitos)
    {
        if (string.IsNullOrEmpty(digitos))
        {
            return false;
        }

        foreach (var caractere in digitos)
        {
            if (!char.IsAsciiDigit(caractere))
            {
                return false;
            }
        }

        if (TodosOsDigitosIguais(digitos))
        {
            return false;
        }

        return digitos.Length switch
        {
            11 => EhCpfValido(digitos),
            14 => EhCnpjValido(digitos),
            _ => false,
        };
    }

    private static bool TodosOsDigitosIguais(string digitos)
    {
        foreach (var caractere in digitos)
        {
            if (caractere != digitos[0])
            {
                return false;
            }
        }

        return true;
    }

    private static bool EhCpfValido(string digitos)
    {
        var primeiro = DigitoVerificadorCpf(digitos, quantidade: 9);
        if (primeiro != digitos[9] - '0')
        {
            return false;
        }

        var segundo = DigitoVerificadorCpf(digitos, quantidade: 10);
        return segundo == digitos[10] - '0';
    }

    private static int DigitoVerificadorCpf(string digitos, int quantidade)
    {
        var soma = 0;
        var peso = quantidade + 1;

        for (var i = 0; i < quantidade; i++)
        {
            soma += (digitos[i] - '0') * peso;
            peso--;
        }

        return soma * 10 % 11 % 10;
    }

    private static readonly int[] PesosCnpjPrimeiro = [5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];
    private static readonly int[] PesosCnpjSegundo = [6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];

    private static bool EhCnpjValido(string digitos)
    {
        var primeiro = DigitoVerificadorCnpj(digitos, PesosCnpjPrimeiro);
        if (primeiro != digitos[12] - '0')
        {
            return false;
        }

        var segundo = DigitoVerificadorCnpj(digitos, PesosCnpjSegundo);
        return segundo == digitos[13] - '0';
    }

    private static int DigitoVerificadorCnpj(string digitos, int[] pesos)
    {
        var soma = 0;

        for (var i = 0; i < pesos.Length; i++)
        {
            soma += (digitos[i] - '0') * pesos[i];
        }

        var resto = soma % 11;
        return resto < 2 ? 0 : 11 - resto;
    }
}
