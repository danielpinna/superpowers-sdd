namespace SolicitacoesVenda.Api.Contracts;

public sealed record ItemResponse(
    string Descricao,
    int Quantidade,
    decimal ValorUnitario);

/// <summary>
/// Solicitacao registrada. <see cref="CpfCliente"/> vem normalizado
/// (somente digitos).
/// </summary>
public sealed record SolicitacaoVendaResponse(
    Guid Id,
    string CpfCliente,
    string NomeCliente,
    string EmailCliente,
    DateOnly DataDesejadaInstalacao,
    IReadOnlyList<ItemResponse> Itens,
    decimal ValorTotal);
