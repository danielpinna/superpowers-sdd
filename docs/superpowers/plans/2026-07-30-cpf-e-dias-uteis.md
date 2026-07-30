# Só CPF e 5 Dias Úteis — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Deixar de aceitar CNPJ (só CPF, campo renomeado para `cpfCliente`) e exigir que a data de instalação caia em dia útil com ao menos 5 dias úteis de antecedência.

**Architecture:** Duas mudanças independentes numa API já pronta. A primeira colapsa `Domain/Documento` e `Validation/CpfCnpj` num único `Domain/Cpf` e propaga o novo nome de campo por todo o contrato. A segunda introduz `Domain/DiasUteis`, um helper de calendário puro, e substitui a regra "data futura" por duas regras novas no validador.

**Tech Stack:** .NET 10, ASP.NET Core Minimal API, xUnit, `Microsoft.AspNetCore.Mvc.Testing`.

**Spec:** `docs/superpowers/specs/2026-07-29-solicitacoes-venda-design.md` (seção "Histórico de mudanças" no topo descreve exatamente estas duas alterações)

**Ponto de partida:** branch `worktree-solicitacoes-venda`, 120 testes verdes, PR #1 aberto.

## Global Constraints

- `net10.0`, `<Nullable>enable</Nullable>`, `<ImplicitUsings>enable</ImplicitUsings>`.
- **Zero pacotes NuGet no projeto de API.** Nada de novo.
- Dinheiro é sempre `decimal`. `double`/`float` proibidos no código de produção.
- Datas são `DateOnly`. O "hoje" vem exclusivamente do `TimeProvider` injetado, convertido para `America/Sao_Paulo`. `DateTime.Now`, `DateTime.Today` e `DateTime.UtcNow` são proibidos no código de produção.
- Mensagens de erro em português, exatamente como escritas neste plano — os testes comparam string literal.
- Chaves de erro em camelCase; erros de item indexados (`itens[0].quantidade`).
- Identificadores em português **sem acento nem cedilha**; comentários no código também sem acento. As *strings* de mensagem levam acento.
- Toda formatação sensível a cultura passa `CultureInfo.GetCultureInfo("pt-BR")` explicitamente.
- Commits em português com prefixo convencional.
- `dotnet test` verde antes de cada commit.

## Sandbox

O sandbox do Bash quebra o `dotnet` neste repositório: dá `MSB3492` (não cria diretório de build) e bloqueio de AppControl ao executar a DLL de teste. **Passe `dangerouslyDisableSandbox: true` em toda chamada Bash que rode `dotnet`.** Se aparecer MSB3492 ou AppControl, faltou a flag.

## File Structure

| Arquivo | Mudança | Responsabilidade depois |
|---|---|---|
| `src/…/Domain/Cpf.cs` | **criar** | Normaliza e valida CPF. Única fonte das duas coisas. |
| `src/…/Domain/Documento.cs` | **apagar** | absorvido por `Cpf` |
| `src/…/Validation/CpfCnpj.cs` | **apagar** | absorvido por `Cpf` |
| `src/…/Domain/DiasUteis.cs` | **criar** | Calendário puro: dia útil e avanço de dias úteis |
| `src/…/Validation/SolicitacaoVendaValidator.cs` | modificar | regras de CPF e de data |
| `src/…/Contracts/SolicitacaoVendaRequest.cs` | modificar | `DocumentoCliente` → `CpfCliente` |
| `src/…/Contracts/SolicitacaoVendaResponse.cs` | modificar | idem |
| `src/…/Domain/SolicitacaoVenda.cs` | modificar | idem |
| `src/…/Storage/ISolicitacaoVendaRepository.cs` | modificar | só o comentário de doc |
| `src/…/Endpoints/SolicitacoesVendaEndpoints.cs` | modificar | mapeamento e detalhe do 409 |
| `tests/…/Unit/CpfTests.cs` | **criar** | substitui `CpfCnpjTests` + `DocumentoTests` |
| `tests/…/Unit/CpfCnpjTests.cs` | **apagar** | |
| `tests/…/Unit/DocumentoTests.cs` | **apagar** | |
| `tests/…/Unit/DiasUteisTests.cs` | **criar** | |
| `tests/…/Unit/SolicitacaoVendaValidatorTests.cs` | modificar | |
| `tests/…/Unit/InMemorySolicitacaoVendaRepositoryTests.cs` | modificar | nome da propriedade |
| `tests/…/Integration/SolicitacoesVendaEndpointTests.cs` | modificar | |
| `tests/…/Integration/EntradaHostilTests.cs` | modificar | nome do campo nos corpos crus |
| `README.md` | modificar | regras novas |

