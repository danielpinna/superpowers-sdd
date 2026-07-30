using SolicitacoesVenda.Api.Contracts;
using SolicitacoesVenda.Api.Domain;

namespace SolicitacoesVenda.Api.Validation;

/// <summary>
/// Aplica as regras de negocio da solicitacao de venda e agrega todas as
/// violacoes encontradas — nunca para na primeira.
/// </summary>
public static class SolicitacaoVendaValidator
{
    internal const string CampoObrigatorio = "Campo obrigatório.";

    public static ValidationResult Validate(SolicitacaoVendaRequest request, DateOnly hoje)
    {
        var resultado = new ValidationResult();

        ValidarDocumento(request.DocumentoCliente, resultado);
        ValidarTextoObrigatorio(request.NomeCliente, "nomeCliente", resultado);
        ValidarEmail(request.EmailCliente, resultado);

        return resultado;
    }

    private static void ValidarDocumento(string? documento, ValidationResult resultado)
    {
        if (string.IsNullOrWhiteSpace(documento))
        {
            resultado.Adicionar("documentoCliente", CampoObrigatorio);
            return;
        }

        if (!Documento.EhValido(documento))
        {
            resultado.Adicionar("documentoCliente", "CPF ou CNPJ inválido.");
        }
    }

    private static void ValidarTextoObrigatorio(string? valor, string campo, ValidationResult resultado)
    {
        if (string.IsNullOrWhiteSpace(valor))
        {
            resultado.Adicionar(campo, CampoObrigatorio);
        }
    }

    private static void ValidarEmail(string? email, ValidationResult resultado)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            resultado.Adicionar("emailCliente", CampoObrigatorio);
            return;
        }

        if (!EhFormatoDeEmailValido(email))
        {
            resultado.Adicionar("emailCliente", "E-mail inválido.");
        }
    }

    /// <summary>
    /// Checagem deliberadamente conservadora: exige exatamente um '@', com parte
    /// local nao vazia, e um dominio que contenha um ponto interno. Sem regex e
    /// sem excecoes como fluxo de controle.
    /// </summary>
    private static bool EhFormatoDeEmailValido(string email)
    {
        if (email.AsSpan().ContainsAny(' ', '\t'))
        {
            return false;
        }

        var posicaoArroba = email.IndexOf('@');
        if (posicaoArroba <= 0 || posicaoArroba != email.LastIndexOf('@'))
        {
            return false;
        }

        var dominio = email.AsSpan(posicaoArroba + 1);
        var posicaoPonto = dominio.IndexOf('.');

        return posicaoPonto > 0 && posicaoPonto < dominio.Length - 1;
    }
}
