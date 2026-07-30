# API de Solicitações de Venda — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Entregar `POST /api/solicitacoes-venda` em .NET 10, com validação completa da solicitação, bloqueio de duplicidade por documento, armazenamento em memória e testes automatizados unitários e de integração.

**Architecture:** Minimal API em projeto único (`src/SolicitacoesVenda.Api`) com pastas separando Contracts (DTOs de entrada/saída), Domain (entidades), Validation (CPF/CNPJ e regras de negócio) e Storage (repositório em memória). O endpoint apenas orquestra: valida, constrói a entidade, tenta gravar e traduz o resultado para HTTP. Um projeto de testes (`tests/SolicitacoesVenda.Tests`) cobre as unidades isoladamente e o endpoint via HTTP real.

**Tech Stack:** .NET 10, ASP.NET Core Minimal API, xUnit, `Microsoft.AspNetCore.Mvc.Testing`. Nenhuma dependência externa de runtime.

**Spec:** `docs/superpowers/specs/2026-07-29-solicitacoes-venda-design.md`

## Global Constraints

- `net10.0` como target framework em ambos os projetos. SDK disponível: 10.0.302.
- `<Nullable>enable</Nullable>` e `<ImplicitUsings>enable</ImplicitUsings>` em ambos os projetos.
- **Zero pacotes NuGet no projeto de API.** Só o que vem do `Microsoft.NET.Sdk.Web`.
- Dinheiro é sempre `decimal`. `double` e `float` são proibidos no código de produção.
- Datas de instalação são `DateOnly`. A data de "hoje" vem **exclusivamente** de um `TimeProvider` injetado — `DateTime.Now`, `DateTime.Today` e `DateTime.UtcNow` são proibidos no código de produção.
- Mensagens de erro em português, exatamente como escritas neste plano (os testes comparam string literal).
- Chaves de erro em camelCase, iguais aos nomes dos campos JSON. Erros de item usam índice: `itens[0].quantidade`.
- Nomes de tipos, métodos e namespaces em português quando representam domínio (`SolicitacaoVenda`, `EhValido`), sem acentos nem cedilha em identificadores.
- Commits em português, prefixo convencional (`feat:`, `test:`, `chore:`).
- Todo commit roda `dotnet test` verde antes de ser feito.

## File Structure

| Arquivo | Responsabilidade |
|---|---|
| `sdd-super.sln` | Agrega os dois projetos |
| `src/SolicitacoesVenda.Api/SolicitacoesVenda.Api.csproj` | Projeto web |
| `src/SolicitacoesVenda.Api/Program.cs` | Composition root: registra serviços, mapeia endpoints |
| `src/SolicitacoesVenda.Api/Contracts/SolicitacaoVendaRequest.cs` | DTO de entrada, propriedades anuláveis |
| `src/SolicitacoesVenda.Api/Contracts/ItemRequest.cs` | DTO de item de entrada |
| `src/SolicitacoesVenda.Api/Contracts/SolicitacaoVendaResponse.cs` | DTOs de saída (solicitação e item) |
| `src/SolicitacoesVenda.Api/Domain/ItemSolicitacao.cs` | Item já validado |
| `src/SolicitacoesVenda.Api/Domain/SolicitacaoVenda.cs` | Entidade já validada |
| `src/SolicitacoesVenda.Api/Domain/Documento.cs` | Normalização do documento — única fonte |
| `src/SolicitacoesVenda.Api/Validation/CpfCnpj.cs` | Dígitos verificadores de CPF e CNPJ, função pura |
| `src/SolicitacoesVenda.Api/Validation/ValidationResult.cs` | Acumula violações por campo |
| `src/SolicitacoesVenda.Api/Validation/SolicitacaoVendaValidator.cs` | Regras de negócio da solicitação |
| `src/SolicitacoesVenda.Api/Storage/ISolicitacaoVendaRepository.cs` | Contrato de persistência |
| `src/SolicitacoesVenda.Api/Storage/InMemorySolicitacaoVendaRepository.cs` | Implementação em memória, insert atômico |
| `src/SolicitacoesVenda.Api/Endpoints/SolicitacoesVendaEndpoints.cs` | Rota e tradução para HTTP |
| `tests/SolicitacoesVenda.Tests/SolicitacoesVenda.Tests.csproj` | Projeto de testes |
| `tests/SolicitacoesVenda.Tests/Unit/CpfCnpjTests.cs` | Testes de CPF/CNPJ |
| `tests/SolicitacoesVenda.Tests/Unit/DocumentoTests.cs` | Testes de normalização |
| `tests/SolicitacoesVenda.Tests/Unit/SolicitacaoVendaValidatorTests.cs` | Testes das regras |
| `tests/SolicitacoesVenda.Tests/Unit/InMemorySolicitacaoVendaRepositoryTests.cs` | Testes do repositório |
| `tests/SolicitacoesVenda.Tests/Integration/FixedTimeProvider.cs` | `TimeProvider` de relógio fixo |
| `tests/SolicitacoesVenda.Tests/Integration/ApiFactory.cs` | `WebApplicationFactory` com relógio fixo |
| `tests/SolicitacoesVenda.Tests/Integration/SolicitacoesVendaEndpointTests.cs` | Testes HTTP do endpoint |

## Documentos de teste (use exatamente estes)

Verificados manualmente contra os algoritmos de dígito verificador:

| Valor | Tipo | Situação |
|---|---|---|
| `52998224725` / `529.982.247-25` | CPF | **válido** |
| `11144477735` / `111.444.777-35` | CPF | **válido** (segundo cliente) |
| `52998224726` | CPF | inválido (2º dígito verificador errado) |
| `11222333000181` / `11.222.333/0001-81` | CNPJ | **válido** |
| `11222333000182` | CNPJ | inválido (2º dígito verificador errado) |
| `11111111111` | CPF | inválido (dígitos repetidos) |
| `00000000000000` | CNPJ | inválido (dígitos repetidos) |

