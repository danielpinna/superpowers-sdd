# Solicitações de Venda

API REST para o vendedor registrar solicitações de venda. Armazenamento em
memória — os dados são perdidos quando o processo termina. As solicitações
registradas nunca são removidas: a memória cresce durante toda a vida do
processo, então isto não é adequado para uso em produção sem persistência real.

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

Respostas:

- `201 Created` — solicitação registrada, `id` no corpo
- `400 Bad Request` — `application/problem+json` com todas as violações em `errors`
- `409 Conflict` — já existe solicitação para o mesmo documento

### Regras

- Todos os campos são obrigatórios e a lista precisa de ao menos um item
- O `cpfCliente` precisa ser um CPF válido (aceita com ou sem máscara). CNPJ não é aceito
- A data de instalação precisa cair em um dia útil (segunda a sexta)
- A data de instalação precisa ter ao menos 5 dias úteis de antecedência. Feriado conta como dia útil
- O valor total precisa bater com a soma de `quantidade × valorUnitario` dos itens
- Um CPF pode ter no máximo uma solicitação registrada

Limites de tamanho:

- `itens`: no máximo 100 itens — acima disso só esse erro é reportado, sem os
  erros por item
- `nomeCliente`: no máximo 200 caracteres
- `emailCliente`: no máximo 254 caracteres
- `itens[i].descricao`: no máximo 300 caracteres
- `itens[i].quantidade`: entre 1 e 1.000.000
- `itens[i].valorUnitario`: entre 0,01 e 1.000.000.000,00

Um corpo que não pode ser lido (JSON malformado, tipo trocado, número fora da
faixa) também retorna `400` em `application/problem+json`, com o título
`Solicitação inválida` e um `detail` explicando o problema — sem nome de exceção
nem pilha, em qualquer ambiente.
