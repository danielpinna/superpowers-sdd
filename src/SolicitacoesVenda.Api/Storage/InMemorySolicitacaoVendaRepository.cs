using System.Collections.Concurrent;
using SolicitacoesVenda.Api.Domain;

namespace SolicitacoesVenda.Api.Storage;

/// <summary>
/// Armazenamento em memoria com o documento normalizado como chave de identidade.
/// </summary>
public sealed class InMemorySolicitacaoVendaRepository : ISolicitacaoVendaRepository
{
    private readonly ConcurrentDictionary<string, SolicitacaoVenda> _porDocumento =
        new(StringComparer.Ordinal);

    public bool TryAdicionar(SolicitacaoVenda solicitacao) =>
        _porDocumento.TryAdd(solicitacao.DocumentoCliente, solicitacao);
}
