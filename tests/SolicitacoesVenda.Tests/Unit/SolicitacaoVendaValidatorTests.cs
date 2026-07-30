using SolicitacoesVenda.Api.Contracts;
using SolicitacoesVenda.Api.Validation;

namespace SolicitacoesVenda.Tests.Unit;

public class SolicitacaoVendaValidatorTests
{
    private static readonly DateOnly Hoje = new(2026, 7, 29);

    private static SolicitacaoVendaRequest RequisicaoValida() => new(
        CpfCliente: "529.982.247-25",
        NomeCliente: "Maria Silva",
        EmailCliente: "maria@exemplo.com",
        DataDesejadaInstalacao: new DateOnly(2026, 9, 15),
        Itens: [new ItemRequest("Roteador Wi-Fi 6", 2, 100.00m)],
        ValorTotal: 200.00m);

    private static IDictionary<string, string[]> Validar(SolicitacaoVendaRequest requisicao) =>
        SolicitacaoVendaValidator.Validate(requisicao, Hoje).ToDictionary();

    [Fact]
    public void RequisicaoValidaNaoProduzViolacoes()
    {
        var resultado = SolicitacaoVendaValidator.Validate(RequisicaoValida(), Hoje);

        Assert.True(resultado.IsValid);
        Assert.Empty(resultado.ToDictionary());
    }

    [Fact]
    public void CpfAusenteEhObrigatorio()
    {
        var erros = Validar(RequisicaoValida() with { CpfCliente = null });

        Assert.Equal(["Campo obrigatório."], erros["cpfCliente"]);
    }

    [Fact]
    public void CpfVazioEhObrigatorio()
    {
        var erros = Validar(RequisicaoValida() with { CpfCliente = "   " });

        Assert.Equal(["Campo obrigatório."], erros["cpfCliente"]);
    }