---

### Task 1: Scaffold da solução e do pipeline de testes

**Files:**
- Create: `sdd-super.sln`
- Create: `src/SolicitacoesVenda.Api/SolicitacoesVenda.Api.csproj`
- Create: `src/SolicitacoesVenda.Api/Program.cs`
- Create: `tests/SolicitacoesVenda.Tests/SolicitacoesVenda.Tests.csproj`
- Create: `tests/SolicitacoesVenda.Tests/Unit/ScaffoldTests.cs`
- Create: `.gitignore`

**Interfaces:**
- Consumes: nada.
- Produces: solução compilável com `dotnet test` funcionando; `public partial class Program` acessível ao projeto de testes.

- [ ] **Step 1: Criar a solução e os dois projetos**

```bash
cd /c/projetcs/study/sdd-super
dotnet new sln --name sdd-super
dotnet new web --name SolicitacoesVenda.Api --output src/SolicitacoesVenda.Api --framework net10.0
dotnet new xunit --name SolicitacoesVenda.Tests --output tests/SolicitacoesVenda.Tests --framework net10.0
dotnet sln add src/SolicitacoesVenda.Api/SolicitacoesVenda.Api.csproj
dotnet sln add tests/SolicitacoesVenda.Tests/SolicitacoesVenda.Tests.csproj
```

- [ ] **Step 2: Referenciar a API e adicionar o pacote de teste de integração**

```bash
dotnet add tests/SolicitacoesVenda.Tests/SolicitacoesVenda.Tests.csproj \
  reference src/SolicitacoesVenda.Api/SolicitacoesVenda.Api.csproj
dotnet add tests/SolicitacoesVenda.Tests/SolicitacoesVenda.Tests.csproj \
  package Microsoft.AspNetCore.Mvc.Testing
```

- [ ] **Step 3: Criar o `.gitignore`**

Arquivo `.gitignore` na raiz:

```gitignore
bin/
obj/
*.user
.vs/
[Tt]est[Rr]esults/
```

- [ ] **Step 4: Substituir o `Program.cs` gerado pelo template**

Arquivo `src/SolicitacoesVenda.Api/Program.cs` — o template gera um `MapGet("/")` de exemplo; remova-o. O `public partial class Program` no final é o que permite `WebApplicationFactory<Program>` enxergar a classe gerada pelos top-level statements.

```csharp
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddSingleton(TimeProvider.System);

var app = builder.Build();

app.Run();

public partial class Program;
```

- [ ] **Step 5: Escrever um teste de scaffold que falha**

Arquivo `tests/SolicitacoesVenda.Tests/Unit/ScaffoldTests.cs`. Este teste existe só para provar que o pipeline roda; ele será removido na Task 2.

```csharp
namespace SolicitacoesVenda.Tests.Unit;

public class ScaffoldTests
{
    [Fact]
    public void PipelineDeTestesEstaFuncionando()
    {
        Assert.Equal(2, 1 + 1);
    }
}
```

- [ ] **Step 6: Rodar a suíte**

Run: `dotnet test`
Expected: PASS, 1 teste. Se falhar por causa do arquivo `UnitTest1.cs` gerado pelo template, apague `tests/SolicitacoesVenda.Tests/UnitTest1.cs` e rode de novo.

- [ ] **Step 7: Commit**

```bash
git add .gitignore sdd-super.sln src tests
git commit -m "chore: scaffold da solucao com projeto de API e de testes"
```

---

### Task 2: Documento e validação de CPF/CNPJ

**Files:**
- Create: `src/SolicitacoesVenda.Api/Validation/CpfCnpj.cs`
- Create: `src/SolicitacoesVenda.Api/Domain/Documento.cs`
- Test: `tests/SolicitacoesVenda.Tests/Unit/CpfCnpjTests.cs`
- Test: `tests/SolicitacoesVenda.Tests/Unit/DocumentoTests.cs`
- Delete: `tests/SolicitacoesVenda.Tests/Unit/ScaffoldTests.cs`

**Interfaces:**
- Consumes: nada.
- Produces:
  - `static bool SolicitacoesVenda.Api.Validation.CpfCnpj.EhValido(string? digitos)` — recebe uma string que já deve conter apenas dígitos; retorna `false` para qualquer outra coisa.
  - `static string SolicitacoesVenda.Api.Domain.Documento.Normalizar(string? valor)` — remove tudo que não é dígito ASCII; `null` vira `string.Empty`.
  - `static bool SolicitacoesVenda.Api.Domain.Documento.EhValido(string? valor)` — normaliza e valida em um passo.

- [ ] **Step 1: Escrever os testes de CPF/CNPJ que falham**

Arquivo `tests/SolicitacoesVenda.Tests/Unit/CpfCnpjTests.cs`:

```csharp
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
```

- [ ] **Step 2: Rodar para confirmar que falha**

Run: `dotnet test --filter "FullyQualifiedName~CpfCnpjTests"`
Expected: FAIL na compilação — `The name 'CpfCnpj' does not exist` / namespace não encontrado.

- [ ] **Step 3: Implementar `CpfCnpj`**

Arquivo `src/SolicitacoesVenda.Api/Validation/CpfCnpj.cs`:

