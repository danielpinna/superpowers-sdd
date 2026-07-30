namespace SolicitacoesVenda.Api.Contracts;

/// <summary>
/// Solicitacao recebida na requisicao. Nada anulavel vaza para o dominio:
/// o validador roda antes da construcao da entidade.
/// </summary>
public sealed record SolicitacaoVendaRequest(
    string? DocumentoCliente,
    string? NomeCliente,
    string? EmailCliente,
    DateOnly? DataDesejadaInstalacao,
    IReadOnlyList<ItemRequest>? Itens,
    decimal? ValorTotal);
