namespace SolicitacoesVenda.Api.Domain;

/// <summary>
/// Solicitacao ja validada. <see cref="CpfCliente"/> esta sempre
/// normalizado (somente digitos) e e a chave de identidade do cliente.
/// </summary>
public sealed record SolicitacaoVenda(
    Guid Id,
    string CpfCliente,
    string NomeCliente,
    string EmailCliente,
    DateOnly DataDesejadaInstalacao,
    IReadOnlyList<ItemSolicitacao> Itens,
    decimal ValorTotal);