```csharp
namespace SolicitacoesVenda.Api.Validation;

/// <summary>
/// Valida os digitos verificadores de CPF e CNPJ. Funcao pura: espera receber
/// uma string contendo apenas digitos (use <c>Documento.Normalizar</c> antes).
/// </summary>
public static class CpfCnpj
{
    public static bool EhValido(string? digitos)
    {
        if (string.IsNullOrEmpty(digitos))
        {
            return false;
        }

        foreach (var caractere in digitos)
        {
            if (!char.IsAsciiDigit(caractere))
            {
                return false;
            }
        }

        if (TodosOsDigitosIguais(digitos))
        {
            return false;
        }

        return digitos.Length switch
        {
            11 => EhCpfValido(digitos),
            14 => EhCnpjValido(digitos),
            _ => false,
        };
    }

    private static bool TodosOsDigitosIguais(string digitos)
    {
        foreach (var caractere in digitos)
        {
            if (caractere != digitos[0])
            {
                return false;
            }
        }

        return true;
    }

    private static bool EhCpfValido(string digitos)
    {
        var primeiro = DigitoVerificadorCpf(digitos, quantidade: 9);
        if (primeiro != digitos[9] - '0')
        {
            return false;
        }

        var segundo = DigitoVerificadorCpf(digitos, quantidade: 10);
        return segundo == digitos[10] - '0';
    }

    private static int DigitoVerificadorCpf(string digitos, int quantidade)
    {
        var soma = 0;
        var peso = quantidade + 1;

        for (var i = 0; i < quantidade; i++)
        {
            soma += (digitos[i] - '0') * peso;
            peso--;
        }

        return soma * 10 % 11 % 10;
    }

    private static readonly int[] PesosCnpjPrimeiro = [5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];
    private static readonly int[] PesosCnpjSegundo = [6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];

    private static bool EhCnpjValido(string digitos)
    {
        var primeiro = DigitoVerificadorCnpj(digitos, PesosCnpjPrimeiro);
        if (primeiro != digitos[12] - '0')
        {
            return false;
        }

        var segundo = DigitoVerificadorCnpj(digitos, PesosCnpjSegundo);
        return segundo == digitos[13] - '0';
    }

    private static int DigitoVerificadorCnpj(string digitos, int[] pesos)
    {
        var soma = 0;

        for (var i = 0; i < pesos.Length; i++)
        {
            soma += (digitos[i] - '0') * pesos[i];
        }

        var resto = soma % 11;
        return resto < 2 ? 0 : 11 - resto;
    }
}
```

- [ ] **Step 4: Rodar para confirmar que passa**

Run: `dotnet test --filter "FullyQualifiedName~CpfCnpjTests"`
Expected: PASS, 19 testes.

- [ ] **Step 5: Escrever os testes de `Documento` que falham**

Arquivo `tests/SolicitacoesVenda.Tests/Unit/DocumentoTests.cs`:

```csharp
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
```

- [ ] **Step 6: Rodar para confirmar que falha**

Run: `dotnet test --filter "FullyQualifiedName~DocumentoTests"`
Expected: FAIL na compilação — `The name 'Documento' does not exist`.

- [ ] **Step 7: Implementar `Documento`**

Arquivo `src/SolicitacoesVenda.Api/Domain/Documento.cs`:

```csharp
using System.Text;
using SolicitacoesVenda.Api.Validation;

namespace SolicitacoesVenda.Api.Domain;

/// <summary>
/// Unica fonte de normalizacao de documento no sistema. Um documento normalizado
/// e a chave de identidade do cliente.
/// </summary>
public static class Documento
{
    public static string Normalizar(string? valor)
    {
        if (string.IsNullOrEmpty(valor))
        {
            return string.Empty;
        }

        var digitos = new StringBuilder(valor.Length);

        foreach (var caractere in valor)
        {
            if (char.IsAsciiDigit(caractere))
            {
                digitos.Append(caractere);
            }
        }

        return digitos.ToString();
    }

    public static bool EhValido(string? valor) => CpfCnpj.EhValido(Normalizar(valor));
}
```

- [ ] **Step 8: Rodar para confirmar que passa e apagar o teste de scaffold**

```bash
rm tests/SolicitacoesVenda.Tests/Unit/ScaffoldTests.cs
dotnet test
```

Expected: PASS, 31 testes (19 de `CpfCnpjTests` + 12 de `DocumentoTests`).

- [ ] **Step 9: Commit**

```bash
git add src tests
git commit -m "feat: validacao de CPF/CNPJ e normalizacao de documento"
```

---

### Task 3: Contratos, domínio e validação dos campos textuais

**Files:**
- Create: `src/SolicitacoesVenda.Api/Contracts/ItemRequest.cs`
- Create: `src/SolicitacoesVenda.Api/Contracts/SolicitacaoVendaRequest.cs`
- Create: `src/SolicitacoesVenda.Api/Domain/ItemSolicitacao.cs`
- Create: `src/SolicitacoesVenda.Api/Domain/SolicitacaoVenda.cs`
- Create: `src/SolicitacoesVenda.Api/Validation/ValidationResult.cs`
- Create: `src/SolicitacoesVenda.Api/Validation/SolicitacaoVendaValidator.cs`
- Test: `tests/SolicitacoesVenda.Tests/Unit/SolicitacaoVendaValidatorTests.cs`

**Interfaces:**
- Consumes: `Documento.EhValido(string?)` da Task 2.
- Produces:
  - `record SolicitacaoVendaRequest(string? DocumentoCliente, string? NomeCliente, string? EmailCliente, DateOnly? DataDesejadaInstalacao, IReadOnlyList<ItemRequest>? Itens, decimal? ValorTotal)`
  - `record ItemRequest(string? Descricao, int? Quantidade, decimal? ValorUnitario)`
  - `record SolicitacaoVenda(Guid Id, string DocumentoCliente, string NomeCliente, string EmailCliente, DateOnly DataDesejadaInstalacao, IReadOnlyList<ItemSolicitacao> Itens, decimal ValorTotal)`
  - `record ItemSolicitacao(string Descricao, int Quantidade, decimal ValorUnitario)`
  - `ValidationResult` com `bool IsValid`, `void Adicionar(string campo, string mensagem)`, `IDictionary<string, string[]> ToDictionary()`
  - `static ValidationResult SolicitacaoVendaValidator.Validate(SolicitacaoVendaRequest request, DateOnly hoje)`

Nesta task o validador cobre apenas documento, nome e e-mail. A Task 4 acrescenta data, itens e valor total ao **mesmo** método `Validate`.

- [ ] **Step 1: Criar os DTOs de entrada**

