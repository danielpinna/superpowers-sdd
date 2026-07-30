using SolicitacoesVenda.Api.Domain;

namespace SolicitacoesVenda.Api.Storage;

public interface ISolicitacaoVendaRepository
{
    /// <summary>
    /// Grava a solicitacao se ainda nao houver nenhuma para o mesmo documento.
    /// Checagem e insercao acontecem numa unica operacao atomica: sob requisicoes
    /// concorrentes nao existe janela entre consultar e gravar.
    /// </summary>
    /// <returns><c>false</c> quando o documento ja possui solicitacao registrada.</returns>
    bool TryAdicionar(SolicitacaoVenda solicitacao);
}
