using System.Text;
using SolicitacoesVenda.Api.Validation;

namespace SolicitacoesVenda.Api.Domain;

/// <summary>
/// Unica fonte de normalizacao de documento no sistema. Um documento normalizado
/// e a chave de identidade do cliente.
/// </summary>
public static class Documento
{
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

    public static bool EhValido(string? valor) => CpfCnpj.EhValido(Normalizar(valor));
}
