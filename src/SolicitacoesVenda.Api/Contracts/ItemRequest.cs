namespace SolicitacoesVenda.Api.Contracts;

/// <summary>
/// Item recebido na requisicao. Propriedades anulaveis para distinguir
/// "campo nao enviado" de "campo enviado com valor zerado".
/// </summary>
public sealed record ItemRequest(
    string? Descricao,
    int? Quantidade,
    decimal? ValorUnitario);
