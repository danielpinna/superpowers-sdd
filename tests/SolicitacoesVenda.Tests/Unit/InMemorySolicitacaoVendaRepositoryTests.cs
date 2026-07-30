using SolicitacoesVenda.Api.Domain;
using SolicitacoesVenda.Api.Storage;

namespace SolicitacoesVenda.Tests.Unit;

public class InMemorySolicitacaoVendaRepositoryTests
{
    private static SolicitacaoVenda Solicitacao(string documentoNormalizado) => new(
        Id: Guid.NewGuid(),
        DocumentoCliente: documentoNormalizado,
        NomeCliente: "Maria Silva",
        EmailCliente: "maria@exemplo.com",
        DataDesejadaInstalacao: new DateOnly(2026, 9, 15),
        Itens: [new ItemSolicitacao("Roteador", 2, 100.00m)],
        ValorTotal: 200.00m);

    [Fact]
    public void AceitaAPrimeiraSolicitacaoDeUmDocumento()
    {
        var repositorio = new InMemorySolicitacaoVendaRepository();

        Assert.True(repositorio.TryAdicionar(Solicitacao("52998224725")));
    }

    [Fact]
    public void RejeitaSegundaSolicitacaoDoMesmoDocumento()
    {
        var repositorio = new InMemorySolicitacaoVendaRepository();
        repositorio.TryAdicionar(Solicitacao("52998224725"));

        Assert.False(repositorio.TryAdicionar(Solicitacao("52998224725")));
    }

    [Fact]
    public void AceitaDocumentosDiferentes()
    {
        var repositorio = new InMemorySolicitacaoVendaRepository();
        repositorio.TryAdicionar(Solicitacao("52998224725"));

        Assert.True(repositorio.TryAdicionar(Solicitacao("11144477735")));
        Assert.True(repositorio.TryAdicionar(Solicitacao("11222333000181")));
    }

    [Fact]
    public void SobConcorrenciaApenasUmaInsercaoVence()
    {
        var repositorio = new InMemorySolicitacaoVendaRepository();
        var sucessos = 0;

        Parallel.For(0, 64, _ =>
        {
            if (repositorio.TryAdicionar(Solicitacao("52998224725")))
            {
                Interlocked.Increment(ref sucessos);
            }
        });

        Assert.Equal(1, sucessos);
    }
}
