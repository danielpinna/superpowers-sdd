# API de Solicitações de Venda — Design

Data: 2026-07-29

## Histórico de mudanças

**2026-07-30 — mudança de regras de negócio.** Duas alterações no contrato:

1. **CNPJ deixou de ser aceito.** Só CPF. O campo `documentoCliente` foi renomeado
   para `cpfCliente` em requisição, resposta e chaves de erro, e a propriedade
   `SolicitacaoVenda.DocumentoCliente` do registro de domínio virou `CpfCliente`.
   `Domain/Documento` e `Validation/CpfCnpj` foram colapsados em `Domain/Cpf` — a
   separação entre normalizar e validar existia porque a normalização era
   compartilhada entre dois validadores, e esse motivo deixou de existir.
2. **A data de instalação passou a exigir 5 dias úteis de antecedência** e a cair
   ela mesma em dia útil. A regra anterior ("estritamente maior que hoje") foi
   removida por redundância.

Estas são mudanças **incompatíveis** com a versão anterior: um cliente que envie
`documentoCliente` receberá `"Campo obrigatório."` em `cpfCliente`.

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
  Endpoints/CorpoInvalidoExceptionHandler.cs  400 para corpo ilegível
  Contracts/
    SolicitacaoVendaRequest.cs
    ItemRequest.cs
    SolicitacaoVendaResponse.cs
  Domain/
    SolicitacaoVenda.cs
    ItemSolicitacao.cs
    Cpf.cs
    DiasUteis.cs
    Dinheiro.cs
  Validation/
    SolicitacaoVendaValidator.cs
    ValidationResult.cs
  Storage/
    ISolicitacaoVendaRepository.cs
    InMemorySolicitacaoVendaRepository.cs
tests/SolicitacoesVenda.Tests/
  Unit/CpfTests.cs
  Unit/DiasUteisTests.cs
  Unit/SolicitacaoVendaValidatorTests.cs
  Unit/InMemorySolicitacaoVendaRepositoryTests.cs
  Integration/SolicitacoesVendaEndpointTests.cs
  Integration/EntradaHostilTests.cs
