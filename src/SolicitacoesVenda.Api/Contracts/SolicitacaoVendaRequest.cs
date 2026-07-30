namespace SolicitacoesVenda.Api.Contracts;

/// <summary>
/// Solicitacao recebida na requisicao. Nada anulavel vaza para o dominio:
/// o validador roda antes da construcao da entidade.
/// O elemento de <c>Itens</c> e anulavel porque <c>[null]</c> e um corpo JSON
/// perfeitamente legal e o desserializador entrega um elemento nulo.
/// </summary>
public sealed record SolicitacaoVendaRequest(
    string? DocumentoCliente,
    string? NomeCliente,
    string? EmailCliente,
    DateOnly? DataDesejadaInstalacao,
    IReadOnlyList<ItemRequest?>? Itens,
    decimal? ValorTotal);