## Calendário de referência (julho/agosto de 2026)

Verificado: **2026-07-29 é uma quarta-feira.** Use estas datas nos testes.

```
seg 27/07   ter 28/07   qua 29/07   qui 30/07   sex 31/07   sáb 01/08   dom 02/08
seg 03/08   ter 04/08   qua 05/08   qui 06/08   sex 07/08   sáb 08/08   dom 09/08
```

Com `hoje = qua 29/07`, o 5º dia útil é **qua 05/08** (qui 30 = 1, sex 31 = 2, seg 03 = 3, ter 04 = 4, qua 05 = 5).

`2026-09-15` é uma **terça-feira**, muito além do prazo — por isso a maioria dos testes existentes continua passando sem alteração.

## CPFs de teste

Verificados à mão contra o algoritmo de dígito verificador:

| Valor | Situação |
|---|---|
| `52998224725` / `529.982.247-25` | **válido** |
| `11144477735` / `111.444.777-35` | **válido** (segundo cliente) |
| `52998224726` | inválido (2º DV errado) |
| `52998224735` | inválido (1º DV errado) |
| `11144477736` | inválido (2º DV errado) |
| `11111111111` | inválido (dígitos repetidos) |
| `11222333000181` | CNPJ matematicamente válido — **agora rejeitado** |

---

### Task 1: Colapsar Documento e CpfCnpj em Domain/Cpf, sem CNPJ

**Files:**
- Create: `src/SolicitacoesVenda.Api/Domain/Cpf.cs`
- Delete: `src/SolicitacoesVenda.Api/Domain/Documento.cs`
- Delete: `src/SolicitacoesVenda.Api/Validation/CpfCnpj.cs`
- Create: `tests/SolicitacoesVenda.Tests/Unit/CpfTests.cs`
- Delete: `tests/SolicitacoesVenda.Tests/Unit/CpfCnpjTests.cs`
- Delete: `tests/SolicitacoesVenda.Tests/Unit/DocumentoTests.cs`
- Modify: `src/SolicitacoesVenda.Api/Validation/SolicitacaoVendaValidator.cs` (método `ValidarDocumento`)
- Modify: `src/SolicitacoesVenda.Api/Endpoints/SolicitacoesVendaEndpoints.cs` (chamada a `Documento.Normalizar`)
- Modify: `tests/SolicitacoesVenda.Tests/Unit/SolicitacaoVendaValidatorTests.cs` (mensagem)
- Modify: `tests/SolicitacoesVenda.Tests/Integration/SolicitacoesVendaEndpointTests.cs` (mensagem, CNPJ como caso válido)

**Interfaces:**
- Consumes: nada de tasks anteriores deste plano.
- Produces:
  - `static string SolicitacoesVenda.Api.Domain.Cpf.Normalizar(string? valor)` — remove tudo que não é dígito ASCII; `null` vira `string.Empty`.
  - `static bool SolicitacoesVenda.Api.Domain.Cpf.EhValido(string? valor)` — **normaliza internamente**, então aceita com ou sem máscara.

**Mudança de semântica que você precisa entender antes de começar.** Hoje são dois tipos: `Documento.EhValido` normaliza e delega, e `CpfCnpj.EhValido` exige entrada já normalizada (rejeita `"529.982.247-25"` por conter pontos). Depois desta task existe um só, `Cpf.EhValido`, que **normaliza por dentro** — logo `Cpf.EhValido("529.982.247-25")` é `true`. Os testes antigos de `CpfCnpjTests` que afirmavam que máscara é rejeitada descrevem um comportamento que deixa de existir; eles não são portados.

- [ ] **Step 1: Escrever o novo arquivo de teste**

Arquivo `tests/SolicitacoesVenda.Tests/Unit/CpfTests.cs`:

```csharp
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
    [InlineData("")]
    [InlineData(null)]
    [InlineData("abc")]
    public void RejeitaComprimentoInvalido(string? valor)
    {
        Assert.False(Cpf.EhValido(valor));
    }
}
```

- [ ] **Step 2: Rodar para confirmar que falha**

Run: `dotnet test --filter "FullyQualifiedName~CpfTests"`
Expected: FAIL na compilação — `The name 'Cpf' does not exist in the namespace 'SolicitacoesVenda.Api.Domain'`.

- [ ] **Step 3: Criar `Domain/Cpf.cs`**

Arquivo `src/SolicitacoesVenda.Api/Domain/Cpf.cs`:

