# API de Solicitações de Venda — Design

Data: 2026-07-29

## Objetivo

Expor um endpoint REST que permita ao vendedor registrar uma solicitação de venda,
validando os dados recebidos e impedindo solicitações duplicadas. Armazenamento em
memória, sem banco de dados.

## Stack

- .NET 10, ASP.NET Core Minimal API
- Sem dependências externas de runtime: a validação é escrita à mão e o formato de
  erro usa o `ValidationProblemDetails` nativo do ASP.NET
- Testes: xUnit + `Microsoft.AspNetCore.Mvc.Testing`

## Estrutura

```
sdd-super.sln
src/SolicitacoesVenda.Api/
  Program.cs                                  composition root
  Endpoints/SolicitacoesVendaEndpoints.cs     mapeamento da rota
  Contracts/
    SolicitacaoVendaRequest.cs
    ItemRequest.cs
    SolicitacaoVendaResponse.cs
  Domain/
    SolicitacaoVenda.cs
    ItemSolicitacao.cs
    Documento.cs
  Validation/
    CpfCnpj.cs
    SolicitacaoVendaValidator.cs
    ValidationResult.cs
  Storage/
    ISolicitacaoVendaRepository.cs
    InMemorySolicitacaoVendaRepository.cs
tests/SolicitacoesVenda.Tests/
  Unit/CpfCnpjTests.cs
  Unit/SolicitacaoVendaValidatorTests.cs
  Integration/SolicitacoesVendaEndpointTests.cs
```

Cada unidade tem um propósito único e uma responsabilidade que não se sobrepõe às
demais:

- `Documento` normaliza (remove tudo que não é dígito) e é o tipo que carrega o
  documento pelo sistema. Única fonte de normalização.
- `CpfCnpj` decide se um documento já normalizado é válido (dígitos verificadores).
  Função pura, sem estado.
- `SolicitacaoVendaValidator` aplica as regras de negócio e agrega as violações.
- `ISolicitacaoVendaRepository` guarda e detecta duplicidade.
- O endpoint orquestra os quatro e traduz o resultado para HTTP.

## Contrato

### Requisição

`POST /api/solicitacoes-venda`, `Content-Type: application/json`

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

Os DTOs usam propriedades anuláveis para distinguir "campo não enviado" de
"campo enviado com valor zerado". Nada anulável vaza para o domínio: o validador
roda antes da construção da entidade.

### Resposta 201 Created

Sem header `Location` — não há endpoint `GET` de leitura neste escopo, e apontar
para uma rota inexistente seria pior que omitir o header. O identificador volta
no corpo.

```json
{
  "id": "b3f1c0de-0000-4000-8000-000000000000",
  "documentoCliente": "52998224725",
  "nomeCliente": "Maria Silva",
  "emailCliente": "maria@exemplo.com",
  "dataDesejadaInstalacao": "2026-09-15",
  "itens": [
    { "descricao": "Roteador Wi-Fi 6", "quantidade": 2, "valorUnitario": 100.00 }
  ],
  "valorTotal": 200.00
}
```

O documento retorna normalizado (somente dígitos).

### Resposta 400 Bad Request

`application/problem+json`, com **todas** as violações agregadas numa única
resposta. O vendedor não precisa reenviar várias vezes para descobrir cada
problema.

```json
{
  "title": "Solicitação inválida",
  "status": 400,
  "errors": {
    "documentoCliente": ["CPF ou CNPJ inválido."],
    "dataDesejadaInstalacao": ["A data desejada de instalação deve ser futura."],
    "valorTotal": ["Não corresponde à soma dos itens (esperado 250,00)."]
  }
}
```

JSON malformado e campos ausentes produzem o mesmo 400, com a mensagem
`"Campo obrigatório."` no campo correspondente.

### Resposta 409 Conflict

```json
{
  "title": "Solicitação duplicada",
  "status": 409,
  "detail": "Já existe uma solicitação de venda para o documento 52998224725."
}
```

## Regras de validação

| Campo | Regra | Mensagem |
|---|---|---|
| `documentoCliente` | obrigatório; após normalização, CPF (11 dígitos) ou CNPJ (14 dígitos) com dígitos verificadores válidos | `Campo obrigatório.` / `CPF ou CNPJ inválido.` |
| `nomeCliente` | obrigatório, não vazio nem só espaços | `Campo obrigatório.` |
| `emailCliente` | obrigatório, formato de e-mail válido | `Campo obrigatório.` / `E-mail inválido.` |
| `dataDesejadaInstalacao` | obrigatória, estritamente maior que hoje | `Campo obrigatório.` / `A data desejada de instalação deve ser futura.` |
| `itens` | obrigatória, ao menos um item | `Informe ao menos um item.` |
| `itens[i].descricao` | obrigatória, não vazia | `Campo obrigatório.` |
| `itens[i].quantidade` | inteiro maior que zero | `A quantidade deve ser maior que zero.` |
| `itens[i].valorUnitario` | maior que zero | `O valor unitário deve ser maior que zero.` |
| `valorTotal` | obrigatório; igual à soma dos itens | `Campo obrigatório.` / `Não corresponde à soma dos itens (esperado X).` |

