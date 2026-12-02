# Quickstart: API de Gestão de Pedidos

Guia para executar e validar a feature de ponta a ponta. Contratos em
[contracts/orders-api.md](contracts/orders-api.md); entidades e seed em [data-model.md](data-model.md).

## Pré-requisitos

- .NET SDK 10.0 (`dotnet --list-sdks` deve listar `10.0.x`).
- Nenhum servidor de banco: o SQLite é um arquivo local (`orders.db`).

## Preparação

```bash
dotnet tool restore                 # instala a ferramenta local dotnet-ef
dotnet restore
dotnet build
dotnet ef database update \
  --project src/OrderManagement.Infrastructure \
  --startup-project src/OrderManagement.Infrastructure   # cria orders.db com o schema e o seed (ou rode a API em Development, que aplica as migrations ao subir)
```

## Testes automatizados

```bash
dotnet test --filter "Category!=Performance"   # execução padrão (tudo, exceto desempenho)
dotnet test tests/OrderManagement.UnitTests    # regras de negócio (Princípio IV)
dotnet test tests/OrderManagement.IntegrationTests --filter "Category!=Performance"   # pipeline HTTP real, SQLite em memória
dotnet test --filter "Category=Performance"    # desempenho com 100.000 pedidos (SC-007), mais lento
```

**Esperado**: todos os testes passam; há ao menos um teste de integração de caminho feliz por endpoint.

## Execução manual

```bash
dotnet run --project src/OrderManagement.Api
```

Use a URL exibida no console (ex.: `http://localhost:5000`) como `$API` nos cenários abaixo.

## Cenários de validação

| # | Cenário | Requisição | Resultado esperado |
|---|---------|------------|--------------------|
| 1 | Criar pedido sem cupom (US1) | `POST $API/api/orders` com o corpo de exemplo do contrato, sem `couponCode` e sem `expectedTotal` | 201; `pricing` = subtotal 45.50, discount 0.00, shippingCost 15.00, total 60.50; `status` `Created`; header `Location` |
| 2 | Consultar pedido (US2) | `GET` na URL do `Location` | 200; mesmos dados; `statusHistory` com 1 entrada, `responsible` `Web` |
| 3 | Cupom percentual (US3) | Criar com `"couponCode": " bemvindo10 "` | 201; discount 4.55; total 55.95; `appliedCoupon.code` `BEMVINDO10` |
| 4 | Cupom inválido (US3) | Criar com `EXPIRADO`, depois `INATIVO`, depois `DESCONTO20` (subtotal < 100) | 422 com `code` `coupon.expired`, `coupon.inactive`, `coupon.minimum_not_reached` |
| 5 | Frete grátis (US1) | Item com `quantity` 10 e `unitPrice` 30.00 | 201; shippingCost 0.00; total 300.00 |
| 6 | Valor final divergente (US1) | Criar com `"expectedTotal": 50.00` | 422 `order.total_mismatch` com `pricing` calculado; nada gravado |
| 7 | Validação de entrada (US1) | Sem `customerId`, `quantity` 0 e `zipCode` "123" | 400 com os 3 erros em `errors`, mensagens em português |
| 8 | Fluxo de status (US4) | `POST .../status-transitions` com `PaymentApproved`, `Picking`, `Shipped`, `Delivered` (sempre com `responsible`) | 200 em cada passo; `statusHistory` com 5 entradas |
| 9 | Transição inválida (US4) | Em pedido `Created`, `targetStatus` `Shipped` | 422 `order.invalid_transition` |
| 10 | Cancelamento por CPF (US5) | Em pedido `PaymentApproved`, `POST .../cancellation` com motivo e `responsible` `123.456.789-09` | 200; `status` `Cancelled`; histórico mostra `***.456.789-**` e o motivo |
| 11 | Cancelamento não elegível (US5) | Cancelar o pedido do cenário 8 (`Delivered`) | 422 `order.not_cancellable` |
| 12 | CPF inválido (US5) | `responsible` `111.111.111-11` | 400 em `errors.responsible` |
| 13 | Listagem com filtros (US6) | `GET $API/api/orders?status=Cancelled&salesChannel=Web&from=2026-12-01&to=2026-12-01&page=1&pageSize=10` | 200; só pedidos cancelados do canal Web criados em 01/12 (horário de Brasília); metadados de paginação |
| 14 | Parâmetros inválidos (US6) | `GET $API/api/orders?page=0&pageSize=500&from=2026-12-10&to=2026-12-01` | 400 com erros de `page`, `pageSize` e intervalo |
| 15 | Identificadores (US2) | `GET $API/api/orders/abc` e `GET $API/api/orders/{guid-inexistente}` | 400 e 404, respectivamente |

## Conferência no banco (opcional)

Abrir `src/OrderManagement.Api/orders.db` (o `dotnet run` usa a pasta do projeto como diretório de trabalho) em qualquer cliente SQLite e verificar: valores em centavos (`Total = 6050`), enums como
texto (`Status = 'Created'`) e tabelas `Coupons` e `ShippingRates` com o seed.