```csharp
using System.Text;

namespace SolicitacoesVenda.Api.Domain;

/// <summary>
/// Sabe o que e um CPF: normaliza (remove tudo que nao e digito) e valida os
/// digitos verificadores. Unica fonte de normalizacao e de verdade sobre
/// validade no sistema — um CPF normalizado e a chave de identidade do cliente.
/// </summary>
public static class Cpf
{
    private const int QuantidadeDeDigitos = 11;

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

    /// <summary>
    /// Aceita o valor com ou sem mascara: normaliza antes de validar. CNPJ nao e
    /// aceito — 14 digitos cai na checagem de comprimento como qualquer outro
    /// tamanho errado.
    /// </summary>
    public static bool EhValido(string? valor)
    {
        var digitos = Normalizar(valor);

        if (digitos.Length != QuantidadeDeDigitos || TodosOsDigitosIguais(digitos))
        {
            return false;
        }

        var primeiro = DigitoVerificador(digitos, quantidade: 9);
        if (primeiro != digitos[9] - '0')
        {
            return false;
        }

        var segundo = DigitoVerificador(digitos, quantidade: 10);
        return segundo == digitos[10] - '0';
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

    private static int DigitoVerificador(string digitos, int quantidade)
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
}
```

A ordem do `||` no primeiro `if` importa: `TodosOsDigitosIguais` acessa `digitos[0]` e quebraria com string vazia, mas a checagem de comprimento curto-circuita antes.

- [ ] **Step 4: Apagar os arquivos absorvidos**

```bash
rm src/SolicitacoesVenda.Api/Domain/Documento.cs
rm src/SolicitacoesVenda.Api/Validation/CpfCnpj.cs
rm tests/SolicitacoesVenda.Tests/Unit/CpfCnpjTests.cs
rm tests/SolicitacoesVenda.Tests/Unit/DocumentoTests.cs
```

- [ ] **Step 5: Atualizar o validador**

Em `src/SolicitacoesVenda.Api/Validation/SolicitacaoVendaValidator.cs`, substitua o método `ValidarDocumento` inteiro por:

```csharp
    private static void ValidarCpf(string? cpf, ValidationResult resultado)
    {
        if (string.IsNullOrWhiteSpace(cpf))
        {
            resultado.Adicionar("documentoCliente", CampoObrigatorio);
            return;
        }

        if (!Cpf.EhValido(cpf))
        {
            resultado.Adicionar("documentoCliente", "CPF inválido.");
        }
    }
```

E em `Validate`, troque a chamada:

```csharp
        ValidarCpf(request.DocumentoCliente, resultado);
```

A chave de erro continua `documentoCliente` **nesta task** — o renome é a Task 2. Não antecipe.

- [ ] **Step 6: Atualizar o endpoint**

Em `src/SolicitacoesVenda.Api/Endpoints/SolicitacoesVendaEndpoints.cs`, no método `ParaDominio`, troque `Documento.Normalizar` por `Cpf.Normalizar`:

```csharp
        DocumentoCliente: Cpf.Normalizar(request.DocumentoCliente),
```

- [ ] **Step 7: Atualizar as mensagens nos testes existentes**

Em `tests/SolicitacoesVenda.Tests/Unit/SolicitacaoVendaValidatorTests.cs`, toda ocorrência de `"CPF ou CNPJ inválido."` vira `"CPF inválido."`. São duas: em `DocumentoInvalidoEhRejeitado` e em `AgregaViolacoesDeTodasAsRegras`.

Em `tests/SolicitacoesVenda.Tests/Integration/SolicitacoesVendaEndpointTests.cs`, mesma troca em `RejeitaDocumentoInvalidoComStatus400`.

Ainda em `SolicitacoesVendaEndpointTests.cs`, o teste `AceitaSolicitacoesDeDocumentosDiferentes` usa `"11.222.333/0001-81"` como terceiro documento válido. Esse CNPJ agora é rejeitado. Substitua aquele terceiro POST e sua asserção por um caso que prova a nova regra:

```csharp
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
```

E `AceitaSolicitacoesDeDocumentosDiferentes` passa a usar só os dois CPFs válidos (`529.982.247-25` e `111.444.777-35`), removendo o terceiro POST e a terceira asserção.

- [ ] **Step 8: Verificar o repositório**

Em `tests/SolicitacoesVenda.Tests/Unit/InMemorySolicitacaoVendaRepositoryTests.cs`, o teste `AceitaDocumentosDiferentes` usa `"11222333000181"` como chave. O repositório **não valida** — ele só usa a string como chave — então o teste passa de qualquer jeito. Mas usar um valor que a API inteira rejeita é enganoso. Troque por um terceiro CPF válido: `"52998224725"`, `"11144477735"` e `"12345678909"`.

`12345678909` é um CPF válido — confira: pesos 10..2 sobre `123456789` somam 210; `210*10 % 11 % 10 = 0` = dígito 10 (`0`); pesos 11..2 sobre `1234567890` somam 255; `255*10 % 11 % 10 = 9` = dígito 11 (`9`).

