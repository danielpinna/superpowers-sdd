using SolicitacoesVenda.Api.Domain;

namespace SolicitacoesVenda.Tests.Unit;

public class DocumentoTests
{
    [Theory]
    [InlineData("529.982.247-25", "52998224725")]
    [InlineData("52998224725", "52998224725")]
    [InlineData("11.222.333/0001-81", "11222333000181")]
    [InlineData("  529 982 247 25  ", "52998224725")]
    public void NormalizarRemoveTudoQueNaoEhDigito(string entrada, string esperado)
    {
        Assert.Equal(esperado, Documento.Normalizar(entrada));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("abc")]
    public void NormalizarRetornaVazioQuandoNaoHaDigitos(string? entrada)
    {
        Assert.Equal(string.Empty, Documento.Normalizar(entrada));
    }

    [Theory]
    [InlineData("529.982.247-25")]
    [InlineData("11.222.333/0001-81")]
    public void EhValidoAceitaDocumentoComMascara(string entrada)
    {
        Assert.True(Documento.EhValido(entrada));
    }

    [Theory]
    [InlineData("529.982.247-26")]
    [InlineData(null)]
    [InlineData("")]
    public void EhValidoRejeitaDocumentoInvalido(string? entrada)
    {
        Assert.False(Documento.EhValido(entrada));
    }
}
