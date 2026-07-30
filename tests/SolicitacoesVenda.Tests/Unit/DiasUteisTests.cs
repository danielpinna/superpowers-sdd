using SolicitacoesVenda.Api.Domain;

namespace SolicitacoesVenda.Tests.Unit;

public class DiasUteisTests
{
    [Theory]
    [InlineData("2026-07-27")]  // segunda
    [InlineData("2026-07-28")]  // terca
    [InlineData("2026-07-29")]  // quarta
    [InlineData("2026-07-30")]  // quinta
    [InlineData("2026-07-31")]  // sexta
    public void SegundaASextaSaoDiasUteis(string data)
    {
        Assert.True(DiasUteis.EhDiaUtil(DateOnly.Parse(data)));
    }

    [Theory]
    [InlineData("2026-08-01")]  // sabado
    [InlineData("2026-08-02")]  // domingo
    public void FimDeSemanaNaoEhDiaUtil(string data)
    {
        Assert.False(DiasUteis.EhDiaUtil(DateOnly.Parse(data)));
    }

    [Theory]
    // inicio,      quantidade, esperado
    [InlineData("2026-07-29", 5, "2026-08-05")]  // quarta -> quarta seguinte
    [InlineData("2026-07-27", 5, "2026-08-03")]  // segunda -> segunda seguinte
    [InlineData("2026-07-31", 5, "2026-08-07")]  // sexta + 5 cai na sexta seguinte, atravessando um fim de semana
    [InlineData("2026-08-01", 5, "2026-08-07")]  // sabado
    [InlineData("2026-08-02", 5, "2026-08-07")]  // domingo
    [InlineData("2026-07-31", 1, "2026-08-03")]  // sexta + 1 cai na segunda
    [InlineData("2026-07-30", 2, "2026-08-03")]  // atravessa a virada de mes
    [InlineData("2026-12-31", 2, "2027-01-04")]  // virada de ano: 01/01 e feriado e conta como dia util
    public void AdicionarAvancaSomenteDiasUteis(string inicio, int quantidade, string esperado)
    {
        var resultado = DiasUteis.Adicionar(DateOnly.Parse(inicio), quantidade);

        Assert.Equal(DateOnly.Parse(esperado), resultado);
    }

    [Theory]
    [InlineData("2026-07-29")]  // dia util
    [InlineData("2026-08-01")]  // sabado: zero dias nao move nem para o dia util seguinte
    public void AdicionarZeroDevolveAMesmaData(string data)
    {
        var original = DateOnly.Parse(data);

        Assert.Equal(original, DiasUteis.Adicionar(original, 0));
    }

    [Fact]
    public void AdicionarQuantidadeNegativaLanca()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => DiasUteis.Adicionar(new DateOnly(2026, 7, 29), -1));
    }
}