- [ ] **Step 9: Rodar a suíte inteira**

Run: `dotnet test`
Expected: PASS. A contagem cai: `CpfCnpjTests` (19) e `DocumentoTests` (12) somavam 31 e saem; `CpfTests` entra com 23. Reporte o número que observar — não ajuste asserção nenhuma para bater com uma expectativa.

- [ ] **Step 10: Commit**

```bash
git add -A src tests
git commit -m "feat: aceita apenas CPF, colapsando Documento e CpfCnpj em Cpf"
```

---

### Task 2: Renomear `documentoCliente` para `cpfCliente`

**Files:**
- Modify: `src/SolicitacoesVenda.Api/Contracts/SolicitacaoVendaRequest.cs`
- Modify: `src/SolicitacoesVenda.Api/Contracts/SolicitacaoVendaResponse.cs`
- Modify: `src/SolicitacoesVenda.Api/Domain/SolicitacaoVenda.cs`
- Modify: `src/SolicitacoesVenda.Api/Storage/ISolicitacaoVendaRepository.cs`
- Modify: `src/SolicitacoesVenda.Api/Validation/SolicitacaoVendaValidator.cs`
- Modify: `src/SolicitacoesVenda.Api/Endpoints/SolicitacoesVendaEndpoints.cs`
- Modify: `tests/SolicitacoesVenda.Tests/Unit/SolicitacaoVendaValidatorTests.cs`
- Modify: `tests/SolicitacoesVenda.Tests/Unit/InMemorySolicitacaoVendaRepositoryTests.cs`
- Modify: `tests/SolicitacoesVenda.Tests/Integration/SolicitacoesVendaEndpointTests.cs`
- Modify: `tests/SolicitacoesVenda.Tests/Integration/EntradaHostilTests.cs`
- Modify: `README.md`

**Interfaces:**
- Consumes: `Cpf.Normalizar` e `Cpf.EhValido` da Task 1.
- Produces:
  - `record SolicitacaoVendaRequest(string? CpfCliente, string? NomeCliente, string? EmailCliente, DateOnly? DataDesejadaInstalacao, IReadOnlyList<ItemRequest?>? Itens, decimal? ValorTotal)`
  - `record SolicitacaoVendaResponse(Guid Id, string CpfCliente, string NomeCliente, string EmailCliente, DateOnly DataDesejadaInstalacao, IReadOnlyList<ItemResponse> Itens, decimal ValorTotal)`
  - `record SolicitacaoVenda(Guid Id, string CpfCliente, string NomeCliente, string EmailCliente, DateOnly DataDesejadaInstalacao, IReadOnlyList<ItemSolicitacao> Itens, decimal ValorTotal)`
  - chave de erro `cpfCliente`

Esta task é mecânica e de superfície ampla. **Não mude comportamento nenhum** — só nomes. Se um teste falhar por outro motivo que não o nome, pare e reporte.

- [ ] **Step 1: Renomear nos três records**

`src/SolicitacoesVenda.Api/Contracts/SolicitacaoVendaRequest.cs` — o primeiro parâmetro passa de `string? DocumentoCliente` para `string? CpfCliente`.

`src/SolicitacoesVenda.Api/Contracts/SolicitacaoVendaResponse.cs` — em `SolicitacaoVendaResponse`, `string DocumentoCliente` vira `string CpfCliente`.

`src/SolicitacoesVenda.Api/Domain/SolicitacaoVenda.cs` — `string DocumentoCliente` vira `string CpfCliente`.

O JSON acompanha automaticamente: o `System.Text.Json` do ASP.NET usa camelCase da propriedade, então `CpfCliente` serializa como `cpfCliente`.

- [ ] **Step 2: Rodar o build para deixar o compilador listar os call sites**

Run: `dotnet build`
Expected: FAIL, com erros `CS0117`/`CS1739` apontando cada uso de `DocumentoCliente`. Use essa lista como roteiro — é mais confiável que procurar à mão.

- [ ] **Step 3: Atualizar validador, endpoint e repositório**

Em `src/SolicitacoesVenda.Api/Validation/SolicitacaoVendaValidator.cs`, dentro de `Validate` e de `ValidarCpf`:

```csharp
        ValidarCpf(request.CpfCliente, resultado);
```

```csharp
    private static void ValidarCpf(string? cpf, ValidationResult resultado)
    {
        if (string.IsNullOrWhiteSpace(cpf))
        {
            resultado.Adicionar("cpfCliente", CampoObrigatorio);
            return;
        }

        if (!Cpf.EhValido(cpf))
        {
            resultado.Adicionar("cpfCliente", "CPF inválido.");
        }
    }
```

