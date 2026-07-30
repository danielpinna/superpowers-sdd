using System.Net;
using System.Text;

namespace SolicitacoesVenda.Tests.Integration;

/// <summary>
/// Corpos JSON escritos a mao — inclusive malformados, gigantes ou com tipos
/// trocados. Nenhuma entrada, por pior que seja, pode virar 5xx nem vazar
/// detalhes de excecao para o cliente.
/// </summary>
public class EntradaHostilTests
{
    private const string Rota = "/api/solicitacoes-venda";

    public static TheoryData<string, string> CorposHostis()
    {
        var itensDemais = string.Join(
            ",",
            Enumerable.Repeat(
                "{\"descricao\":\"x\",\"quantidade\":1,\"valorUnitario\":1.00}",
                1000));

        return new TheoryData<string, string>
        {
            { "item nulo", Corpo("\"itens\":[null]") },
            {
                "valorUnitario estourando decimal",
                Corpo("\"itens\":[{\"descricao\":\"x\",\"quantidade\":2,"
                    + "\"valorUnitario\":79228162514264337593543950335}]")
            },
            {
                "quantidade acima de int.MaxValue",
                Corpo("\"itens\":[{\"descricao\":\"x\",\"quantidade\":99999999999,"
                    + "\"valorUnitario\":1.00}]")
            },
            { "mil itens", Corpo($"\"itens\":[{itensDemais}]") },
            { "nome gigante", Corpo("\"nomeCliente\":\"" + new string('a', 100_000) + "\"") },
            { "data nao parseavel", Corpo("\"dataDesejadaInstalacao\":\"nao-e-data\"") },
            { "valorTotal textual", Corpo("\"valorTotal\":\"abc\"") },
            { "corpo truncado", "{ \"documentoCliente\": " },
            { "itens como objeto", Corpo("\"itens\":{}") },
            { "corpo vazio", string.Empty },
        };
    }

    /// <summary>
    /// Monta um corpo valido e sobrescreve um trecho com o fragmento hostil.
    /// O fragmento vem por ultimo: System.Text.Json usa a ultima ocorrencia da
    /// propriedade, entao ele vence o valor valido.
    /// </summary>
    private static string Corpo(string fragmentoHostil) =>
        """
        {
          "documentoCliente": "529.982.247-25",
          "nomeCliente": "Maria Silva",
          "emailCliente": "maria@exemplo.com",
          "dataDesejadaInstalacao": "2026-09-15",
          "itens": [{ "descricao": "Roteador", "quantidade": 2, "valorUnitario": 100.00 }],
          "valorTotal": 200.00,
        """
        + fragmentoHostil
        + "}";

    [Theory]
    [MemberData(nameof(CorposHostis))]
    public async Task CorpoHostilNaoProduz5xxNemVazaExcecao(string cenario, string json)
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        using var conteudo = new StringContent(json, Encoding.UTF8, "application/json");
        var resposta = await client.PostAsync(Rota, conteudo);
        var corpo = await resposta.Content.ReadAsStringAsync();

        Assert.False(
            (int)resposta.StatusCode >= 500,
            $"{cenario}: esperava < 500, veio {(int)resposta.StatusCode}. Corpo: {corpo}");

        Assert.True(
            resposta.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Conflict,
            $"{cenario}: esperava 400 ou 409, veio {(int)resposta.StatusCode}. Corpo: {corpo}");

        Assert.DoesNotContain("exception", corpo, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("stackTrace", corpo, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("   at ", corpo, StringComparison.Ordinal);
    }
}