Arquivo `src/SolicitacoesVenda.Api/Contracts/ItemRequest.cs`:

```csharp
namespace SolicitacoesVenda.Api.Contracts;

/// <summary>
/// Item recebido na requisicao. Propriedades anulaveis para distinguir
/// "campo nao enviado" de "campo enviado com valor zerado".
/// </summary>
public sealed record ItemRequest(
    string? Descricao,
    int? Quantidade,
    decimal? ValorUnitario);
```

Arquivo `src/SolicitacoesVenda.Api/Contracts/SolicitacaoVendaRequest.cs`:

```csharp
namespace SolicitacoesVenda.Api.Contracts;

/// <summary>
/// Solicitacao recebida na requisicao. Nada anulavel vaza para o dominio:
/// o validador roda antes da construcao da entidade.
/// </summary>
public sealed record SolicitacaoVendaRequest(
    string? DocumentoCliente,
    string? NomeCliente,
    string? EmailCliente,
    DateOnly? DataDesejadaInstalacao,
    IReadOnlyList<ItemRequest>? Itens,
    decimal? ValorTotal);
```

- [ ] **Step 2: Criar as entidades de domínio**

Arquivo `src/SolicitacoesVenda.Api/Domain/ItemSolicitacao.cs`:

```csharp
namespace SolicitacoesVenda.Api.Domain;

public sealed record ItemSolicitacao(
    string Descricao,
    int Quantidade,
    decimal ValorUnitario);
```

Arquivo `src/SolicitacoesVenda.Api/Domain/SolicitacaoVenda.cs`:

```csharp
namespace SolicitacoesVenda.Api.Domain;

/// <summary>
/// Solicitacao ja validada. <see cref="DocumentoCliente"/> esta sempre
/// normalizado (somente digitos) e e a chave de identidade do cliente.
/// </summary>
public sealed record SolicitacaoVenda(
    Guid Id,
    string DocumentoCliente,
    string NomeCliente,
    string EmailCliente,
    DateOnly DataDesejadaInstalacao,
    IReadOnlyList<ItemSolicitacao> Itens,
    decimal ValorTotal);
```

- [ ] **Step 3: Criar o `ValidationResult`**

Arquivo `src/SolicitacoesVenda.Api/Validation/ValidationResult.cs`:

```csharp
namespace SolicitacoesVenda.Api.Validation;

/// <summary>
/// Acumula violacoes por campo. O formato de saida alimenta diretamente
/// o ValidationProblemDetails do ASP.NET.
/// </summary>
public sealed class ValidationResult
{
    private readonly Dictionary<string, List<string>> _erros = new(StringComparer.Ordinal);

    public bool IsValid => _erros.Count == 0;

    public void Adicionar(string campo, string mensagem)
    {
        if (!_erros.TryGetValue(campo, out var mensagens))
        {
            mensagens = [];
            _erros[campo] = mensagens;
        }

        mensagens.Add(mensagem);
    }

    public IDictionary<string, string[]> ToDictionary() =>
        _erros.ToDictionary(
            par => par.Key,
            par => par.Value.ToArray(),
            StringComparer.Ordinal);
}
```

- [ ] **Step 4: Escrever os testes de documento, nome e e-mail que falham**

Arquivo `tests/SolicitacoesVenda.Tests/Unit/SolicitacaoVendaValidatorTests.cs`. O helper `RequisicaoValida()` produz uma requisição sem nenhuma violação; cada teste altera **um** campo. A Task 4 acrescenta testes a esta mesma classe.

```csharp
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
```

- [ ] **Step 5: Rodar para confirmar que falha**

Run: `dotnet test --filter "FullyQualifiedName~SolicitacaoVendaValidatorTests"`
Expected: FAIL na compilação — `The name 'SolicitacaoVendaValidator' does not exist`.

- [ ] **Step 6: Implementar o validador com as regras de documento, nome e e-mail**

Arquivo `src/SolicitacoesVenda.Api/Validation/SolicitacaoVendaValidator.cs`:

```csharp
using SolicitacoesVenda.Api.Contracts;
using SolicitacoesVenda.Api.Domain;

namespace SolicitacoesVenda.Api.Validation;

/// <summary>
/// Aplica as regras de negocio da solicitacao de venda e agrega todas as
/// violacoes encontradas — nunca para na primeira.
/// </summary>
public static class SolicitacaoVendaValidator
{
    internal const string CampoObrigatorio = "Campo obrigatório.";

    public static ValidationResult Validate(SolicitacaoVendaRequest request, DateOnly hoje)
    {
        var resultado = new ValidationResult();

        ValidarDocumento(request.DocumentoCliente, resultado);
        ValidarTextoObrigatorio(request.NomeCliente, "nomeCliente", resultado);
        ValidarEmail(request.EmailCliente, resultado);

        return resultado;
    }

    private static void ValidarDocumento(string? documento, ValidationResult resultado)
    {
        if (string.IsNullOrWhiteSpace(documento))
        {
            resultado.Adicionar("documentoCliente", CampoObrigatorio);
            return;
        }

        if (!Documento.EhValido(documento))
        {
            resultado.Adicionar("documentoCliente", "CPF ou CNPJ inválido.");
        }
    }

    private static void ValidarTextoObrigatorio(string? valor, string campo, ValidationResult resultado)
    {
        if (string.IsNullOrWhiteSpace(valor))
        {
            resultado.Adicionar(campo, CampoObrigatorio);
        }
    }

    private static void ValidarEmail(string? email, ValidationResult resultado)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            resultado.Adicionar("emailCliente", CampoObrigatorio);
            return;
        }

        if (!EhFormatoDeEmailValido(email))
        {
            resultado.Adicionar("emailCliente", "E-mail inválido.");
        }
    }

    /// <summary>
    /// Checagem deliberadamente conservadora: exige exatamente um '@', com parte
    /// local nao vazia, e um dominio que contenha um ponto interno. Sem regex e
    /// sem excecoes como fluxo de controle.
    /// </summary>
    private static bool EhFormatoDeEmailValido(string email)
    {
        if (email.AsSpan().ContainsAny(' ', '\t'))
        {
            return false;
        }

        var posicaoArroba = email.IndexOf('@');
        if (posicaoArroba <= 0 || posicaoArroba != email.LastIndexOf('@'))
        {
            return false;
        }

        var dominio = email.AsSpan(posicaoArroba + 1);
        var posicaoPonto = dominio.IndexOf('.');

        return posicaoPonto > 0 && posicaoPonto < dominio.Length - 1;
    }
}
```

