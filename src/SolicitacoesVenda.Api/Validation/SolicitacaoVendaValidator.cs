using System.Globalization;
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

    // Limites de tamanho: sem eles um corpo grande vira amplificacao de resposta,
    // e valores enormes estouram o decimal na soma.
    internal const int MaximoDeItens = 100;
    internal const int TamanhoMaximoDoNome = 200;
    internal const int TamanhoMaximoDoEmail = 254;
    internal const int TamanhoMaximoDaDescricao = 300;
    internal const int QuantidadeMaxima = 1_000_000;
    internal const decimal ValorUnitarioMaximo = 1_000_000_000m;

    public static ValidationResult Validate(SolicitacaoVendaRequest request, DateOnly hoje)
    {
        var resultado = new ValidationResult();

        ValidarDocumento(request.DocumentoCliente, resultado);
        ValidarNome(request.NomeCliente, resultado);
        ValidarEmail(request.EmailCliente, resultado);
        ValidarData(request.DataDesejadaInstalacao, hoje, resultado);
        var itensValidos = ValidarItens(request.Itens, resultado);
        ValidarValorTotal(request.ValorTotal, request.Itens, itensValidos, resultado);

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

    private static void ValidarNome(string? nome, ValidationResult resultado)
    {
        if (string.IsNullOrWhiteSpace(nome))
        {
            resultado.Adicionar("nomeCliente", CampoObrigatorio);
            return;
        }

        if (nome.Length > TamanhoMaximoDoNome)
        {
            resultado.Adicionar(
                "nomeCliente",
                $"O nome deve ter no máximo {TamanhoMaximoDoNome} caracteres.");
        }
    }

    private static void ValidarEmail(string? email, ValidationResult resultado)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            resultado.Adicionar("emailCliente", CampoObrigatorio);
            return;
        }

        if (email.Length > TamanhoMaximoDoEmail)
        {
            resultado.Adicionar(
                "emailCliente",
                $"O e-mail deve ter no máximo {TamanhoMaximoDoEmail} caracteres.");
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
        // Qualquer espaco em branco invalida — inclusive CR/LF, que sao o vetor
        // classico de injecao de cabecalho caso um dia exista notificacao.
        foreach (var caractere in email)
        {
            if (char.IsWhiteSpace(caractere))
            {
                return false;
            }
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

    private static void ValidarData(DateOnly? data, DateOnly hoje, ValidationResult resultado)
    {
        if (data is null)
        {
            resultado.Adicionar("dataDesejadaInstalacao", CampoObrigatorio);
            return;
        }

        if (data.Value <= hoje)
        {
            resultado.Adicionar(
                "dataDesejadaInstalacao",
                "A data desejada de instalação deve ser futura.");
        }
    }

    /// <summary>
    /// Valida cada item e devolve <c>true</c> quando a lista tem ao menos um item
    /// e nenhum deles apresentou violacao — condicao para que a soma seja confiavel.
    /// </summary>
    private static bool ValidarItens(IReadOnlyList<ItemRequest?>? itens, ValidationResult resultado)
    {
        if (itens is null || itens.Count == 0)
        {
            resultado.Adicionar("itens", "Informe ao menos um item.");
            return false;
        }

        // Acima do teto nao entramos no laco: emitir tres erros por item seria
        // amplificar a resposta para o tamanho do ataque.
        if (itens.Count > MaximoDeItens)
        {
            resultado.Adicionar("itens", $"Informe no máximo {MaximoDeItens} itens.");
            return false;
        }

        var todosValidos = true;

        for (var i = 0; i < itens.Count; i++)
        {
            var item = itens[i];
            var prefixo = $"itens[{i}]";

            // `[null]` e JSON valido: a anulabilidade do C# nao existe em runtime.
            if (item is null)
            {
                resultado.Adicionar(prefixo, CampoObrigatorio);
                todosValidos = false;
                continue;
            }

            if (string.IsNullOrWhiteSpace(item.Descricao))
            {
                resultado.Adicionar($"{prefixo}.descricao", CampoObrigatorio);
                todosValidos = false;
            }
            else if (item.Descricao.Length > TamanhoMaximoDaDescricao)
            {
                resultado.Adicionar(
                    $"{prefixo}.descricao",
                    $"A descrição deve ter no máximo {TamanhoMaximoDaDescricao} caracteres.");
                todosValidos = false;
            }

            if (item.Quantidade is null || item.Quantidade.Value < 1)
            {
                resultado.Adicionar($"{prefixo}.quantidade", "A quantidade deve ser maior que zero.");
                todosValidos = false;
            }
            else if (item.Quantidade.Value > QuantidadeMaxima)
            {
                resultado.Adicionar(
                    $"{prefixo}.quantidade",
                    "A quantidade deve estar entre 1 e 1.000.000.");
                todosValidos = false;
            }

            if (item.ValorUnitario is null || item.ValorUnitario.Value <= 0m)
            {
                resultado.Adicionar($"{prefixo}.valorUnitario", "O valor unitário deve ser maior que zero.");
                todosValidos = false;
            }
            else if (item.ValorUnitario.Value > ValorUnitarioMaximo)
            {
                resultado.Adicionar(
                    $"{prefixo}.valorUnitario",
                    "O valor unitário deve estar entre 0,01 e 1.000.000.000,00.");
                todosValidos = false;
            }
        }

        return todosValidos;
    }

    private static void ValidarValorTotal(
        decimal? valorTotal,
        IReadOnlyList<ItemRequest?>? itens,
        bool itensValidos,
        ValidationResult resultado)
    {
        if (valorTotal is null)
        {
            resultado.Adicionar("valorTotal", CampoObrigatorio);
            return;
        }

        if (!itensValidos || itens is null)
        {
            return;
        }

        var soma = SomarItens(itens);

        if (Dinheiro.Arredondar(valorTotal.Value) != soma)
        {
            var esperado = soma.ToString("N2", CultureInfo.GetCultureInfo("pt-BR"));
            resultado.Adicionar(
                "valorTotal",
                $"Não corresponde à soma dos itens (esperado {esperado}).");
        }
    }

    /// <summary>
    /// So e chamado quando todos os itens passaram na validacao, entao os limites
    /// ja garantem que a soma cabe folgadamente num <c>decimal</c>: no maximo
    /// 100 x 1.000.000 x 1.000.000.000 = 1e17.
    /// </summary>
    private static decimal SomarItens(IReadOnlyList<ItemRequest?> itens)
    {
        var soma = 0m;

        foreach (var item in itens)
        {
            if (item?.Quantidade is not { } quantidade ||
                item.ValorUnitario is not { } valorUnitario)
            {
                continue;
            }

            soma += Dinheiro.Arredondar(quantidade * valorUnitario);
        }

        return Dinheiro.Arredondar(soma);
    }
}
