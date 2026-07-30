using SolicitacoesVenda.Api.Contracts;
using SolicitacoesVenda.Api.Domain;
using SolicitacoesVenda.Api.Storage;
using SolicitacoesVenda.Api.Validation;

namespace SolicitacoesVenda.Api.Endpoints;

public static class SolicitacoesVendaEndpoints
{
    public static IEndpointRouteBuilder MapSolicitacoesVenda(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/solicitacoes-venda", Registrar);
        return app;
    }

    private static IResult Registrar(
        SolicitacaoVendaRequest request,
        ISolicitacaoVendaRepository repositorio,
        TimeProvider timeProvider)
    {
        var hoje = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);

        var validacao = SolicitacaoVendaValidator.Validate(request, hoje);
        if (!validacao.IsValid)
        {
            return Results.ValidationProblem(
                validacao.ToDictionary(),
                title: "Solicitação inválida");
        }

        var solicitacao = ParaDominio(request);

        if (!repositorio.TryAdicionar(solicitacao))
        {
            return Results.Problem(
                title: "Solicitação duplicada",
                detail: $"Já existe uma solicitação de venda para o documento {solicitacao.DocumentoCliente}.",
                statusCode: StatusCodes.Status409Conflict);
        }

        // Sem header Location: nao existe endpoint de leitura neste escopo.
        return Results.Json(ParaResposta(solicitacao), statusCode: StatusCodes.Status201Created);
    }

    private static SolicitacaoVenda ParaDominio(SolicitacaoVendaRequest request) => new(
        Id: Guid.NewGuid(),
        DocumentoCliente: Documento.Normalizar(request.DocumentoCliente),
        NomeCliente: request.NomeCliente!.Trim(),
        EmailCliente: request.EmailCliente!.Trim(),
        DataDesejadaInstalacao: request.DataDesejadaInstalacao!.Value,
        Itens: [.. request.Itens!.Select(item => new ItemSolicitacao(
            item.Descricao!.Trim(),
            item.Quantidade!.Value,
            item.ValorUnitario!.Value))],
        ValorTotal: request.ValorTotal!.Value);

    private static SolicitacaoVendaResponse ParaResposta(SolicitacaoVenda solicitacao) => new(
        solicitacao.Id,
        solicitacao.DocumentoCliente,
        solicitacao.NomeCliente,
        solicitacao.EmailCliente,
        solicitacao.DataDesejadaInstalacao,
        [.. solicitacao.Itens.Select(item => new ItemResponse(
            item.Descricao,
            item.Quantidade,
            item.ValorUnitario))],
        solicitacao.ValorTotal);
}