Erros de item são reportados com chave indexada, ex.: `itens[0].quantidade`.

### Decisões semânticas

**Dinheiro** usa `decimal`, nunca `double`. A soma é
`Σ round(quantidade × valorUnitario, 2)` (`MidpointRounding.AwayFromZero`),
comparada por igualdade exata com `round(valorTotal, 2)`. Sem tolerância: com
`decimal` e arredondamento explícito, a comparação é determinística.

**A data** é `DateOnly`. "Futura" exclui hoje: `data > hoje`. A data de hoje vem
de um `TimeProvider` injetado (`TimeProvider.System` em produção, um provider
fixo nos testes), para que os testes não dependam do relógio real nem quebrem à
meia-noite. `hoje` é derivado de `GetUtcNow()`.

**O documento** é normalizado removendo tudo que não é dígito antes de validar e
antes de virar chave de duplicidade. Logo `529.982.247-25` e `52998224725` são o
mesmo cliente.

**CPF/CNPJ**: 11 dígitos validam pelos dígitos verificadores de CPF, 14 pelos de
CNPJ; qualquer outro tamanho é inválido. Sequências de dígitos idênticos
(`11111111111`, `00000000000000`) são rejeitadas mesmo quando os dígitos
verificadores fecham matematicamente.

**Validação de itens não interrompe a validação dos demais campos** — todas as
regras rodam e o resultado é agregado.

**A comparação do `valorTotal` com a soma só acontece quando a lista de itens tem
ao menos um item e todos passaram na validação.** Se algum item é inválido, a soma
não é confiável e o erro dos itens já explica o problema — reportar também uma
divergência de total seria ruído. `valorTotal` ausente continua sendo reportado
como obrigatório em qualquer cenário.

## Duplicidade

Uma solicitação é duplicada quando já existe outra com o **mesmo documento
normalizado**, independentemente de data, itens ou valor. Um documento = no
máximo uma solicitação registrada.

`InMemorySolicitacaoVendaRepository` usa
`ConcurrentDictionary<string, SolicitacaoVenda>` com o documento normalizado
como chave, registrado como singleton. A checagem e a inserção são uma única
operação atômica (`TryAdd`), sem janela entre "consultar" e "gravar" sob
requisições concorrentes. `TryAdd` retornando `false` é o sinal de duplicidade
que o endpoint traduz em 409.

A interface `ISolicitacaoVendaRepository` existe para que os testes de integração
isolem o estado entre fixtures.

## Fluxo do endpoint

1. Desserializa o corpo. Falha de parse → 400.
2. `SolicitacaoVendaValidator.Validate(request, hoje)` → se houver violações, 400
   com todas elas.
3. Constrói `SolicitacaoVenda` com `id` novo e documento normalizado.
4. `repository.TryAdd(...)` → `false` significa duplicado → 409.
5. 201 com o corpo da resposta.

A ordem importa: validação de formato vem antes da checagem de duplicidade, então
um documento inválido retorna 400 (e não 409), mesmo que já exista algo parecido
armazenado.

## Estratégia de testes

Desenvolvimento por TDD: teste falhando, implementação, verde.

**Unitários — `CpfCnpjTests`**: CPF válido com e sem máscara; CNPJ válido com e
sem máscara; dígito verificador incorreto em cada um; dígitos repetidos;
comprimento inválido (10, 12, 15 dígitos); string vazia; string com letras.

**Unitários — `SolicitacaoVendaValidatorTests`**: caminho feliz sem violações; um
teste por regra violada isoladamente (cada linha da tabela acima); data de hoje
rejeitada; data de amanhã aceita; total divergente por centavos; uma requisição
com múltiplas violações simultâneas provando a agregação; violação em item de
índice 1 reportada como `itens[1]`.

**Integração — `SolicitacoesVendaEndpointTests`** (via `WebApplicationFactory`,
HTTP real, `TimeProvider` fixo):

- 201 no caminho feliz, com `id` no corpo e documento normalizado
- 400 para documento inválido
- 400 para data no passado e 400 para data de hoje
- 400 para valor total divergente
- 400 para lista de itens vazia
- 400 para campo obrigatório ausente
- 400 para JSON malformado
- 400 agregando várias violações no mesmo `errors`
- 409 no segundo POST com o mesmo documento
- 409 quando o segundo POST usa o mesmo documento com máscara diferente
- 201 quando dois documentos diferentes registram solicitações

## Fora de escopo

Autenticação e identificação do vendedor; persistência real; endpoint `GET` de
leitura; listagem e paginação; atualização ou cancelamento de solicitação.
