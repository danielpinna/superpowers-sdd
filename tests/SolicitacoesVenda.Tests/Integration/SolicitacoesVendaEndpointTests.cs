using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace SolicitacoesVenda.Tests.Integration;

public class SolicitacoesVendaEndpointTests
{
    private const string Rota = "/api/solicitacoes-venda";

    private static object CorpoValido(
        string documento = "529.982.247-25",
        string? data = null,
        object[]? itens = null,
        decimal valorTotal = 200.00m) => new
        {
            documentoCliente = documento,
            nomeCliente = "Maria Silva",
            emailCliente = "maria@exemplo.com",
            dataDesejadaInstalacao = data ?? "2026-09-15",
            itens = itens ?? [new { descricao = "Roteador Wi-Fi 6", quantidade = 2, valorUnitario = 100.00m }],
            valorTotal,
        };

    private static async Task<JsonDocument> LerJsonAsync(HttpResponseMessage resposta) =>
        JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());

    [Fact]
    public async Task RegistraSolicitacaoValidaComStatus201()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        var resposta = await client.PostAsJsonAsync(Rota, CorpoValido());

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);

        using var corpo = await LerJsonAsync(resposta);
        var raiz = corpo.RootElement;

        Assert.NotEqual(Guid.Empty, raiz.GetProperty("id").GetGuid());
        Assert.Equal("52998224725", raiz.GetProperty("documentoCliente").GetString());
        Assert.Equal("Maria Silva", raiz.GetProperty("nomeCliente").GetString());
        Assert.Equal("maria@exemplo.com", raiz.GetProperty("emailCliente").GetString());
        Assert.Equal("2026-09-15", raiz.GetProperty("dataDesejadaInstalacao").GetString());
        Assert.Equal(200.00m, raiz.GetProperty("valorTotal").GetDecimal());
        Assert.Equal(1, raiz.GetProperty("itens").GetArrayLength());
    }

    [Fact]
    public async Task RespostaDeSucessoNaoTrazHeaderLocation()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        var resposta = await client.PostAsJsonAsync(Rota, CorpoValido());

        Assert.Null(resposta.Headers.Location);
    }

    [Fact]
    public async Task RejeitaDocumentoInvalidoComStatus400()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        var resposta = await client.PostAsJsonAsync(
            Rota, CorpoValido(documento: "529.982.247-26"));

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Equal("application/problem+json", resposta.Content.Headers.ContentType?.MediaType);

        using var corpo = await LerJsonAsync(resposta);
        Assert.Equal("Solicitação inválida", corpo.RootElement.GetProperty("title").GetString());
        Assert.Equal(
            "CPF inválido.",
            corpo.RootElement
                .GetProperty("errors")
                .GetProperty("documentoCliente")[0]
                .GetString());
    }

    [Theory]
    [InlineData("2026-07-28")]  // passado
    [InlineData("2026-07-29")]  // hoje
    public async Task RejeitaDataNaoFuturaComStatus400(string data)
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        var resposta = await client.PostAsJsonAsync(Rota, CorpoValido(data: data));

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);

        using var corpo = await LerJsonAsync(resposta);
        Assert.Equal(
            "A data desejada de instalação deve ser futura.",
            corpo.RootElement
                .GetProperty("errors")
                .GetProperty("dataDesejadaInstalacao")[0]
                .GetString());
    }

    [Fact]
    public async Task RejeitaValorTotalDivergenteComStatus400()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        var resposta = await client.PostAsJsonAsync(Rota, CorpoValido(valorTotal: 150.00m));

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);

        using var corpo = await LerJsonAsync(resposta);
        Assert.Equal(
            "Não corresponde à soma dos itens (esperado 200,00).",
            corpo.RootElement.GetProperty("errors").GetProperty("valorTotal")[0].GetString());
    }

    [Fact]
    public async Task RejeitaListaDeItensVaziaComStatus400()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        var resposta = await client.PostAsJsonAsync(Rota, CorpoValido(itens: []));

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);

        using var corpo = await LerJsonAsync(resposta);
        Assert.Equal(
            "Informe ao menos um item.",
            corpo.RootElement.GetProperty("errors").GetProperty("itens")[0].GetString());
    }

    [Fact]
    public async Task RejeitaCorpoVazioReportandoTodosOsCamposObrigatorios()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        var resposta = await client.PostAsJsonAsync(Rota, new { });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);

        using var corpo = await LerJsonAsync(resposta);
        var erros = corpo.RootElement.GetProperty("errors");

        Assert.Equal("Campo obrigatório.", erros.GetProperty("documentoCliente")[0].GetString());
        Assert.Equal("Campo obrigatório.", erros.GetProperty("nomeCliente")[0].GetString());
        Assert.Equal("Campo obrigatório.", erros.GetProperty("emailCliente")[0].GetString());
        Assert.Equal("Campo obrigatório.", erros.GetProperty("dataDesejadaInstalacao")[0].GetString());
        Assert.Equal("Informe ao menos um item.", erros.GetProperty("itens")[0].GetString());
        Assert.Equal("Campo obrigatório.", erros.GetProperty("valorTotal")[0].GetString());
    }

    [Theory]
    [InlineData("{ \"documentoCliente\": ")]                       // corpo truncado
    [InlineData("{ \"dataDesejadaInstalacao\": \"nao-e-data\" }")]  // valor nao parseavel
    public async Task RejeitaJsonMalformadoComStatus400(string json)
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        using var conteudo = new StringContent(json, Encoding.UTF8, "application/json");

        var resposta = await client.PostAsync(Rota, conteudo);

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Equal("application/problem+json", resposta.Content.Headers.ContentType?.MediaType);

        var texto = await resposta.Content.ReadAsStringAsync();
        Assert.DoesNotContain("exception", texto, StringComparison.OrdinalIgnoreCase);

        using var corpo = JsonDocument.Parse(texto);
        Assert.Equal("Solicitação inválida", corpo.RootElement.GetProperty("title").GetString());
        Assert.Equal(400, corpo.RootElement.GetProperty("status").GetInt32());
        Assert.Equal(
            "Não foi possível ler o corpo da requisição. Verifique se o JSON está bem formado e se os valores têm o tipo esperado.",
            corpo.RootElement.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task ValorTotalEhArmazenadoArredondadoEmDuasCasas()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        var resposta = await client.PostAsJsonAsync(Rota, CorpoValido(valorTotal: 200.004m));

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);

        using var corpo = await LerJsonAsync(resposta);
        Assert.Equal(200.00m, corpo.RootElement.GetProperty("valorTotal").GetDecimal());
    }

    /// <summary>
    /// 2026-07-29T02:00:00Z ainda e 28/07 as 23h em Sao Paulo, entao 2026-07-29
    /// e um dia futuro para o vendedor brasileiro e deve ser aceito.
    /// </summary>
    [Fact]
    public async Task HojeSegueOCalendarioDeSaoPauloENaoOUtc()
    {
        using var factory = new ApiFactory(new DateTimeOffset(2026, 7, 29, 2, 0, 0, TimeSpan.Zero));
        using var client = factory.CreateClient();

        var resposta = await client.PostAsJsonAsync(Rota, CorpoValido(data: "2026-07-29"));

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
    }

    [Fact]
    public async Task RejeitaSolicitacaoDuplicadaComStatus409()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        var primeira = await client.PostAsJsonAsync(Rota, CorpoValido());
        Assert.Equal(HttpStatusCode.Created, primeira.StatusCode);

        var segunda = await client.PostAsJsonAsync(Rota, CorpoValido());

        Assert.Equal(HttpStatusCode.Conflict, segunda.StatusCode);
        Assert.Equal("application/problem+json", segunda.Content.Headers.ContentType?.MediaType);

        using var corpo = await LerJsonAsync(segunda);
        Assert.Equal("Solicitação duplicada", corpo.RootElement.GetProperty("title").GetString());
        Assert.Equal(
            "Já existe uma solicitação de venda para o documento 52998224725.",
            corpo.RootElement.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task DetectaDuplicidadeMesmoComMascaraDiferente()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        await client.PostAsJsonAsync(Rota, CorpoValido(documento: "529.982.247-25"));

        var segunda = await client.PostAsJsonAsync(Rota, CorpoValido(documento: "52998224725"));

        Assert.Equal(HttpStatusCode.Conflict, segunda.StatusCode);
    }

    [Fact]
    public async Task AceitaSolicitacoesDeDocumentosDiferentes()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        var cpf = await client.PostAsJsonAsync(Rota, CorpoValido(documento: "529.982.247-25"));
        var outroCpf = await client.PostAsJsonAsync(Rota, CorpoValido(documento: "111.444.777-35"));

        Assert.Equal(HttpStatusCode.Created, cpf.StatusCode);
        Assert.Equal(HttpStatusCode.Created, outroCpf.StatusCode);
    }

    [Fact]
    public async Task RejeitaCnpjComStatus400()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        var resposta = await client.PostAsJsonAsync(
            Rota, CorpoValido(documento: "11.222.333/0001-81"));

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);

        using var corpo = await LerJsonAsync(resposta);
        Assert.Equal(
            "CPF inválido.",
            corpo.RootElement
                .GetProperty("errors")
                .GetProperty("documentoCliente")[0]
                .GetString());
    }

    [Fact]
    public async Task DocumentoInvalidoRetorna400MesmoQuandoJaExisteSolicitacao()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        await client.PostAsJsonAsync(Rota, CorpoValido(documento: "529.982.247-25"));

        var resposta = await client.PostAsJsonAsync(Rota, CorpoValido(documento: "529.982.247-2"));

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }
}
