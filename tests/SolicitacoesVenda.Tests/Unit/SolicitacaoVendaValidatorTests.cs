using SolicitacoesVenda.Api.Contracts;
using SolicitacoesVenda.Api.Validation;

namespace SolicitacoesVenda.Tests.Unit;

public class SolicitacaoVendaValidatorTests
{
    private static readonly DateOnly Hoje = new(2026, 7, 29);

    private static SolicitacaoVendaRequest RequisicaoValida() => new(
        DocumentoCliente: "529.982.247-25",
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
    public void DocumentoAusenteEhObrigatorio()
    {
        var erros = Validar(RequisicaoValida() with { DocumentoCliente = null });

        Assert.Equal(["Campo obrigatório."], erros["documentoCliente"]);
    }

    [Fact]
    public void DocumentoVazioEhObrigatorio()
    {
        var erros = Validar(RequisicaoValida() with { DocumentoCliente = "   " });

        Assert.Equal(["Campo obrigatório."], erros["documentoCliente"]);
    }

    [Fact]
    public void DocumentoInvalidoEhRejeitado()
    {
        var erros = Validar(RequisicaoValida() with { DocumentoCliente = "529.982.247-26" });

        Assert.Equal(["CPF ou CNPJ inválido."], erros["documentoCliente"]);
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
            DocumentoCliente = "123",
            NomeCliente = null,
            EmailCliente = "maria",
        });

        Assert.Equal(["CPF ou CNPJ inválido."], erros["documentoCliente"]);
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
    public void DataNoPassadoEhRejeitada()
    {
        var erros = Validar(RequisicaoValida() with
        {
            DataDesejadaInstalacao = Hoje.AddDays(-1),
        });

        Assert.Equal(
            ["A data desejada de instalação deve ser futura."],
            erros["dataDesejadaInstalacao"]);
    }

    [Fact]
    public void DataDeHojeEhRejeitada()
    {
        var erros = Validar(RequisicaoValida() with { DataDesejadaInstalacao = Hoje });

        Assert.Equal(
            ["A data desejada de instalação deve ser futura."],
            erros["dataDesejadaInstalacao"]);
    }

    [Fact]
    public void DataDeAmanhaEhAceita()
    {
        var resultado = SolicitacaoVendaValidator.Validate(
            RequisicaoValida() with { DataDesejadaInstalacao = Hoje.AddDays(1) },
            Hoje);

        Assert.True(resultado.IsValid);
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
            DocumentoCliente: "111.111.111-11",
            NomeCliente: null,
            EmailCliente: "invalido",
            DataDesejadaInstalacao: Hoje,
            Itens: [],
            ValorTotal: null));

        Assert.Equal(["CPF ou CNPJ inválido."], erros["documentoCliente"]);
        Assert.Equal(["Campo obrigatório."], erros["nomeCliente"]);
        Assert.Equal(["E-mail inválido."], erros["emailCliente"]);
        Assert.Equal(
            ["A data desejada de instalação deve ser futura."],
            erros["dataDesejadaInstalacao"]);
        Assert.Equal(["Informe ao menos um item."], erros["itens"]);
        Assert.Equal(["Campo obrigatório."], erros["valorTotal"]);
        Assert.Equal(6, erros.Count);
    }
}
