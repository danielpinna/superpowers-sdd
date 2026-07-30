namespace SolicitacoesVenda.Api.Contracts;

public sealed record ItemResponse(
    string Descricao,
    int Quantidade,
    decimal ValorUnitario);

/// <summary>
/// Solicitacao registrada. <see cref="DocumentoCliente"/> vem normalizado
/// (somente digitos).
/// </summary>
public sealed record SolicitacaoVendaResponse(
    Guid Id,
    string DocumentoCliente,
    string NomeCliente,
    string EmailCliente,
    DateOnly DataDesejadaInstalacao,
    IReadOnlyList<ItemResponse> Itens,
    decimal ValorTotal);