```

Cada unidade tem um propósito único e uma responsabilidade que não se sobrepõe às
demais:

- `Cpf` sabe o que é um CPF: normaliza (remove tudo que não é dígito) e valida os
  dígitos verificadores. Única fonte de normalização e de verdade sobre validade.
  Sem estado.
- `DiasUteis` é calendário puro: reconhece dia útil e avança N dias úteis a partir
  de uma data. Não conhece regra de negócio nem relógio.
- `Dinheiro` é a única fonte de arredondamento monetário.
- `SolicitacaoVendaValidator` aplica as regras de negócio e agrega as violações.
- `ISolicitacaoVendaRepository` guarda e detecta duplicidade.
- O endpoint orquestra e traduz o resultado para HTTP.

## Contrato

### Requisição

`POST /api/solicitacoes-venda`, `Content-Type: application/json`

```json
{
  "cpfCliente": "529.982.247-25",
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
  "cpfCliente": "52998224725",
  "nomeCliente": "Maria Silva",
  "emailCliente": "maria@exemplo.com",
  "dataDesejadaInstalacao": "2026-09-15",
  "itens": [
    { "descricao": "Roteador Wi-Fi 6", "quantidade": 2, "valorUnitario": 100.00 }
  ],
  "valorTotal": 200.00
}
```

O CPF retorna normalizado (somente dígitos).

### Resposta 400 Bad Request

`application/problem+json`, com **todas** as violações agregadas numa única
resposta. O vendedor não precisa reenviar várias vezes para descobrir cada
problema.

```json
{
  "title": "Solicitação inválida",
  "status": 400,
  "errors": {
    "cpfCliente": ["CPF inválido."],
    "dataDesejadaInstalacao": [
      "A data de instalação exige ao menos 5 dias úteis de antecedência (a partir de 05/08/2026)."
    ],
    "valorTotal": ["Não corresponde à soma dos itens (esperado 250,00)."]
  }
}
```

Campos ausentes produzem esse formato: uma entrada em `errors` por campo, com a
mensagem `"Campo obrigatório."`.

Um corpo que **não chega a ser desserializado** — JSON truncado, tipo trocado
(`"itens": {}`), valor não parseável (`"dataDesejadaInstalacao": "nao-e-data"`),
número fora da faixa do tipo — não tem "campo correspondente" para acusar. Nesse
caso o ASP.NET lança `BadHttpRequestException` na ligação do parâmetro, e um
`IExceptionHandler` registrado (`CorpoInvalidoExceptionHandler`) traduz isso para
um 400 em `application/problem+json` com o mesmo `title` e um `detail`
explicativo, sem `errors`:

```json
{
  "title": "Solicitação inválida",
  "status": 400,
  "detail": "Não foi possível ler o corpo da requisição. Verifique se o JSON está bem formado e se os valores têm o tipo esperado."
}
```

O tratador vale para **todos os ambientes**: nem em Development o cliente recebe
nome de exceção ou pilha.

### Resposta 409 Conflict

```json
{
  "title": "Solicitação duplicada",
  "status": 409,
  "detail": "Já existe uma solicitação de venda para o CPF ***.982.247-**."
}
```

O CPF vem **mascarado** no `detail` — `Domain/Cpf.Mascarar` esconde os três
primeiros dígitos e os dois verificadores. CPF é dado pessoal e este corpo de
erro acaba em log de proxy e trace de APM; a resposta 201, que o próprio
chamador enviou e precisa de volta, continua trazendo o CPF completo.

## Regras de validação

| Campo | Regra | Mensagem |
|---|---|---|
| `cpfCliente` | obrigatório; após normalização, CPF válido — 11 dígitos com dígitos verificadores corretos | `Campo obrigatório.` / `CPF inválido.` |
| `nomeCliente` | obrigatório, não vazio nem só espaços; no máximo 200 caracteres | `Campo obrigatório.` / `O nome deve ter no máximo 200 caracteres.` |
| `emailCliente` | obrigatório, no máximo 254 caracteres, formato de e-mail válido (nenhum caractere de espaço em branco é aceito, inclusive CR/LF) | `Campo obrigatório.` / `O e-mail deve ter no máximo 254 caracteres.` / `E-mail inválido.` |
| `dataDesejadaInstalacao` | obrigatória; precisa cair em dia útil; precisa ter ao menos 5 dias úteis de antecedência | `Campo obrigatório.` / `A data de instalação deve cair em um dia útil.` / `A data de instalação exige ao menos 5 dias úteis de antecedência (a partir de DD/MM/AAAA).` |
| `itens` | obrigatória, ao menos um item, no máximo 100 | `Informe ao menos um item.` / `Informe no máximo 100 itens.` |
| `itens[i]` | o elemento não pode ser `null` | `Campo obrigatório.` |
| `itens[i].descricao` | obrigatória, não vazia; no máximo 300 caracteres | `Campo obrigatório.` / `A descrição deve ter no máximo 300 caracteres.` |
| `itens[i].quantidade` | inteiro maior que zero e no máximo 1.000.000 | `A quantidade deve ser maior que zero.` / `A quantidade deve estar entre 1 e 1.000.000.` |
| `itens[i].valorUnitario` | maior que zero e no máximo 1.000.000.000,00 | `O valor unitário deve ser maior que zero.` / `O valor unitário deve estar entre 0,01 e 1.000.000.000,00.` |
| `valorTotal` | obrigatório; igual à soma dos itens | `Campo obrigatório.` / `Não corresponde à soma dos itens (esperado X).` |

Erros de item são reportados com chave indexada, ex.: `itens[0].quantidade`.

**Os limites de tamanho existem por dois motivos.** Primeiro, amplificação de
resposta: uma lista com 100 mil itens inválidos geraria 300 mil entradas em
`errors`. Por isso, quando `itens` passa de 100, o laço por item **não roda** —
só o erro `itens` é reportado, e os itens são tratados como inválidos para a
comparação do total. Segundo, estouro de `decimal`: `quantidade × valorUnitario`
sem teto lança `OverflowException`. Com os tetos, a soma máxima é
100 × 1.000.000 × 1.000.000.000 = 1e17, muito dentro da faixa do `decimal`.

Os limites superiores usam mensagens próprias; os casos de ausente, zero e
negativo continuam com as mensagens originais.

### Decisões semânticas

**Dinheiro** usa `decimal`, nunca `double`. A soma é
`Σ round(quantidade × valorUnitario, 2)` (`MidpointRounding.AwayFromZero`),
comparada por igualdade exata com `round(valorTotal, 2)`. Sem tolerância: com
`decimal` e arredondamento explícito, a comparação é determinística.
`Domain/Dinheiro.Arredondar` é a única fonte desse arredondamento: o validador e
o endpoint chamam o mesmo método, de modo que o valor comparado e o valor
armazenado não podem divergir. `200,004` é aceito contra itens que somam
`200,00` e é armazenado (e devolvido) como `200,00`.

**A data** é `DateOnly`. A data de hoje vem de um `TimeProvider` injetado
(`TimeProvider.System` em produção, um provider fixo nos testes), para que os
testes não dependam do relógio real nem quebrem à meia-noite. O instante vem
sempre de `GetUtcNow()`, mas **o dia do calendário é o de São Paulo**: o instante
é convertido para o fuso `America/Sao_Paulo` (resolvido uma única vez em um
`static readonly`) antes de virar `DateOnly`. A API é escrita em português para
vendedores brasileiros; sem a conversão, entre 21h e meia-noite BRT o servidor já
estaria em "amanhã" e deslocaria em um dia toda a janela de antecedência.

**Dia útil é segunda a sexta. Feriado conta como dia útil.** A regra é puramente
de calendário semanal, sem tabela de feriados. É uma simplificação consciente:
excluir feriados nacionais exigiria calcular a Páscoa (Carnaval, Sexta-feira
Santa e Corpus Christi são móveis) e manter uma tabela, o que tornaria o cálculo
de datas a parte mais complexa do sistema. A consequência aceita é que numa
semana com feriado a antecedência real fica menor que cinco dias de trabalho.

**Antecedência de 5 dias úteis.** A contagem começa no dia seguinte a hoje, e a
data de instalação pode ser o quinto dia útil contado. Com hoje em quarta
29/07/2026: quinta 30/07 é o 1º, sexta 31/07 o 2º, segunda 03/08 o 3º, terça
04/08 o 4º, quarta 05/08 o 5º. A primeira data aceita é **05/08**.

A data de instalação também precisa ser ela mesma um dia útil: um sábado é
rejeitado ainda que esteja bem depois do quinto dia útil. Seria incoerente não
contar fim de semana como prazo e ao mesmo tempo aceitá-lo como dia de
instalação.

As duas violações são independentes e **agregadas**: um sábado cedo demais
reporta as duas mensagens, como qualquer outro par de violações na API.

A regra anterior — "a data precisa ser estritamente maior que hoje" — foi
**removida**. O quinto dia útil é sempre futuro, então a checagem era redundante.

**A data de instalação não tem teto superior.** Todos os outros campos foram
limitados na rodada de endurecimento — nome, e-mail, quantidade de itens,
quantidade e valor unitário — porque sem limite viravam amplificação de
resposta ou estouro de `decimal`. A data não tem nenhum desses riscos:
`DateOnly` é de tamanho fixo e um valor absurdo como `9999-12-31` é aceito e
armazenado sem custo. Um teto seria uma regra de negócio (quão longe no
futuro a empresa aceita agendar), não uma defesa técnica, e não foi pedido. A
assimetria é deliberada.

A data limite dentro da mensagem é formatada `dd/MM/yyyy` com
`CultureInfo.GetCultureInfo("pt-BR")` passada explicitamente, pelo mesmo motivo
que o valor monetário: a cultura do processo não pode influenciar a resposta.

**O CPF** é normalizado removendo tudo que não é dígito antes de validar e antes
de virar chave de duplicidade. Logo `529.982.247-25` e `52998224725` são o mesmo
cliente.

**Validade do CPF**: exatamente 11 dígitos, com os dois dígitos verificadores
corretos. Qualquer outro comprimento é inválido — inclusive 14 dígitos, que antes
era aceito como CNPJ. Sequências de dígitos idênticos (`11111111111`) são
rejeitadas mesmo quando os dígitos verificadores fecham matematicamente.

**Validação de itens não interrompe a validação dos demais campos** — todas as
regras rodam e o resultado é agregado.

**A comparação do `valorTotal` com a soma só acontece quando a lista de itens tem
ao menos um item e todos passaram na validação.** Se algum item é inválido, a soma
não é confiável e o erro dos itens já explica o problema — reportar também uma
divergência de total seria ruído. `valorTotal` ausente continua sendo reportado
como obrigatório em qualquer cenário.

## Duplicidade

Uma solicitação é duplicada quando já existe outra com o **mesmo CPF
normalizado**, independentemente de data, itens ou valor. Um CPF = no máximo uma
solicitação registrada.

`InMemorySolicitacaoVendaRepository` usa
`ConcurrentDictionary<string, SolicitacaoVenda>` com o CPF normalizado como
chave, registrado como singleton. A checagem e a inserção são uma única operação
atômica (`TryAdd`), sem janela entre "consultar" e "gravar" sob requisições
concorrentes. `TryAdd` retornando `false` é o sinal de duplicidade que o endpoint
traduz em 409.

As solicitações **nunca são removidas**: o dicionário cresce pelo tempo de vida do
processo.

A interface `ISolicitacaoVendaRepository` existe para que os testes de integração
isolem o estado entre fixtures.

## Fluxo do endpoint

1. Desserializa o corpo. Falha de parse → 400.
2. `SolicitacaoVendaValidator.Validate(request, hoje)` → se houver violações, 400
   com todas elas.
3. Constrói `SolicitacaoVenda` com `id` novo e CPF normalizado.
4. `repository.TryAdicionar(...)` → `false` significa duplicado → 409.
5. 201 com o corpo da resposta.

A ordem importa: validação de formato vem antes da checagem de duplicidade, então
um CPF inválido retorna 400 (e não 409), mesmo que já exista algo parecido
armazenado.

## Estratégia de testes

Desenvolvimento por TDD: teste falhando, implementação, verde.

**Unitários — `CpfTests`**: CPF válido com e sem máscara; dígito verificador
incorreto no primeiro e no segundo dígito; dígitos repetidos; comprimento
inválido (10, 12, 15 dígitos) e dígitos com ruído que resulta em comprimento
inválido após normalizar; **14 dígitos com CNPJ matematicamente válido, agora
rejeitado** — regressão da mudança de 2026-07-30; string vazia; `null`; string
com letras; `Mascarar` no caminho feliz e no passe adiante defensivo para um
valor que não tem 11 dígitos.

**Unitários — `DiasUteisTests`**: sábado e domingo não são dia útil, segunda a
sexta são; avançar 5 dias úteis a partir de quarta cai na quarta seguinte; a
partir de sexta + 5 cai na sexta seguinte, atravessando um fim de semana; a
partir de sábado e de domingo; avançar zero dias; virada de mês e virada de
ano (01/01 é feriado e conta como dia útil, demonstrando a decisão de não ter
tabela de feriados).

**Unitários — `SolicitacaoVendaValidatorTests`**: caminho feliz sem violações; um
teste por regra violada isoladamente (cada linha da tabela acima); o quarto dia
útil rejeitado e o quinto aceito; sábado rejeitado por não ser dia útil; sábado
cedo demais reportando as duas mensagens; a mensagem de antecedência trazendo a
data limite correta; total divergente por centavos; uma requisição com múltiplas
violações simultâneas provando a agregação; violação em item de índice 1
reportada como `itens[1]`.

**Integração — `SolicitacoesVendaEndpointTests`** (via `WebApplicationFactory`,
HTTP real, `TimeProvider` fixo):

- 201 no caminho feliz, com `id` no corpo e CPF normalizado
- 400 para CPF inválido
- 400 para CNPJ válido enviado em `cpfCliente`
- 400 para data sem a antecedência mínima
- 400 para data em fim de semana
- 400 para valor total divergente
- 400 para lista de itens vazia
- 400 para campo obrigatório ausente
- 400 para JSON malformado
- 400 agregando violações de campos obrigatórios ausentes no mesmo `errors`
- 400 agregando violações de tipos diferentes (CPF, e-mail, data, item) no
  mesmo `errors`
- 409 no segundo POST com o mesmo CPF, com o CPF mascarado no `detail`
- 409 quando o segundo POST usa o mesmo CPF com máscara diferente
- 201 quando dois CPFs diferentes registram solicitações
- `valorTotal` armazenado e devolvido arredondado em duas casas
- "hoje" segue o calendário de São Paulo: com o relógio em `2026-07-29T02:00:00Z`
  (28/07 23h em São Paulo), o quinto dia útil é **04/08** e não 05/08, então
  `2026-08-04` é aceita. Em UTC o servidor veria 29/07 e rejeitaria essa data —
  é isso que o teste discrimina.

**Integração — `EntradaHostilTests`**: corpos JSON escritos à mão, não objetos
anônimos bem formados. Todo Critical encontrado na revisão final era alcançável
por HTTP e invisível para os testes que montavam o corpo a partir de objetos
tipados. Cada caso — `"itens":[null]`, `valorUnitario` estourando o `decimal`,
`quantidade` acima de `int.MaxValue`, mil itens, nome de 100 mil caracteres,
data não parseável, `valorTotal` textual, corpo truncado, `"itens":{}`, corpo
vazio — precisa responder 400 (ou 409), nunca 5xx, e o corpo não pode conter nó
`exception` nem pilha.

## Fora de escopo

Autenticação e identificação do vendedor; persistência real; endpoint `GET` de
leitura; listagem e paginação; atualização ou cancelamento de solicitação;
calendário de feriados.