Em `src/SolicitacoesVenda.Api/Endpoints/SolicitacoesVendaEndpoints.cs`:

```csharp
        CpfCliente: Cpf.Normalizar(request.CpfCliente),
```

```csharp
            return Results.Problem(
                title: "Solicitação duplicada",
                detail: $"Já existe uma solicitação de venda para o CPF {solicitacao.CpfCliente}.",
                statusCode: StatusCodes.Status409Conflict);
```

E em `ParaResposta`, o segundo argumento posicional passa a ser `solicitacao.CpfCliente`.

Em `src/SolicitacoesVenda.Api/Storage/ISolicitacaoVendaRepository.cs` e `InMemorySolicitacaoVendaRepository.cs`, atualize o comentário de doc e a expressão da chave para `solicitacao.CpfCliente`.

- [ ] **Step 4: Atualizar os testes**

Em todos os arquivos de teste, troque:
- o argumento nomeado `DocumentoCliente:` por `CpfCliente:`
- a propriedade JSON `documentoCliente = ` por `cpfCliente = `
- a chave `GetProperty("documentoCliente")` por `GetProperty("cpfCliente")`
- a asserção `raiz.GetProperty("documentoCliente")` na resposta 201 por `cpfCliente`

Em `SolicitacoesVendaEndpointTests.cs`, o helper `CorpoValido` tem o parâmetro `documento`; renomeie para `cpf` e ajuste as chamadas nomeadas (`CorpoValido(documento: …)` → `CorpoValido(cpf: …)`).

Renomeie também os testes cujo nome fala em "documento", para não deixar vocabulário morto: `RejeitaDocumentoInvalidoComStatus400` → `RejeitaCpfInvalidoComStatus400`; `AceitaSolicitacoesDeDocumentosDiferentes` → `AceitaSolicitacoesDeCpfsDiferentes`; `DocumentoInvalidoRetorna400MesmoQuandoJaExisteSolicitacao` → `CpfInvalidoRetorna400MesmoQuandoJaExisteSolicitacao`; `DetectaDuplicidadeMesmoComMascaraDiferente` fica como está. No validador: `DocumentoAusenteEhObrigatorio` → `CpfAusenteEhObrigatorio`, `DocumentoVazioEhObrigatorio` → `CpfVazioEhObrigatorio`, `DocumentoInvalidoEhRejeitado` → `CpfInvalidoEhRejeitado`. No repositório: `AceitaDocumentosDiferentes` → `AceitaCpfsDiferentes`, `RejeitaSegundaSolicitacaoDoMesmoDocumento` → `RejeitaSegundaSolicitacaoDoMesmoCpf`, `AceitaAPrimeiraSolicitacaoDeUmDocumento` → `AceitaAPrimeiraSolicitacaoDeUmCpf`.

Em `EntradaHostilTests.cs`, os corpos são **strings JSON cruas** — o compilador não vai avisar. Procure `documentoCliente` literalmente em cada string e troque, inclusive no caso do corpo truncado (`"{ \"documentoCliente\": "` → `"{ \"cpfCliente\": "`).

Em `SolicitacoesVendaEndpointTests.cs`, o teste do 409 assere o texto do detalhe. Atualize:

```csharp
        Assert.Equal(
            "Já existe uma solicitação de venda para o CPF 52998224725.",
            corpo.RootElement.GetProperty("detail").GetString());
```

- [ ] **Step 5: Verificar que nada ficou para trás**

```bash
grep -rn "documentoCliente\|DocumentoCliente" --include=*.cs src tests
```

Expected: nenhuma saída. Se sobrar algo, é um caso que o compilador não pegou — string crua ou comentário.

- [ ] **Step 6: Rodar a suíte inteira**

Run: `dotnet test`
Expected: PASS, com o mesmo número de testes do fim da Task 1. Esta task não adiciona nem remove teste.

- [ ] **Step 7: Atualizar o README**

Em `README.md`, no exemplo de corpo JSON, `"documentoCliente"` vira `"cpfCliente"`. Na lista de regras, a linha do documento passa a:

```markdown
- O `cpfCliente` precisa ser um CPF válido (aceita com ou sem máscara). CNPJ não é aceito
```

E a linha de duplicidade passa a falar em CPF:

```markdown
- Um CPF pode ter no máximo uma solicitação registrada
```

- [ ] **Step 8: Commit**

```bash
git add -A src tests README.md
git commit -m "feat!: renomeia documentoCliente para cpfCliente no contrato"
```

---

### Task 3: Domain/DiasUteis