- [ ] **Step 7: Rodar para confirmar que passa**

Run: `dotnet test --filter "FullyQualifiedName~SolicitacaoVendaValidatorTests"`
Expected: PASS, 18 testes.

- [ ] **Step 8: Rodar a suíte inteira e commitar**

```bash
dotnet test
git add src tests
git commit -m "feat: contratos, dominio e validacao de documento, nome e e-mail"
```

Expected: PASS, 49 testes.

---

### Task 4: Validação de data, itens e valor total

**Files:**
- Modify: `src/SolicitacoesVenda.Api/Validation/SolicitacaoVendaValidator.cs`
- Test: `tests/SolicitacoesVenda.Tests/Unit/SolicitacaoVendaValidatorTests.cs`

**Interfaces:**
- Consumes: `SolicitacaoVendaValidator.Validate(SolicitacaoVendaRequest, DateOnly)` e `ValidationResult` da Task 3.
- Produces: o mesmo `Validate`, agora cobrindo todas as regras da spec. Nenhuma assinatura nova.

Regras exatas:
- `dataDesejadaInstalacao` ausente → `Campo obrigatório.`; menor ou igual a `hoje` → `A data desejada de instalação deve ser futura.`
- `itens` ausente ou vazia → `Informe ao menos um item.` na chave `itens`
- `itens[i].descricao` ausente/vazia → `Campo obrigatório.` em `itens[i].descricao`
- `itens[i].quantidade` ausente ou menor que 1 → `A quantidade deve ser maior que zero.`
- `itens[i].valorUnitario` ausente ou menor ou igual a zero → `O valor unitário deve ser maior que zero.`
- `valorTotal` ausente → `Campo obrigatório.`
- `valorTotal` diferente da soma → `Não corresponde à soma dos itens (esperado X).`, onde X é a soma formatada com `pt-BR` e duas casas (ex.: `250,00`). **A comparação só roda quando a lista tem ao menos um item e todos passaram na validação.**
- Soma = `Σ round(quantidade × valorUnitario, 2)`, com `MidpointRounding.AwayFromZero`, comparada por igualdade exata contra `round(valorTotal, 2)`.

- [ ] **Step 1: Acrescentar os testes de data que falham**

Adicione ao final da classe `SolicitacaoVendaValidatorTests` (antes da chave de fechamento):

```csharp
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
```

- [ ] **Step 2: Rodar para confirmar que falha**

Run: `dotnet test --filter "FullyQualifiedName~SolicitacaoVendaValidatorTests"`
Expected: FAIL — `KeyNotFoundException` nos três primeiros testes novos (a chave `dataDesejadaInstalacao` ainda não é produzida). `DataDeAmanhaEhAceita` passa.

- [ ] **Step 3: Implementar a validação de data**

Em `SolicitacaoVendaValidator.cs`, acrescente a chamada dentro de `Validate`, depois de `ValidarEmail`:

```csharp
        ValidarData(request.DataDesejadaInstalacao, hoje, resultado);
```

E adicione o método:

```csharp
    private static void ValidarData(DateOnly? data, DateOnly hoje, ValidationResult resultado)
    {
        if (data is null)
        {
            resultado.Adicionar("dataDesejadaInstalacao", CampoObrigatorio);
            return;
        }

        if (data.Value <= hoje)
        {
            resultado.Adicionar(
                "dataDesejadaInstalacao",
                "A data desejada de instalação deve ser futura.");
        }
    }
```

- [ ] **Step 4: Rodar para confirmar que passa**

Run: `dotnet test --filter "FullyQualifiedName~SolicitacaoVendaValidatorTests"`
Expected: PASS, 22 testes.

- [ ] **Step 5: Acrescentar os testes de itens e valor total que falham**

Adicione ao final da classe `SolicitacaoVendaValidatorTests`:

```csharp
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
```

- [ ] **Step 6: Rodar para confirmar que falha**

Run: `dotnet test --filter "FullyQualifiedName~SolicitacaoVendaValidatorTests"`
Expected: FAIL — `KeyNotFoundException` para as chaves `itens`, `itens[0].*` e `valorTotal`.

- [ ] **Step 7: Implementar a validação de itens e valor total**

Em `SolicitacaoVendaValidator.cs`, acrescente as chamadas em `Validate`, depois de `ValidarData`:

```csharp
        var itensValidos = ValidarItens(request.Itens, resultado);
        ValidarValorTotal(request.ValorTotal, request.Itens, itensValidos, resultado);
```

Adicione `using System.Globalization;` ao topo do arquivo e os métodos:

```csharp
    /// <summary>
    /// Valida cada item e devolve <c>true</c> quando a lista tem ao menos um item
    /// e nenhum deles apresentou violacao — condicao para que a soma seja confiavel.
    /// </summary>
    private static bool ValidarItens(IReadOnlyList<ItemRequest>? itens, ValidationResult resultado)
    {
        if (itens is null || itens.Count == 0)
        {
            resultado.Adicionar("itens", "Informe ao menos um item.");
            return false;
        }

        var todosValidos = true;

        for (var i = 0; i < itens.Count; i++)
        {
            var item = itens[i];
            var prefixo = $"itens[{i}]";

            if (string.IsNullOrWhiteSpace(item.Descricao))
            {
                resultado.Adicionar($"{prefixo}.descricao", CampoObrigatorio);
                todosValidos = false;
            }

            if (item.Quantidade is null || item.Quantidade.Value < 1)
            {
                resultado.Adicionar($"{prefixo}.quantidade", "A quantidade deve ser maior que zero.");
                todosValidos = false;
            }

            if (item.ValorUnitario is null || item.ValorUnitario.Value <= 0m)
            {
                resultado.Adicionar($"{prefixo}.valorUnitario", "O valor unitário deve ser maior que zero.");
                todosValidos = false;
            }
        }

        return todosValidos;
    }

    private static void ValidarValorTotal(
        decimal? valorTotal,
        IReadOnlyList<ItemRequest>? itens,
        bool itensValidos,
        ValidationResult resultado)
    {
        if (valorTotal is null)
        {
            resultado.Adicionar("valorTotal", CampoObrigatorio);
            return;
        }

        if (!itensValidos || itens is null)
        {
            return;
        }

        var soma = SomarItens(itens);

        if (Arredondar(valorTotal.Value) != soma)
        {
            var esperado = soma.ToString("N2", CultureInfo.GetCultureInfo("pt-BR"));
            resultado.Adicionar(
                "valorTotal",
                $"Não corresponde à soma dos itens (esperado {esperado}).");
        }
    }

    private static decimal SomarItens(IReadOnlyList<ItemRequest> itens)
    {
        var soma = 0m;

        foreach (var item in itens)
        {
            soma += Arredondar(item.Quantidade!.Value * item.ValorUnitario!.Value);
        }

        return Arredondar(soma);
    }

    private static decimal Arredondar(decimal valor) =>
        Math.Round(valor, 2, MidpointRounding.AwayFromZero);
```

- [ ] **Step 8: Rodar para confirmar que passa**

Run: `dotnet test --filter "FullyQualifiedName~SolicitacaoVendaValidatorTests"`
Expected: PASS, 38 testes.

Se `ValorTotalDivergenteEhRejeitado` falhar por causa do separador (`200.00` em vez de `200,00`), confirme que o `CultureInfo.GetCultureInfo("pt-BR")` está sendo passado ao `ToString` — a cultura do processo não deve influenciar.

- [ ] **Step 9: Rodar a suíte inteira e commitar**

```bash
dotnet test
git add src tests
git commit -m "feat: validacao de data futura, itens e conferencia do valor total"
```

Expected: PASS, 69 testes.

---

### Task 5: Repositório em memória com detecção de duplicidade

**Files:**
- Create: `src/SolicitacoesVenda.Api/Storage/ISolicitacaoVendaRepository.cs`
- Create: `src/SolicitacoesVenda.Api/Storage/InMemorySolicitacaoVendaRepository.cs`
- Test: `tests/SolicitacoesVenda.Tests/Unit/InMemorySolicitacaoVendaRepositoryTests.cs`

**Interfaces:**
- Consumes: `SolicitacaoVenda` e `ItemSolicitacao` da Task 3.
- Produces:
  - `interface ISolicitacaoVendaRepository` com `bool TryAdicionar(SolicitacaoVenda solicitacao)` — retorna `false` quando já existe solicitação para o mesmo `DocumentoCliente`.
  - `sealed class InMemorySolicitacaoVendaRepository : ISolicitacaoVendaRepository`.

- [ ] **Step 1: Escrever os testes do repositório que falham**

Arquivo `tests/SolicitacoesVenda.Tests/Unit/InMemorySolicitacaoVendaRepositoryTests.cs`:

```csharp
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
```

- [ ] **Step 2: Rodar para confirmar que falha**

Run: `dotnet test --filter "FullyQualifiedName~InMemorySolicitacaoVendaRepositoryTests"`
Expected: FAIL na compilação — `The name 'InMemorySolicitacaoVendaRepository' does not exist`.

- [ ] **Step 3: Implementar a interface e o repositório**

Arquivo `src/SolicitacoesVenda.Api/Storage/ISolicitacaoVendaRepository.cs`:

```csharp
using SolicitacoesVenda.Api.Domain;

namespace SolicitacoesVenda.Api.Storage;

public interface ISolicitacaoVendaRepository
{
    /// <summary>
    /// Grava a solicitacao se ainda nao houver nenhuma para o mesmo documento.
    /// Checagem e insercao acontecem numa unica operacao atomica: sob requisicoes
    /// concorrentes nao existe janela entre consultar e gravar.
    /// </summary>
    /// <returns><c>false</c> quando o documento ja possui solicitacao registrada.</returns>
    bool TryAdicionar(SolicitacaoVenda solicitacao);
}
```

Arquivo `src/SolicitacoesVenda.Api/Storage/InMemorySolicitacaoVendaRepository.cs`:

```csharp
using System.Collections.Concurrent;
using SolicitacoesVenda.Api.Domain;

namespace SolicitacoesVenda.Api.Storage;

/// <summary>
/// Armazenamento em memoria com o documento normalizado como chave de identidade.
/// </summary>
public sealed class InMemorySolicitacaoVendaRepository : ISolicitacaoVendaRepository
{
    private readonly ConcurrentDictionary<string, SolicitacaoVenda> _porDocumento =
        new(StringComparer.Ordinal);

    public bool TryAdicionar(SolicitacaoVenda solicitacao) =>
        _porDocumento.TryAdd(solicitacao.DocumentoCliente, solicitacao);
}
```

- [ ] **Step 4: Rodar para confirmar que passa**

Run: `dotnet test --filter "FullyQualifiedName~InMemorySolicitacaoVendaRepositoryTests"`
Expected: PASS, 4 testes.

- [ ] **Step 5: Rodar a suíte inteira e commitar**

```bash
dotnet test
git add src tests
git commit -m "feat: repositorio em memoria com deteccao atomica de duplicidade"
```

Expected: PASS, 73 testes.

---

### Task 6: Endpoint HTTP e testes de integração