    [Fact]
    public void CpfInvalidoEhRejeitado()
    {
        var erros = Validar(RequisicaoValida() with { CpfCliente = "529.982.247-26" });

        Assert.Equal(["CPF inválido."], erros["cpfCliente"]);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void NomeAusenteOuVazioEhObrigatorio(string? nome)
    {
        var erros = Validar(RequisicaoValida() with { NomeCliente = nome });

        Assert.Equal(["Campo obrigatório."], erros["nomeCliente"]);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void EmailAusenteOuVazioEhObrigatorio(string? email)
    {
        var erros = Validar(RequisicaoValida() with { EmailCliente = email });

        Assert.Equal(["Campo obrigatório."], erros["emailCliente"]);
    }

    [Theory]
    [InlineData("maria")]
    [InlineData("maria@")]
    [InlineData("@exemplo.com")]
    [InlineData("maria@exemplo")]
    [InlineData("maria@exemplo.")]
    [InlineData("maria @exemplo.com")]
    [InlineData("maria@@exemplo.com")]
    [InlineData("maria\n@exemplo.com")]
    [InlineData("maria@exemplo.com\r\n")]
    [InlineData("maria\t@exemplo.com")]
    [InlineData("maria\v@exemplo.com")]
    [InlineData("maria\f@exemplo.com")]
    [InlineData("maria\u00a0@exemplo.com")]
    public void EmailComFormatoInvalidoEhRejeitado(string email)
    {
        var erros = Validar(RequisicaoValida() with { EmailCliente = email });

        Assert.Equal(["E-mail inválido."], erros["emailCliente"]);
    }

    [Fact]
    public void AgregaViolacoesDeCamposDiferentes()
    {
        var erros = Validar(RequisicaoValida() with
        {
            CpfCliente = "123",
            NomeCliente = null,
            EmailCliente = "maria",
        });

        Assert.Equal(["CPF inválido."], erros["cpfCliente"]);
        Assert.Equal(["Campo obrigatório."], erros["nomeCliente"]);
        Assert.Equal(["E-mail inválido."], erros["emailCliente"]);
        Assert.Equal(3, erros.Count);
    }

    [Fact]
    public void DataAusenteEhObrigatoria()
    {
        var erros = Validar(RequisicaoValida() with { DataDesejadaInstalacao = null });

        Assert.Equal(["Campo obrigatório."], erros["dataDesejadaInstalacao"]);
    }

    [Fact]
    public void ListaDeItensAusenteExigeAoMenosUmItem()
    {
        var erros = Validar(RequisicaoValida() with { Itens = null });

        Assert.Equal(["Informe ao menos um item."], erros["itens"]);
    }

    [Fact]
    public void ListaDeItensVaziaExigeAoMenosUmItem()
    {
        var erros = Validar(RequisicaoValida() with { Itens = [] });

        Assert.Equal(["Informe ao menos um item."], erros["itens"]);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void DescricaoDoItemEhObrigatoria(string? descricao)
    {
        var erros = Validar(RequisicaoValida() with
        {
            Itens = [new ItemRequest(descricao, 2, 100.00m)],
        });

        Assert.Equal(["Campo obrigatório."], erros["itens[0].descricao"]);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(-1)]
    public void QuantidadeDoItemDeveSerMaiorQueZero(int? quantidade)
    {
        var erros = Validar(RequisicaoValida() with
        {
            Itens = [new ItemRequest("Roteador", quantidade, 100.00m)],
        });

        Assert.Equal(
            ["A quantidade deve ser maior que zero."],
            erros["itens[0].quantidade"]);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(-5)]
    public void ValorUnitarioDoItemDeveSerMaiorQueZero(int? valorUnitario)
    {
        var erros = Validar(RequisicaoValida() with
        {
            Itens = [new ItemRequest("Roteador", 2, valorUnitario)],
        });

        Assert.Equal(
            ["O valor unitário deve ser maior que zero."],
            erros["itens[0].valorUnitario"]);
    }

    [Fact]
    public void ViolacaoEmItemUsaOIndiceCorreto()
    {
        var erros = Validar(RequisicaoValida() with
        {
            Itens =
            [
                new ItemRequest("Roteador", 2, 100.00m),
                new ItemRequest("Cabo", 0, 25.00m),
            ],
            ValorTotal = 225.00m,
        });

        Assert.Equal(
            ["A quantidade deve ser maior que zero."],
            erros["itens[1].quantidade"]);
        Assert.Single(erros);
    }

    [Fact]
    public void ItemNuloEhReportadoComoCampoObrigatorio()
    {
        var erros = Validar(RequisicaoValida() with { Itens = [null] });

        Assert.Equal(["Campo obrigatório."], erros["itens[0]"]);
    }

    [Fact]
    public void ItemNuloNaoInterrompeValidacaoDosDemaisItens()
    {
        var erros = Validar(RequisicaoValida() with
        {
            Itens = [null, new ItemRequest("Cabo", 0, 25.00m)],
        });

        Assert.Equal(["Campo obrigatório."], erros["itens[0]"]);
        Assert.Equal(
            ["A quantidade deve ser maior que zero."],
            erros["itens[1].quantidade"]);
    }

    [Fact]
    public void ValorUnitarioAcimaDoLimiteEhRejeitado()
    {
        var erros = Validar(RequisicaoValida() with
        {
            Itens = [new ItemRequest("Roteador", 2, 1_000_000_000.01m)],
        });

        Assert.Equal(
            ["O valor unitário deve estar entre 0,01 e 1.000.000.000,00."],
            erros["itens[0].valorUnitario"]);
    }

    [Fact]
    public void ValorUnitarioNoLimiteEhAceito()
    {
        var resultado = SolicitacaoVendaValidator.Validate(
            RequisicaoValida() with
            {
                Itens = [new ItemRequest("Roteador", 1, 1_000_000_000m)],
                ValorTotal = 1_000_000_000m,
            },
            Hoje);

        Assert.True(resultado.IsValid);
    }

    [Fact]
    public void QuantidadeAcimaDoLimiteEhRejeitada()
    {
        var erros = Validar(RequisicaoValida() with
        {
            Itens = [new ItemRequest("Roteador", 1_000_001, 100.00m)],
        });

        Assert.Equal(
            ["A quantidade deve estar entre 1 e 1.000.000."],
            erros["itens[0].quantidade"]);
    }

    [Fact]
    public void QuantidadeNoLimiteEhAceita()
    {
        var resultado = SolicitacaoVendaValidator.Validate(
            RequisicaoValida() with
            {
                Itens = [new ItemRequest("Roteador", 1_000_000, 1.00m)],
                ValorTotal = 1_000_000m,
            },
            Hoje);

        Assert.True(resultado.IsValid);
    }

    [Fact]
    public void SomaMaximaNaoEstouraODecimal()
    {
        var itens = Enumerable
            .Repeat<ItemRequest?>(new ItemRequest("Roteador", 1_000_000, 1_000_000_000m), 100)
            .ToArray();

        var resultado = SolicitacaoVendaValidator.Validate(
            RequisicaoValida() with { Itens = itens, ValorTotal = 1e17m },
            Hoje);

        Assert.True(resultado.IsValid);
    }

    [Fact]
    public void MaisDeCemItensEhRejeitadoSemErrosPorItem()
    {
        var itens = Enumerable
            .Repeat<ItemRequest?>(new ItemRequest(null, 0, 0m), 101)
            .ToArray();

        var erros = Validar(RequisicaoValida() with { Itens = itens });

        Assert.Equal(["Informe no máximo 100 itens."], erros["itens"]);
        Assert.Single(erros);
    }

    [Fact]
    public void CemItensAindaEhAceito()
    {
        var itens = Enumerable
            .Repeat<ItemRequest?>(new ItemRequest("Cabo", 1, 1.00m), 100)
            .ToArray();

        var resultado = SolicitacaoVendaValidator.Validate(
            RequisicaoValida() with { Itens = itens, ValorTotal = 100.00m },
            Hoje);

        Assert.True(resultado.IsValid);
    }

    [Fact]
    public void NomeAcimaDe200CaracteresEhRejeitado()
    {
        var erros = Validar(RequisicaoValida() with { NomeCliente = new string('a', 201) });

        Assert.Equal(["O nome deve ter no máximo 200 caracteres."], erros["nomeCliente"]);
    }

    [Fact]
    public void NomeCom200CaracteresEhAceito()
    {
        var resultado = SolicitacaoVendaValidator.Validate(
            RequisicaoValida() with { NomeCliente = new string('a', 200) },
            Hoje);

        Assert.True(resultado.IsValid);
    }

    [Fact]
    public void EmailAcimaDe254CaracteresEhRejeitado()
    {
        var email = new string('a', 250) + "@exemplo.com";

        var erros = Validar(RequisicaoValida() with { EmailCliente = email });

        Assert.Equal(["O e-mail deve ter no máximo 254 caracteres."], erros["emailCliente"]);
    }

    [Fact]
    public void DescricaoAcimaDe300CaracteresEhRejeitada()
    {
        var erros = Validar(RequisicaoValida() with
        {
            Itens = [new ItemRequest(new string('a', 301), 2, 100.00m)],
        });

        Assert.Equal(
            ["A descrição deve ter no máximo 300 caracteres."],
            erros["itens[0].descricao"]);
    }

    [Fact]
    public void ValorTotalAusenteEhObrigatorio()
    {
        var erros = Validar(RequisicaoValida() with { ValorTotal = null });

        Assert.Equal(["Campo obrigatório."], erros["valorTotal"]);
    }

    [Fact]
    public void ValorTotalDivergenteEhRejeitado()
    {
        var erros = Validar(RequisicaoValida() with { ValorTotal = 199.99m });

        Assert.Equal(
            ["Não corresponde à soma dos itens (esperado 200,00)."],
            erros["valorTotal"]);
    }

    [Fact]
    public void ValorTotalSomaVariosItens()
    {
        var resultado = SolicitacaoVendaValidator.Validate(
            RequisicaoValida() with
            {
                Itens =
                [
                    new ItemRequest("Roteador", 2, 100.00m),
                    new ItemRequest("Cabo", 3, 16.50m),
                ],
                ValorTotal = 249.50m,
            },
            Hoje);

        Assert.True(resultado.IsValid);
    }

    [Fact]
    public void ValorTotalNaoEhComparadoQuandoAlgumItemEhInvalido()
    {
        var erros = Validar(RequisicaoValida() with
        {
            Itens = [new ItemRequest("Roteador", 0, 100.00m)],
            ValorTotal = 999.00m,
        });

        Assert.False(erros.ContainsKey("valorTotal"));
        Assert.Equal(
            ["A quantidade deve ser maior que zero."],
            erros["itens[0].quantidade"]);
    }

    [Fact]
    public void ValorTotalAusenteEhReportadoMesmoComItemInvalido()
    {
        var erros = Validar(RequisicaoValida() with
        {
            Itens = [new ItemRequest("Roteador", 0, 100.00m)],
            ValorTotal = null,
        });

        Assert.Equal(["Campo obrigatório."], erros["valorTotal"]);
    }

    [Fact]
    public void AgregaViolacoesDeTodasAsRegras()
    {
        var erros = Validar(new SolicitacaoVendaRequest(
            CpfCliente: "111.111.111-11",
            NomeCliente: null,
            EmailCliente: "invalido",
            DataDesejadaInstalacao: Hoje,
            Itens: [],
            ValorTotal: null));

        Assert.Equal(["CPF inválido."], erros["cpfCliente"]);
        Assert.Equal(["Campo obrigatório."], erros["nomeCliente"]);
        Assert.Equal(["E-mail inválido."], erros["emailCliente"]);
        Assert.Equal(
            ["A data de instalação exige ao menos 5 dias úteis de antecedência (a partir de 05/08/2026)."],
            erros["dataDesejadaInstalacao"]);
        Assert.Equal(["Informe ao menos um item."], erros["itens"]);
        Assert.Equal(["Campo obrigatório."], erros["valorTotal"]);
        Assert.Equal(6, erros.Count);
    }

    // Hoje e quarta 29/07/2026. O 5o dia util e quarta 05/08:
    // qui 30 = 1, sex 31 = 2, seg 03 = 3, ter 04 = 4, qua 05 = 5.

    [Fact]
    public void QuintoDiaUtilEhAceito()
    {
        var resultado = SolicitacaoVendaValidator.Validate(
            RequisicaoValida() with { DataDesejadaInstalacao = new DateOnly(2026, 8, 5) },
            Hoje);

        Assert.True(resultado.IsValid);
    }

    [Fact]
    public void QuartoDiaUtilEhRejeitadoPorAntecedencia()
    {
        var erros = Validar(RequisicaoValida() with
        {
            DataDesejadaInstalacao = new DateOnly(2026, 8, 4),
        });

        Assert.Equal(
            ["A data de instalação exige ao menos 5 dias úteis de antecedência (a partir de 05/08/2026)."],
            erros["dataDesejadaInstalacao"]);
    }

    [Theory]
    [InlineData("2026-07-28")]  // ontem
    [InlineData("2026-07-29")]  // hoje
    [InlineData("2026-07-30")]  // amanha
    public void DataSemAntecedenciaSuficienteEhRejeitada(string data)
    {
        var erros = Validar(RequisicaoValida() with
        {
            DataDesejadaInstalacao = DateOnly.Parse(data),
        });

        Assert.Contains(
            "A data de instalação exige ao menos 5 dias úteis de antecedência (a partir de 05/08/2026).",
            erros["dataDesejadaInstalacao"]);
    }

    [Fact]
    public void SabadoComAntecedenciaSuficienteEhRejeitadoPorNaoSerDiaUtil()
    {
        var erros = Validar(RequisicaoValida() with
        {
            DataDesejadaInstalacao = new DateOnly(2026, 8, 8),  // sabado, bem depois do 5o dia util
        });

        Assert.Equal(
            ["A data de instalação deve cair em um dia útil."],
            erros["dataDesejadaInstalacao"]);
    }

    [Fact]
    public void DomingoComAntecedenciaSuficienteEhRejeitado()
    {
        var erros = Validar(RequisicaoValida() with
        {
            DataDesejadaInstalacao = new DateOnly(2026, 8, 9),  // domingo
        });

        Assert.Equal(
            ["A data de instalação deve cair em um dia útil."],
            erros["dataDesejadaInstalacao"]);
    }

    [Fact]
    public void SabadoCedoDemaisReportaAsDuasViolacoes()
    {
        var erros = Validar(RequisicaoValida() with
        {
            DataDesejadaInstalacao = new DateOnly(2026, 8, 1),  // sabado E antes do 5o dia util
        });

        Assert.Equal(
            [
                "A data de instalação deve cair em um dia útil.",
                "A data de instalação exige ao menos 5 dias úteis de antecedência (a partir de 05/08/2026).",
            ],
            erros["dataDesejadaInstalacao"]);
    }
}
