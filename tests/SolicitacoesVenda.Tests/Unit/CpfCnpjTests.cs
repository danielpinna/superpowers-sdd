using SolicitacoesVenda.Api.Validation;

namespace SolicitacoesVenda.Tests.Unit;

public class CpfCnpjTests
{
    [Theory]
    [InlineData("52998224725")]
    [InlineData("11144477735")]
    [InlineData("11222333000181")]
    public void AceitaDocumentosValidos(string digitos)
    {
        Assert.True(CpfCnpj.EhValido(digitos));
    }

    [Theory]
    [InlineData("52998224726")]      // CPF com digito verificador errado
    [InlineData("52998224735")]      // CPF com o primeiro DV errado
    [InlineData("11222333000182")]   // CNPJ com digito verificador errado
    [InlineData("11222333000191")]   // CNPJ com o primeiro DV errado
    public void RejeitaDigitoVerificadorIncorreto(string digitos)
    {
        Assert.False(CpfCnpj.EhValido(digitos));
    }

    [Theory]
    [InlineData("00000000000")]
    [InlineData("11111111111")]
    [InlineData("99999999999")]
    [InlineData("00000000000000")]
    [InlineData("11111111111111")]
    public void RejeitaSequenciasDeDigitosRepetidos(string digitos)
    {
        Assert.False(CpfCnpj.EhValido(digitos));
    }

    [Theory]
    [InlineData("5299822472")]         // 10 digitos
    [InlineData("529982247251")]       // 12 digitos
    [InlineData("112223330001812")]    // 15 digitos
    public void RejeitaComprimentoInvalido(string digitos)
    {
        Assert.False(CpfCnpj.EhValido(digitos));
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("5299822472a")]        // 11 caracteres, um deles nao e digito
    [InlineData("529.982.247-25")]     // mascara nao e responsabilidade deste tipo
    public void RejeitaEntradaQueNaoSejaSomenteDigitos(string? valor)
    {
        Assert.False(CpfCnpj.EhValido(valor));
    }
}
