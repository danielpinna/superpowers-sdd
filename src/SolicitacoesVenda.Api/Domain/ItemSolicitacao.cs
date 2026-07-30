namespace SolicitacoesVenda.Api.Domain;

public sealed record ItemSolicitacao(
    string Descricao,
    int Quantidade,
    decimal ValorUnitario);
