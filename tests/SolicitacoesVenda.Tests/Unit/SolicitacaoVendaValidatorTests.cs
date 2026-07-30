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
}