**Files:**
- Create: `src/SolicitacoesVenda.Api/Domain/DiasUteis.cs`
- Create: `tests/SolicitacoesVenda.Tests/Unit/DiasUteisTests.cs`

**Interfaces:**
- Consumes: nada.
- Produces:
  - `static bool SolicitacoesVenda.Api.Domain.DiasUteis.EhDiaUtil(DateOnly data)` — `false` para sábado e domingo, `true` para o resto.
  - `static DateOnly SolicitacoesVenda.Api.Domain.DiasUteis.Adicionar(DateOnly inicio, int quantidade)` — avança `quantidade` dias úteis a partir de `inicio`, **sem contar o próprio `inicio`**. `quantidade` zero devolve `inicio` inalterado, mesmo que `inicio` seja fim de semana. Negativo lança `ArgumentOutOfRangeException`.

Este tipo é calendário puro: não conhece regra de negócio, não conhece relógio, não conhece feriado. Feriado conta como dia útil — decisão registrada na spec.

- [ ] **Step 1: Escrever os testes que falham**

Arquivo `tests/SolicitacoesVenda.Tests/Unit/DiasUteisTests.cs`:

```csharp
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
    [InlineData("2026-07-31", 5, "2026-08-07")]  // sexta, atravessa dois fins de semana
    [InlineData("2026-08-01", 5, "2026-08-07")]  // sabado
    [InlineData("2026-08-02", 5, "2026-08-07")]  // domingo
    [InlineData("2026-07-31", 1, "2026-08-03")]  // sexta + 1 cai na segunda
    [InlineData("2026-07-30", 2, "2026-08-03")]  // atravessa a virada de mes
    [InlineData("2026-12-31", 2, "2027-01-04")]  // atravessa a virada de ano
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
```

- [ ] **Step 2: Rodar para confirmar que falha**

Run: `dotnet test --filter "FullyQualifiedName~DiasUteisTests"`
Expected: FAIL na compilação — `The name 'DiasUteis' does not exist`.

- [ ] **Step 3: Implementar**

Arquivo `src/SolicitacoesVenda.Api/Domain/DiasUteis.cs`:

```csharp
namespace SolicitacoesVenda.Api.Domain;

/// <summary>
/// Calendario puro: reconhece dia util e avanca dias uteis. Dia util e segunda a
/// sexta — feriado conta como dia util, simplificacao deliberada registrada na
/// spec. Nao conhece regra de negocio nem relogio.
/// </summary>
public static class DiasUteis
{
    public static bool EhDiaUtil(DateOnly data) =>
        data.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday);

    /// <summary>
    /// Avanca <paramref name="quantidade"/> dias uteis a partir de
    /// <paramref name="inicio"/>, sem contar o proprio <paramref name="inicio"/>.
    /// Comecando numa quarta e avancando 5, devolve a quarta seguinte.
    /// Quantidade zero devolve <paramref name="inicio"/> inalterado, mesmo que
    /// caia em fim de semana.
    /// </summary>
    public static DateOnly Adicionar(DateOnly inicio, int quantidade)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(quantidade);

        var data = inicio;
        var restantes = quantidade;

        while (restantes > 0)
        {
            data = data.AddDays(1);

            if (EhDiaUtil(data))
            {
                restantes--;
            }
        }

        return data;
    }
}
```

- [ ] **Step 4: Rodar para confirmar que passa**

Run: `dotnet test --filter "FullyQualifiedName~DiasUteisTests"`
Expected: PASS, 18 testes.

- [ ] **Step 5: Rodar a suíte inteira e commitar**

```bash
dotnet test
git add src/SolicitacoesVenda.Api/Domain/DiasUteis.cs tests/SolicitacoesVenda.Tests/Unit/DiasUteisTests.cs
git commit -m "feat: helper de calendario de dias uteis"
```

Expected: PASS, 18 testes a mais que ao fim da Task 2.

---

### Task 4: Antecedência de 5 dias úteis e instalação em dia útil

**Files:**
- Modify: `src/SolicitacoesVenda.Api/Validation/SolicitacaoVendaValidator.cs` (método `ValidarData`)
- Modify: `tests/SolicitacoesVenda.Tests/Unit/SolicitacaoVendaValidatorTests.cs`
- Modify: `tests/SolicitacoesVenda.Tests/Integration/SolicitacoesVendaEndpointTests.cs`
- Modify: `README.md`

**Interfaces:**
- Consumes: `DiasUteis.EhDiaUtil(DateOnly)` e `DiasUteis.Adicionar(DateOnly, int)` da Task 3; `ValidationResult.Adicionar` já existente.
- Produces: nenhuma assinatura nova. `Validate` continua com a mesma assinatura.

