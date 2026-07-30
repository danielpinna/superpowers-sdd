using System.Text;

namespace SolicitacoesVenda.Api.Domain;

/// <summary>
/// Sabe o que e um CPF: normaliza (remove tudo que nao e digito) e valida os
/// digitos verificadores. Unica fonte de normalizacao e de verdade sobre
/// validade no sistema — um CPF normalizado e a chave de identidade do cliente.
/// </summary>
public static class Cpf
{
    private const int QuantidadeDeDigitos = 11;

    public static string Normalizar(string? valor)
    {
        if (string.IsNullOrEmpty(valor))
        {
            return string.Empty;
        }

        var digitos = new StringBuilder(valor.Length);

        foreach (var caractere in valor)
        {
            if (char.IsAsciiDigit(caractere))
            {
                digitos.Append(caractere);
            }
        }

        return digitos.ToString();
    }

    /// <summary>
    /// Aceita o valor com ou sem mascara: normaliza antes de validar. CNPJ nao e
    /// aceito — 14 digitos cai na checagem de comprimento como qualquer outro
    /// tamanho errado.
    /// </summary>
    public static bool EhValido(string? valor)
    {
        var digitos = Normalizar(valor);

        if (digitos.Length != QuantidadeDeDigitos || TodosOsDigitosIguais(digitos))
        {
            return false;
        }

        var primeiro = DigitoVerificador(digitos, quantidade: 9);
        if (primeiro != digitos[9] - '0')
        {
            return false;
        }

        var segundo = DigitoVerificador(digitos, quantidade: 10);
        return segundo == digitos[10] - '0';
    }

    /// <summary>
    /// Mascara para exibicao: esconde os tres primeiros digitos e os dois
    /// verificadores, preservando o miolo que basta para o vendedor reconhecer
    /// o cliente. CPF e dado pessoal — o valor completo nao deve sair em corpo
    /// de erro, que acaba em log de proxy e trace de APM.
    /// Espera um CPF ja normalizado e valido; devolve o valor recebido
    /// inalterado se nao tiver 11 digitos.
    /// </summary>
    public static string Mascarar(string cpfNormalizado)
    {
        if (cpfNormalizado.Length != QuantidadeDeDigitos)
        {
            return cpfNormalizado;
        }

        return $"***.{cpfNormalizado[3..6]}.{cpfNormalizado[6..9]}-**";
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

    private static int DigitoVerificador(string digitos, int quantidade)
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
}
