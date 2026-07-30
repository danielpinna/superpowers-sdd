using SolicitacoesVenda.Api.Domain;

namespace SolicitacoesVenda.Tests.Unit;

public class CpfTests
{
    [Theory]
    [InlineData("529.982.247-25", "52998224725")]
    [InlineData("52998224725", "52998224725")]
    [InlineData("  529 982 247 25  ", "52998224725")]
    public void NormalizarRemoveTudoQueNaoEhDigito(string entrada, string esperado)
    {
        Assert.Equal(esperado, Cpf.Normalizar(entrada));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("abc")]
    public void NormalizarRetornaVazioQuandoNaoHaDigitos(string? entrada)
    {
        Assert.Equal(string.Empty, Cpf.Normalizar(entrada));
    }

    [Theory]
    [InlineData("52998224725")]
    [InlineData("529.982.247-25")]
    [InlineData("11144477735")]
    [InlineData("111.444.777-35")]
    public void AceitaCpfValidoComOuSemMascara(string valor)
    {
        Assert.True(Cpf.EhValido(valor));
    }

    [Theory]
    [InlineData("52998224726")]   // segundo digito verificador errado
    [InlineData("52998224735")]   // primeiro digito verificador errado
    [InlineData("11144477736")]
    public void RejeitaDigitoVerificadorIncorreto(string valor)
    {
        Assert.False(Cpf.EhValido(valor));
    }

    [Theory]
    [InlineData("00000000000")]
    [InlineData("11111111111")]
    [InlineData("99999999999")]
    public void RejeitaSequenciasDeDigitosRepetidos(string valor)
    {
        Assert.False(Cpf.EhValido(valor));
    }

    /// <summary>
    /// Regressao da mudanca de 2026-07-30: este CNPJ tem digitos verificadores
    /// corretos e era aceito pela versao anterior.
    /// </summary>
    [Theory]
    [InlineData("11222333000181")]
    [InlineData("11.222.333/0001-81")]
    public void RejeitaCnpjAindaQueMatematicamenteValido(string valor)
    {
        Assert.False(Cpf.EhValido(valor));
    }

    [Theory]
    [InlineData("5299822472")]     // 10 digitos
    [InlineData("529982247251")]   // 12 digitos
    [InlineData("529982247251234")]   // 15 digitos
    [InlineData("5299822472a")]       // 10 digitos apos normalizar
    [InlineData("")]
    [InlineData(null)]
    [InlineData("abc")]
    public void RejeitaComprimentoInvalido(string? valor)
    {
        Assert.False(Cpf.EhValido(valor));
    }

    [Fact]
    public void MascararEscondeOsTresPrimeirosDigitosEOsDoisVerificadores()
    {
        Assert.Equal("***.982.247-**", Cpf.Mascarar("52998224725"));
    }

    [Theory]
    [InlineData("5299822472")]      // 10 digitos
    [InlineData("529982247251")]    // 12 digitos
    [InlineData("")]
    public void MascararDevolveOValorInalteradoQuandoNaoTem11Digitos(string valor)
    {
        Assert.Equal(valor, Cpf.Mascarar(valor));
    }
}
