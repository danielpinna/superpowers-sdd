namespace SolicitacoesVenda.Api.Domain;

/// <summary>
/// Solicitacao ja validada. <see cref="DocumentoCliente"/> esta sempre
/// normalizado (somente digitos) e e a chave de identidade do cliente.
/// </summary>
public sealed record SolicitacaoVenda(
    Guid Id,
    string DocumentoCliente,
    string NomeCliente,
    string EmailCliente,
    DateOnly DataDesejadaInstalacao,
    IReadOnlyList<ItemSolicitacao> Itens,
    decimal ValorTotal);