**Regras exatas:**
- data ausente → `Campo obrigatório.`
- data cai em sábado ou domingo → `A data de instalação deve cair em um dia útil.`
- data anterior ao 5º dia útil → `A data de instalação exige ao menos 5 dias úteis de antecedência (a partir de DD/MM/AAAA).`, com a primeira data aceita formatada `dd/MM/yyyy` em `pt-BR` explícito
- as duas últimas são **independentes e agregadas**: um sábado cedo demais reporta as duas
- a regra antiga "deve ser futura" some — o 5º dia útil já é sempre futuro

- [ ] **Step 1: Substituir os testes de data no validador**

Em `tests/SolicitacoesVenda.Tests/Unit/SolicitacaoVendaValidatorTests.cs`, **apague** os três testes que descrevem a regra antiga: `DataNoPassadoEhRejeitada`, `DataDeHojeEhRejeitada` e `DataDeAmanhaEhAceita`. Eles afirmam um comportamento que deixa de existir; não tente adaptá-los.

Mantenha `DataAusenteEhObrigatoria` como está.

Acrescente ao final da classe:

```csharp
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
```

A ordem das mensagens em `SabadoCedoDemaisReportaAsDuasViolacoes` é a ordem em que o validador as adiciona: dia útil primeiro, antecedência depois.

- [ ] **Step 2: Corrigir o teste de agregação geral**

Ainda em `SolicitacaoVendaValidatorTests.cs`, o teste `AgregaViolacoesDeTodasAsRegras` usa `DataDesejadaInstalacao: Hoje` e espera a mensagem antiga `"A data desejada de instalação deve ser futura."`. Hoje é quarta 29/07 — dia útil, mas sem antecedência. Troque a mensagem esperada por:

```csharp
        Assert.Equal(
            ["A data de instalação exige ao menos 5 dias úteis de antecedência (a partir de 05/08/2026)."],
            erros["dataDesejadaInstalacao"]);
```

- [ ] **Step 3: Rodar para confirmar que falha**

Run: `dotnet test --filter "FullyQualifiedName~SolicitacaoVendaValidatorTests"`
Expected: FAIL. Os testes novos de antecedência falham porque a regra não existe (a data `2026-08-04` hoje é aceita, então `erros["dataDesejadaInstalacao"]` lança `KeyNotFoundException`); os de fim de semana idem; `AgregaViolacoesDeTodasAsRegras` falha na comparação de mensagem.

- [ ] **Step 4: Implementar a nova regra**

Em `src/SolicitacoesVenda.Api/Validation/SolicitacaoVendaValidator.cs`, acrescente a constante junto das outras:

```csharp
    internal const int DiasUteisDeAntecedencia = 5;
```

E substitua o método `ValidarData` inteiro por:

```csharp
    /// <summary>
    /// Duas regras independentes, ambas reportadas: a data precisa cair em dia
    /// util e precisa ter a antecedencia minima. Um sabado cedo demais viola as
    /// duas.
    /// </summary>
    private static void ValidarData(DateOnly? data, DateOnly hoje, ValidationResult resultado)
    {
        if (data is null)
        {
            resultado.Adicionar("dataDesejadaInstalacao", CampoObrigatorio);
            return;
        }

        if (!DiasUteis.EhDiaUtil(data.Value))
        {
            resultado.Adicionar(
                "dataDesejadaInstalacao",
                "A data de instalação deve cair em um dia útil.");
        }

        var primeiraDataAceita = DiasUteis.Adicionar(hoje, DiasUteisDeAntecedencia);

        if (data.Value < primeiraDataAceita)
        {
            var limite = primeiraDataAceita.ToString(
                "dd/MM/yyyy",
                CultureInfo.GetCultureInfo("pt-BR"));

            resultado.Adicionar(
                "dataDesejadaInstalacao",
                $"A data de instalação exige ao menos {DiasUteisDeAntecedencia} dias úteis de antecedência (a partir de {limite}).");
        }
    }
```

`System.Globalization` já está importado no topo do arquivo.

- [ ] **Step 5: Rodar para confirmar que passa**

Run: `dotnet test --filter "FullyQualifiedName~SolicitacaoVendaValidatorTests"`
Expected: PASS.

- [ ] **Step 6: Atualizar os testes de integração**

Em `tests/SolicitacoesVenda.Tests/Integration/SolicitacoesVendaEndpointTests.cs`, substitua `RejeitaDataNaoFuturaComStatus400` (que usa `2026-07-28` e `2026-07-29` e espera a mensagem antiga) por dois testes:

```csharp
    [Theory]
    [InlineData("2026-07-30")]  // amanha: so 1 dia util de antecedencia
    [InlineData("2026-08-04")]  // 4o dia util
    public async Task RejeitaDataSemAntecedenciaMinimaComStatus400(string data)
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        var resposta = await client.PostAsJsonAsync(Rota, CorpoValido(data: data));

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);

        using var corpo = await LerJsonAsync(resposta);

        // Ambas as datas do Theory sao dias uteis, entao a unica violacao e a de
        // antecedencia — por isso a asserção pode ser exata no indice 0.
        Assert.Equal(
            "A data de instalação exige ao menos 5 dias úteis de antecedência (a partir de 05/08/2026).",
            corpo.RootElement
                .GetProperty("errors")
                .GetProperty("dataDesejadaInstalacao")[0]
                .GetString());
    }

    [Fact]
    public async Task RejeitaDataEmFimDeSemanaComStatus400()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        var resposta = await client.PostAsJsonAsync(Rota, CorpoValido(data: "2026-08-08"));

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);

        using var corpo = await LerJsonAsync(resposta);
        Assert.Equal(
            "A data de instalação deve cair em um dia útil.",
            corpo.RootElement
                .GetProperty("errors")
                .GetProperty("dataDesejadaInstalacao")[0]
                .GetString());
    }
```


- [ ] **Step 7: Consertar o teste de fuso horário**

Ainda em `SolicitacoesVendaEndpointTests.cs`, o teste `HojeSegueOCalendarioDeSaoPauloENaoOUtc` posta `2026-07-29`, que a nova regra rejeita. Ele continua discriminando fuso, com outra data e outro raciocínio. Substitua o corpo e o comentário por:

```csharp
    /// <summary>
    /// 2026-07-29T02:00:00Z ainda e terca 28/07 as 23h em Sao Paulo. Contando a
    /// partir de terca 28, o 5o dia util e terca 04/08 (qua 29 = 1, qui 30 = 2,
    /// sex 31 = 3, seg 03 = 4, ter 04 = 5). Em UTC o servidor veria quarta 29 e o
    /// 5o dia util seria quarta 05/08, rejeitando 04/08. E isso que o teste
    /// discrimina.
    /// </summary>
    [Fact]
    public async Task HojeSegueOCalendarioDeSaoPauloENaoOUtc()
    {
        using var factory = new ApiFactory(
            new DateTimeOffset(2026, 7, 29, 2, 0, 0, TimeSpan.Zero));
        using var client = factory.CreateClient();

        var resposta = await client.PostAsJsonAsync(Rota, CorpoValido(data: "2026-08-04"));

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
    }
```

- [ ] **Step 8: Rodar a suíte inteira**

Run: `dotnet test`
Expected: PASS. Se algum teste que você não tocou falhar, é porque usa uma data que a nova regra rejeita — reporte qual, com a data, em vez de ajustar a asserção.

- [ ] **Step 9: Atualizar o README**

Em `README.md`, na lista de regras, substitua a linha da data de instalação por duas:

```markdown
- A data de instalação precisa cair em um dia útil (segunda a sexta)
- A data de instalação precisa ter ao menos 5 dias úteis de antecedência. Feriado conta como dia útil
```

- [ ] **Step 10: Commit**

```bash
dotnet test
git add -A src tests README.md
git commit -m "feat!: exige 5 dias uteis de antecedencia e instalacao em dia util"
```

---

## Verificação final

Depois da Task 4, com evidência — não por presunção:

```bash
dotnet build
dotnet test
grep -rn "documentoCliente\|DocumentoCliente\|CpfCnpj\|Documento\." --include=*.cs src tests
```

O `grep` precisa sair vazio: nenhum resquício do nome antigo, do tipo antigo nem de chamada ao tipo apagado.

Suba a API e faça um POST real. A data precisa ter 5 dias úteis de antecedência **em relação à data real de hoje**, não à data fixa dos testes:

```bash
dotnet run --project src/SolicitacoesVenda.Api
```

Em outro terminal, ajustando a porta e escolhendo uma data que seja dia útil com folga:

```bash
curl -i -X POST http://localhost:5202/api/solicitacoes-venda \
  -H "Content-Type: application/json" \
  -d '{"cpfCliente":"529.982.247-25","nomeCliente":"Maria Silva","emailCliente":"maria@exemplo.com","dataDesejadaInstalacao":"2027-03-15","itens":[{"descricao":"Roteador","quantidade":2,"valorUnitario":100.00}],"valorTotal":200.00}'
```

Esperado: `201 Created`, com `cpfCliente` normalizado no corpo. Repetindo: `409 Conflict` citando o CPF. Trocando o CPF por `11.222.333/0001-81`: `400` com `"CPF inválido."` em `cpfCliente`.