**Files:**
- Create: `src/SolicitacoesVenda.Api/Contracts/SolicitacaoVendaResponse.cs`
- Create: `src/SolicitacoesVenda.Api/Endpoints/SolicitacoesVendaEndpoints.cs`
- Modify: `src/SolicitacoesVenda.Api/Program.cs`
- Create: `tests/SolicitacoesVenda.Tests/Integration/FixedTimeProvider.cs`
- Create: `tests/SolicitacoesVenda.Tests/Integration/ApiFactory.cs`
- Test: `tests/SolicitacoesVenda.Tests/Integration/SolicitacoesVendaEndpointTests.cs`

**Interfaces:**
- Consumes: `SolicitacaoVendaRequest`, `SolicitacaoVenda`, `ItemSolicitacao`, `Documento.Normalizar`, `SolicitacaoVendaValidator.Validate`, `ISolicitacaoVendaRepository.TryAdicionar` — todos das Tasks 2 a 5.
- Produces:
  - `record SolicitacaoVendaResponse(Guid Id, string DocumentoCliente, string NomeCliente, string EmailCliente, DateOnly DataDesejadaInstalacao, IReadOnlyList<ItemResponse> Itens, decimal ValorTotal)`
  - `record ItemResponse(string Descricao, int Quantidade, decimal ValorUnitario)`
  - `static IEndpointRouteBuilder MapSolicitacoesVenda(this IEndpointRouteBuilder app)`

- [ ] **Step 1: Criar os DTOs de resposta**

Arquivo `src/SolicitacoesVenda.Api/Contracts/SolicitacaoVendaResponse.cs`:

```csharp
namespace SolicitacoesVenda.Api.Contracts;

public sealed record ItemResponse(
    string Descricao,
    int Quantidade,
    decimal ValorUnitario);

/// <summary>
/// Solicitacao registrada. <see cref="DocumentoCliente"/> vem normalizado
/// (somente digitos).
/// </summary>
public sealed record SolicitacaoVendaResponse(
    Guid Id,
    string DocumentoCliente,
    string NomeCliente,
    string EmailCliente,
    DateOnly DataDesejadaInstalacao,
    IReadOnlyList<ItemResponse> Itens,
    decimal ValorTotal);
```

- [ ] **Step 2: Criar o relógio fixo e a factory dos testes**

Arquivo `tests/SolicitacoesVenda.Tests/Integration/FixedTimeProvider.cs`:

```csharp
namespace SolicitacoesVenda.Tests.Integration;

/// <summary>
/// Relogio fixo, para que os testes nao dependam do relogio real nem quebrem
/// a meia-noite.
/// </summary>
internal sealed class FixedTimeProvider(DateTimeOffset agora) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => agora;
}
```

Arquivo `tests/SolicitacoesVenda.Tests/Integration/ApiFactory.cs`. Cada instância cria seu próprio container de DI, o que isola o estado do repositório entre testes — por isso cada teste instancia sua própria factory.

```csharp
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace SolicitacoesVenda.Tests.Integration;

/// <summary>
/// A API vera 2026-07-29 como "hoje" durante os testes.
/// </summary>
internal sealed class ApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(
                new FixedTimeProvider(new DateTimeOffset(2026, 7, 29, 12, 0, 0, TimeSpan.Zero)));
        });
    }
}
```

- [ ] **Step 3: Escrever os testes de integração que falham**

Arquivo `tests/SolicitacoesVenda.Tests/Integration/SolicitacoesVendaEndpointTests.cs`:

```csharp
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
            "CPF ou CNPJ inválido.",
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

    [Fact]
    public async Task RejeitaJsonMalformadoComStatus400()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        using var conteudo = new StringContent(
            "{ \"documentoCliente\": ", Encoding.UTF8, "application/json");

        var resposta = await client.PostAsync(Rota, conteudo);

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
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
        var cnpj = await client.PostAsJsonAsync(Rota, CorpoValido(documento: "11.222.333/0001-81"));

        Assert.Equal(HttpStatusCode.Created, cpf.StatusCode);
        Assert.Equal(HttpStatusCode.Created, outroCpf.StatusCode);
        Assert.Equal(HttpStatusCode.Created, cnpj.StatusCode);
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
```

- [ ] **Step 4: Rodar para confirmar que falha**

Run: `dotnet test --filter "FullyQualifiedName~SolicitacoesVendaEndpointTests"`
Expected: FAIL — todos com `404 Not Found` (a rota ainda não existe), exceto os que só checam 400, que também falham por receber 404.

- [ ] **Step 5: Implementar o endpoint**

Arquivo `src/SolicitacoesVenda.Api/Endpoints/SolicitacoesVendaEndpoints.cs`:

