# Contrato HTTP: Orders API

**Feature**: [../spec.md](../spec.md) | **Data model**: [../data-model.md](../data-model.md)

- Base path: `/api/orders`. Único recurso exposto (R-19).
- Formato: JSON, propriedades em camelCase, enums como string (valores em [data-model.md](../data-model.md#enums)).
- Dinheiro: número com 2 casas (`60.50`). Datas nas respostas: ISO 8601 com offset de Brasília
  (`2026-12-01T14:30:00-03:00`). Datas em filtros: `yyyy-MM-dd`.
- Erros: sempre `application/problem+json` com textos em português (R-18).

| Método | Rota | Descrição | Sucesso | Erros | Requisitos |
|--------|------|-----------|---------|-------|------------|
| `POST` | `/api/orders` | Registrar pedido | 201 | 400, 422 | FR-001–FR-026 |
| `GET` | `/api/orders/{id}` | Detalhar pedido | 200 | 400, 404 | FR-027, FR-028 |
| `GET` | `/api/orders` | Listar pedidos | 200 | 400 | FR-040–FR-045 |
| `POST` | `/api/orders/{id}/status-transitions` | Avançar status | 200 | 400, 404, 422 | FR-029–FR-035 |
| `POST` | `/api/orders/{id}/cancellation` | Cancelar pedido | 200 | 400, 404, 422 | FR-036–FR-039 |

---

## POST /api/orders — Registrar pedido

### Request

```json
{
  "customerId": "cli-123",
  "salesChannel": "Web",
  "paymentMethod": "Pix",
  "items": [
    { "sku": "SKU-A", "quantity": 2, "unitPrice": 10.00 },
    { "sku": "SKU-B", "quantity": 1, "unitPrice": 25.50 }
  ],
  "shippingAddress": {
    "street": "Rua das Flores",
    "number": "100",
    "complement": "Apto 12",
    "district": "Centro",
    "city": "São Paulo",
    "state": "SP",
    "zipCode": "01001-000"
  },
  "couponCode": "bemvindo10",
  "expectedTotal": 55.95
}
```

| Campo | Obrigatório | Validação (400 se violada) |
|-------|-------------|----------------------------|
| `customerId` | sim | 1–64 caracteres, não só espaços |
| `salesChannel` | sim | valor de `SalesChannel` |
| `paymentMethod` | sim | valor de `PaymentMethod` |
| `items` | sim | 1–100 itens; SKUs distintos (sem diferenciar maiúsculas) |
| `items[].sku` | sim | 1–50 caracteres `[A-Za-z0-9-]` |
| `items[].quantity` | sim | inteiro ≥ 1 |
| `items[].unitPrice` | sim | > 0, no máximo 2 casas decimais |
| `shippingAddress.*` | sim (exceto `complement`) | tamanhos em [data-model.md](../data-model.md#shippingaddress-endereço-de-entrega); `state` = UF válida; `zipCode` = 8 dígitos (aceita hífen) |
| `couponCode` | não | 3–30 caracteres `[A-Za-z0-9-]` (espaços nas pontas ignorados) |
| `expectedTotal` | não | ≥ 0, no máximo 2 casas decimais |

### 201 Created

Header `Location` com a URL absoluta do pedido (ex.: `https://host/api/orders/{id}`). Corpo = [OrderDetails](#orderdetails).

### Erros

- **400** `ValidationProblemDetails` — todos os campos inválidos de uma vez:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "Um ou mais campos são inválidos.",
  "status": 400,
  "errors": {
    "customerId": ["O identificador do cliente é obrigatório."],
    "items[0].quantity": ["A quantidade deve ser maior que zero."],
    "shippingAddress.zipCode": ["O CEP deve conter 8 dígitos."]
  }
}
```

- **400** corpo ausente ou JSON malformado: `title` "O corpo da requisição é inválido ou está mal formatado."
- **422** `ProblemDetails` com `code` em extensions:

| `code` | Situação | Exemplo de `detail` |
|--------|----------|---------------------|
| `coupon.not_found` | cupom inexistente | "O cupom 'XYZ' não existe." |
| `coupon.inactive` | cupom inativo | "O cupom 'INATIVO' está inativo." |
| `coupon.expired` | fora da validade | "O cupom 'EXPIRADO' está fora do período de validade." |
| `coupon.minimum_not_reached` | subtotal abaixo do mínimo | "O cupom 'DESCONTO20' exige pedido mínimo de R$ 100,00." |
| `shipping.unavailable` | UF sem frete configurado | "Não é possível calcular o frete para a UF 'XX'." |
| `order.total_mismatch` | `expectedTotal` ≠ calculado | "O valor final informado (R$ 50,00) difere do calculado (R$ 55,95)." + extensão `pricing` |

```json
{
  "title": "Não foi possível registrar o pedido.",
  "status": 422,
  "detail": "O valor final informado (R$ 50,00) difere do calculado (R$ 55,95).",
  "code": "order.total_mismatch",
  "pricing": { "subtotal": 45.50, "discount": 4.55, "shippingCost": 15.00, "total": 55.95 }
}
```

---

## GET /api/orders/{id} — Detalhar pedido

- `id`: Guid. Formato inválido → **400** `ValidationProblemDetails` (`errors.id`: "O identificador do
  pedido é inválido.") (R-20).
- Inexistente → **404** `ProblemDetails` ("Pedido não encontrado.").
- **200** corpo = [OrderDetails](#orderdetails).

---

## GET /api/orders — Listar pedidos

| Query | Tipo | Padrão | Validação (400) |
|-------|------|--------|-----------------|
| `customerId` | string | — | até 64 caracteres |
| `status` | `OrderStatus` | — | valor válido |
| `salesChannel` | `SalesChannel` | — | valor válido |
| `from` | date `yyyy-MM-dd` | — | data válida; ≤ `to` |
| `to` | date `yyyy-MM-dd` | — | data válida |
| `page` | int | 1 | ≥ 1 |
| `pageSize` | int | 20 | 1–100 |

Datas são dias inteiros em horário de Brasília, inclusivos (FR-041). Ordenação: `createdAt` desc.

### 200 OK

```json
{
  "items": [
    {
      "id": "0193a1b2-7c3d-7e4f-8a9b-0c1d2e3f4a5b",
      "customerId": "cli-123",
      "salesChannel": "Web",
      "status": "Created",
      "total": 55.95,
      "itemCount": 2,
      "createdAt": "2026-12-01T14:30:00-03:00"
    }
  ],
  "page": 1,
  "pageSize": 20,
  "totalItems": 1,
  "totalPages": 1
}
```

Página além da última → `items: []` com metadados corretos. `itemCount` = número de linhas de item.

---

## POST /api/orders/{id}/status-transitions — Avançar status

### Request

```json
{ "targetStatus": "PaymentApproved", "responsible": "sistema-pagamentos", "note": "Pix confirmado" }
```

| Campo | Obrigatório | Validação (400) |
|-------|-------------|-----------------|
| `targetStatus` | sim | valor de `OrderStatus` |
| `responsible` | sim | 1–100 caracteres; se for CPF (11 dígitos com ou sem pontuação), dígitos verificadores válidos |
| `note` | não | até 500 caracteres |

- **200** corpo = [OrderDetails](#orderdetails) atualizado.
- **404** pedido inexistente; **400** `id` inválido ou corpo inválido.
- **422** `code`:
  - `order.invalid_transition`: "Não é permitido mudar o pedido de 'Criado' para 'Enviado'."
  - `order.final_status`: "O pedido está em 'Entregue', um estado final, e não pode ser alterado."
  - `order.use_cancellation`: "Para cancelar o pedido, use a operação de cancelamento informando o motivo."

---

## POST /api/orders/{id}/cancellation — Cancelar pedido

### Request

```json
{ "reason": "Cliente desistiu da compra", "responsible": "123.456.789-09" }
```

| Campo | Obrigatório | Validação (400) |
|-------|-------------|-----------------|
| `reason` | sim | 1–500 caracteres, não só espaços |
| `responsible` | sim | igual ao de status-transitions |

- **200** corpo = [OrderDetails](#orderdetails) com `status: "Cancelled"`.
- **404** pedido inexistente; **400** `id`, motivo ou responsável inválido.
- **422** `code` `order.not_cancellable`: "O pedido está em 'Enviado' e não pode mais ser cancelado."
  (também para `Delivered` e `Cancelled`).

---

## OrderDetails

```json
{
  "id": "0193a1b2-7c3d-7e4f-8a9b-0c1d2e3f4a5b",
  "customerId": "cli-123",
  "salesChannel": "Web",
  "paymentMethod": "Pix",
  "status": "Cancelled",
  "items": [
    { "sku": "SKU-A", "quantity": 2, "unitPrice": 10.00, "subtotal": 20.00 },
    { "sku": "SKU-B", "quantity": 1, "unitPrice": 25.50, "subtotal": 25.50 }
  ],
  "pricing": { "subtotal": 45.50, "discount": 4.55, "shippingCost": 15.00, "total": 55.95 },
  "appliedCoupon": { "code": "BEMVINDO10", "type": "Percentage", "value": 10 },
  "shippingAddress": {
    "street": "Rua das Flores", "number": "100", "complement": "Apto 12",
    "district": "Centro", "city": "São Paulo", "state": "SP", "zipCode": "01001000"
  },
  "createdAt": "2026-12-01T14:30:00-03:00",
  "updatedAt": "2026-12-01T15:10:00-03:00",
  "statusHistory": [
    { "previousStatus": null, "newStatus": "Created", "occurredAt": "2026-12-01T14:30:00-03:00", "responsible": "Web", "note": null },
    { "previousStatus": "Created", "newStatus": "Cancelled", "occurredAt": "2026-12-01T15:10:00-03:00", "responsible": "***.456.789-**", "note": "Cliente desistiu da compra" }
  ]
}
```

- `appliedCoupon`: `null` sem cupom. `value` é o percentual (10 = 10%) ou o valor fixo em reais.
- `statusHistory`: ordem cronológica crescente. CPF sempre mascarado (FR-033c).