```csharp
using SolicitacoesVenda.Api.Contracts;
using SolicitacoesVenda.Api.Domain;
using SolicitacoesVenda.Api.Storage;
using SolicitacoesVenda.Api.Validation;

namespace SolicitacoesVenda.Api.Endpoints;

public static class SolicitacoesVendaEndpoints
{
    public static IEndpointRouteBuilder MapSolicitacoesVenda(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/solicitacoes-venda", Registrar);
        return app;
    }

    private static IResult Registrar(
        SolicitacaoVendaRequest request,
        ISolicitacaoVendaRepository repositorio,
        TimeProvider timeProvider)
    {
        var hoje = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);

        var validacao = SolicitacaoVendaValidator.Validate(request, hoje);
        if (!validacao.IsValid)
        {
            return Results.ValidationProblem(
                validacao.ToDictionary(),
                title: "Solicitação inválida");
        }

        var solicitacao = ParaDominio(request);

        if (!repositorio.TryAdicionar(solicitacao))
        {
            return Results.Problem(
                title: "Solicitação duplicada",
                detail: $"Já existe uma solicitação de venda para o documento {solicitacao.DocumentoCliente}.",
                statusCode: StatusCodes.Status409Conflict);
        }

        // Sem header Location: nao existe endpoint de leitura neste escopo.
        return Results.Json(ParaResposta(solicitacao), statusCode: StatusCodes.Status201Created);
    }

    private static SolicitacaoVenda ParaDominio(SolicitacaoVendaRequest request) => new(
        Id: Guid.NewGuid(),
        DocumentoCliente: Documento.Normalizar(request.DocumentoCliente),
        NomeCliente: request.NomeCliente!.Trim(),
        EmailCliente: request.EmailCliente!.Trim(),
        DataDesejadaInstalacao: request.DataDesejadaInstalacao!.Value,
        Itens: [.. request.Itens!.Select(item => new ItemSolicitacao(
            item.Descricao!.Trim(),
            item.Quantidade!.Value,
            item.ValorUnitario!.Value))],
        ValorTotal: request.ValorTotal!.Value);

    private static SolicitacaoVendaResponse ParaResposta(SolicitacaoVenda solicitacao) => new(
        solicitacao.Id,
        solicitacao.DocumentoCliente,
        solicitacao.NomeCliente,
        solicitacao.EmailCliente,
        solicitacao.DataDesejadaInstalacao,
        [.. solicitacao.Itens.Select(item => new ItemResponse(
            item.Descricao,
            item.Quantidade,
            item.ValorUnitario))],
        solicitacao.ValorTotal);
}
```

- [ ] **Step 6: Registrar o repositório e mapear a rota no `Program.cs`**

Arquivo `src/SolicitacoesVenda.Api/Program.cs` — substitua o conteúdo inteiro:

```csharp
using SolicitacoesVenda.Api.Endpoints;
using SolicitacoesVenda.Api.Storage;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<ISolicitacaoVendaRepository, InMemorySolicitacaoVendaRepository>();

var app = builder.Build();

app.MapSolicitacoesVenda();

app.Run();

public partial class Program;
```

- [ ] **Step 7: Rodar para confirmar que passa**

Run: `dotnet test --filter "FullyQualifiedName~SolicitacoesVendaEndpointTests"`
Expected: PASS, 13 testes.

Se `RejeitaCorpoVazioReportandoTodosOsCamposObrigatorios` retornar 400 sem a chave `errors`, o corpo `{}` está sendo rejeitado na desserialização em vez de chegar ao validador. Confirme que **todas** as propriedades de `SolicitacaoVendaRequest` e `ItemRequest` são anuláveis.

- [ ] **Step 8: Rodar a suíte inteira e commitar**

```bash
dotnet test
git add src tests
git commit -m "feat: endpoint POST /api/solicitacoes-venda"
```

Expected: PASS, 86 testes.

- [ ] **Step 9: Documentar o uso no README**

Arquivo `README.md` — substitua o conteúdo:

```markdown
# Solicitações de Venda

API REST para o vendedor registrar solicitações de venda. Armazenamento em
memória — os dados são perdidos quando o processo termina.

Design: `docs/superpowers/specs/2026-07-29-solicitacoes-venda-design.md`

## Executar

```bash
dotnet run --project src/SolicitacoesVenda.Api
```

## Testar

```bash
dotnet test
```

## Endpoint

`POST /api/solicitacoes-venda`

```json
{
  "documentoCliente": "529.982.247-25",
  "nomeCliente": "Maria Silva",
  "emailCliente": "maria@exemplo.com",
  "dataDesejadaInstalacao": "2026-09-15",
  "itens": [
    { "descricao": "Roteador Wi-Fi 6", "quantidade": 2, "valorUnitario": 100.00 }
  ],
  "valorTotal": 200.00
}
```

Respostas:

- `201 Created` — solicitação registrada, `id` no corpo
- `400 Bad Request` — `application/problem+json` com todas as violações em `errors`
- `409 Conflict` — já existe solicitação para o mesmo documento

### Regras

- Todos os campos são obrigatórios e a lista precisa de ao menos um item
- O documento precisa ser um CPF ou CNPJ válido (aceita com ou sem máscara)
- A data de instalação precisa ser futura — hoje não vale
- O valor total precisa bater com a soma de `quantidade × valorUnitario` dos itens
- Um documento pode ter no máximo uma solicitação registrada
```

- [ ] **Step 10: Commit final**

```bash
dotnet test
git add README.md
git commit -m "docs: documenta execucao e contrato do endpoint no README"
```

Expected: PASS, 86 testes.

---

## Verificação final

Ao terminar a Task 6, confirme com evidência (não presuma):

```bash
dotnet build
dotnet test
```

Esperado: build sem erros, 86 testes passando. Depois suba a API e faça um POST real:

```bash
dotnet run --project src/SolicitacoesVenda.Api
```

Em outro terminal (ajuste a porta para a que o `dotnet run` imprimir) — note que a data precisa ser futura em relação à data real, não à data fixa dos testes:

```bash
curl -i -X POST http://localhost:5000/api/solicitacoes-venda \
  -H "Content-Type: application/json" \
  -d '{"documentoCliente":"529.982.247-25","nomeCliente":"Maria Silva","emailCliente":"maria@exemplo.com","dataDesejadaInstalacao":"2027-01-15","itens":[{"descricao":"Roteador","quantidade":2,"valorUnitario":100.00}],"valorTotal":200.00}'
```

Esperado: `HTTP/1.1 201 Created`. Repetindo o mesmo comando: `HTTP/1.1 409 Conflict`.

## Contagem de testes por task

| Task | Novos | Acumulado |
|---|---|---|
| 1 | 1 (removido na Task 2) | 1 |
| 2 | 31 | 31 |
| 3 | 18 | 49 |
| 4 | 20 | 69 |
| 5 | 4 | 73 |
| 6 | 13 | 86 |

Os números são orientativos — `[Theory]` conta um teste por `InlineData`. Se divergirem, verifique se algum caso deixou de ser escrito; divergência não é motivo para alterar asserções.
