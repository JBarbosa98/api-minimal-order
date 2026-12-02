# Data Model: API de Gestão de Pedidos

**Feature**: [spec.md](spec.md) | **Plan**: [plan.md](plan.md) | **Research**: [research.md](research.md)

Identificadores de código em inglês (constituição); os termos de negócio em português estão entre
parênteses. Tipos de banco referem-se ao SQLite desta versão.

## Visão geral

```text
Order (agregado raiz) 1 ──< * OrderItem
      │                1 ──< * OrderStatusHistoryEntry
      ├── ShippingAddress (owned, colunas na tabela Orders)
      └── AppliedCoupon   (owned, opcional, cópia do cupom na criação)

Coupon        (tabela de referência, seed)   — consultado por código na criação do pedido
ShippingRate  (tabela de referência, seed)   — consultado pela UF de entrega na criação do pedido
```

Não há chave estrangeira de `Order` para `Coupon`: o pedido guarda uma cópia (FR-013), para que mudanças
no cupom não alterem pedidos existentes.

---

## Order (Pedido)

| Campo | Tipo domínio | Banco | Regras |
|-------|--------------|-------|--------|
| `Id` | `Guid` (v7) | `TEXT` PK | Gerado pelo domínio (R-14). FR-002 |
| `CustomerId` | `string` | `TEXT(64)` NOT NULL, índice | 1–64 caracteres, sem espaços nas pontas. Referência opaca |
| `SalesChannel` | `SalesChannel` | `TEXT(20)` NOT NULL, índice | Valor do enum (R-15) |
| `PaymentMethod` | `PaymentMethod` | `TEXT(20)` NOT NULL | Valor do enum |
| `ShippingAddress` | `ShippingAddress` | colunas `ShippingAddress_*` | Ver value object |
| `Status` | `OrderStatus` | `TEXT(20)` NOT NULL, índice | Inicial `Created`. Ver máquina de estados |
| `Subtotal` | `Money` | `INTEGER` (centavos) | Soma dos subtotais dos itens. FR-007 |
| `Discount` | `Money` | `INTEGER` (centavos) | 0 sem cupom; ≤ `Subtotal`. FR-018, FR-019 |
| `ShippingCost` | `Money` | `INTEGER` (centavos) | Da `ShippingRate` da UF ou 0 se frete grátis. FR-008 |
| `Total` | `Money` | `INTEGER` (centavos) | `Subtotal − Discount + ShippingCost`. FR-010 |
| `AppliedCoupon` | `AppliedCoupon?` | colunas `AppliedCoupon_*` anuláveis | Ver value object |
| `CreatedAt` | `DateTimeOffset` (UTC) | `INTEGER` (binário), índice | FR-002, FR-002a (R-12) |
| `UpdatedAt` | `DateTimeOffset` (UTC) | `INTEGER` (binário) | Atualizado a cada mudança de status |
| `Version` | `int` | `INTEGER` NOT NULL, concurrency token | Começa em 1; +1 a cada mudança (R-13). FR-035 |

**Índices**: `CustomerId`, `Status`, `SalesChannel`, `CreatedAt` (listagem, SC-007).

**Invariantes** (garantidas pelo agregado):

- Pelo menos 1 e no máximo 100 itens; SKU único dentro do pedido (FR-023).
- Valores calculados apenas pelo domínio, no momento da criação; não mudam depois (FR-013).
- `Status` só muda pelos métodos `AdvanceTo` e `Cancel`; toda mudança acrescenta uma entrada ao histórico
  (FR-033) e incrementa `Version`.
- Itens, endereço, pagamento e valores são imutáveis após a criação.

## OrderItem (Item do Pedido)

| Campo | Tipo domínio | Banco | Regras |
|-------|--------------|-------|--------|
| `Id` | `int` | `INTEGER` PK autoincremento | Técnico |
| `OrderId` | `Guid` | `TEXT` FK → Orders, cascade | |
| `Sku` | `string` | `TEXT(50)` NOT NULL | 1–50 caracteres `[A-Za-z0-9-]`; único por pedido (índice único `OrderId+Sku`) |
| `Quantity` | `int` | `INTEGER` NOT NULL | ≥ 1 (FR-021) |
| `UnitPrice` | `Money` | `INTEGER` (centavos) | > 0, máx. 2 casas (FR-022) |
| `Subtotal` | `Money` | `INTEGER` (centavos) | `Quantity × UnitPrice` (FR-006) |

## OrderStatusHistoryEntry (Histórico de Status)

| Campo | Tipo domínio | Banco | Regras |
|-------|--------------|-------|--------|
| `Id` | `int` | `INTEGER` PK autoincremento | Técnico; também desempata a ordem cronológica |
| `OrderId` | `Guid` | `TEXT` FK → Orders, cascade | |
| `PreviousStatus` | `OrderStatus?` | `TEXT(20)` NULL | Nulo na entrada de criação |
| `NewStatus` | `OrderStatus` | `TEXT(20)` NOT NULL | |
| `OccurredAt` | `DateTimeOffset` (UTC) | `INTEGER` (binário) | |
| `Responsible` | `Responsible` | `TEXT(100)` NOT NULL | Canal de venda na criação; CPF só com dígitos (FR-033a, FR-033b) |
| `Note` | `string?` | `TEXT(500)` NULL | Motivo (obrigatório no cancelamento) ou observação |

Somente acréscimo: não há operação de alteração ou remoção (FR-034). Ordenação de exibição: `OccurredAt`
asc, `Id` asc.

---

## Value objects

### Money (Valor monetário)

- `decimal Amount`, sempre ≥ 0 e arredondado a 2 casas com `MidpointRounding.AwayFromZero` (FR-011).
- Operações: `+`, `−` (sem resultado negativo), `× int`, `Percentage(decimal percent)`, `Min`.
- Persistência: `long` em centavos (`Amount × 100`) via `ValueConverter` (R-11).
- JSON: número com 2 casas (ex.: `60.50`).

### ShippingAddress (Endereço de Entrega)

| Campo | Regras |
|-------|--------|
| `Street` (logradouro) | 1–200 caracteres |
| `Number` (número) | 1–20 caracteres |
| `Complement` (complemento) | opcional, até 100 caracteres |
| `District` (bairro) | 1–100 caracteres |
| `City` (cidade) | 1–100 caracteres |
| `State` (UF) | uma das 27 siglas, maiúsculas (aceita minúsculas na entrada e normaliza) |
| `ZipCode` (CEP) | 8 dígitos; aceita `00000-000` na entrada e armazena só dígitos |

### AppliedCoupon (Cupom aplicado — cópia)

`Code` (string), `Type` (`CouponType`), `Value` (decimal: percentual ou valor fixo). Nulo quando o pedido
não tem cupom.

### Responsible (Responsável)

- Texto de 1–100 caracteres após remover espaços nas pontas.
- Se, removidos `.` e `-`, restarem exatamente 11 dígitos, é tratado como **CPF**: valida os dois dígitos
  verificadores, recusa sequências de dígitos iguais e armazena apenas os 11 dígitos (FR-033b).
- Exibição: CPF mascarado `***.456.789-**` (FR-033c); outros valores exibidos como gravados.

---

## Tabelas de referência (seed — R-16)

### Coupon (Cupom de Desconto)

| Campo | Tipo | Regras |
|-------|------|--------|
| `Code` | `TEXT(30)` PK | Maiúsculas, 3–30 caracteres `[A-Z0-9-]` |
| `Type` | `TEXT(20)` | `Percentage` ou `FixedAmount` |
| `Value` | `INTEGER` | Percentual em centésimos (10% = 1000) ou valor fixo em centavos |
| `IsActive` | `INTEGER` (bool) | |
| `ValidFrom` / `ValidUntil` | `INTEGER` (binário UTC) | Intervalo inclusivo |
| `MinimumOrderValue` | `INTEGER` (centavos) NULL | Subtotal mínimo exigido |

Seed inicial (exemplos usados também nos testes de integração):

| Código | Tipo | Valor | Ativo | Validade | Mínimo |
|--------|------|-------|-------|----------|--------|
| `BEMVINDO10` | Percentage | 10% | sim | 2026-01-01 a 2099-12-31 | — |
| `DESCONTO20` | FixedAmount | R$ 20,00 | sim | 2026-01-01 a 2099-12-31 | R$ 100,00 |
| `EXPIRADO` | Percentage | 15% | sim | 2025-01-01 a 2025-12-31 | — |
| `INATIVO` | FixedAmount | R$ 10,00 | não | 2026-01-01 a 2099-12-31 | — |

As datas de validade são dias de calendário no horário de Brasília. `ValidFrom` corresponde a 00:00:00 do
dia inicial e `ValidUntil` a 23:59:59.999 do dia final, ambos convertidos para UTC no seed. Exemplo:
`EXPIRADO` vale até 2026-01-01T02:59:59.999Z.

**Regras de aplicação** (FR-014 a FR-019): comparação do código sem diferenciar maiúsculas e sem espaços
nas pontas; cupom deve existir, estar ativo, com `ValidFrom ≤ agora ≤ ValidUntil` e
`Subtotal ≥ MinimumOrderValue`. Desconto percentual = `Subtotal × percentual`, arredondado; valor fixo =
`min(Value, Subtotal)`. O desconto nunca incide sobre o frete.

### ShippingRate (Configuração de Frete)

| Campo | Tipo | Regras |
|-------|------|--------|
| `State` | `TEXT(2)` PK | UF |
| `Amount` | `INTEGER` (centavos) | Valor do frete para a UF |
| `FreeShippingThreshold` | `INTEGER` (centavos) NULL | Se `Subtotal − Discount ≥ limite`, frete = 0 |

Seed: as 27 UFs. Valores de exemplo: SP R$ 15,00; RJ, MG, ES, PR, SC, RS R$ 20,00; demais R$ 30,00;
limite de frete grátis R$ 300,00 para todas. UF sem linha → pedido recusado com 422 (FR-009).

---

## Enums

| Enum | Valores (código / JSON) | Termo de negócio |
|------|-------------------------|------------------|
| `OrderStatus` | `Created`, `PaymentApproved`, `Picking`, `Shipped`, `Delivered`, `Cancelled` | Criado, Pagamento Aprovado, Em Separação, Enviado, Entregue, Cancelado |
| `SalesChannel` | `Web`, `App`, `PhysicalStore`, `Marketplace`, `Telesales` | Web, Aplicativo, Loja Física, Marketplace, Televendas |
| `PaymentMethod` | `CreditCard`, `DebitCard`, `Pix`, `BankSlip` | Cartão de Crédito, Cartão de Débito, Pix, Boleto |
| `CouponType` | `Percentage`, `FixedAmount` | Percentual, Valor fixo |

Mensagens de erro exibidas ao cliente usam o termo de negócio em português (ex.: "O pedido está em
'Enviado' e não pode ser cancelado.").

---

## Máquina de estados (OrderStatus)

```text
                 AdvanceTo            AdvanceTo          AdvanceTo          AdvanceTo
   Created ───────────────► PaymentApproved ───────► Picking ───────► Shipped ───────► Delivered
      │                           │                     │                                (final)
      │ Cancel                    │ Cancel              │ Cancel
      └───────────────────────────┴─────────────────────┴──────────────► Cancelled (final)
```

| De | Para permitido | Operação |
|----|----------------|----------|
| `Created` | `PaymentApproved` | `AdvanceTo` |
| `PaymentApproved` | `Picking` | `AdvanceTo` |
| `Picking` | `Shipped` | `AdvanceTo` |
| `Shipped` | `Delivered` | `AdvanceTo` |
| `Created`, `PaymentApproved`, `Picking` | `Cancelled` | `Cancel` (motivo obrigatório) |

Qualquer outra combinação → erro `BusinessRule` (HTTP 422) com o status atual na mensagem (FR-031,
FR-038). `AdvanceTo(Cancelled)` também é recusado: cancelar só pela operação de cancelamento, que exige
motivo. `Delivered` e `Cancelled` são finais (FR-032).

---

## Cálculo de valores (ordem de execução)

1. Para cada item: `Subtotal = UnitPrice × Quantity`.
2. `Subtotal do pedido = Σ subtotais dos itens`.
3. Se houver código de cupom: validar (existência, ativo, vigência, mínimo) → `Discount`
   (percentual arredondado, ou `min(valor fixo, Subtotal)`); senão `Discount = 0`.
4. Buscar `ShippingRate` da UF; ausente → 422. `ShippingCost = 0` se
   `FreeShippingThreshold` definido e `Subtotal − Discount ≥ FreeShippingThreshold`; senão `Amount`.
5. `Total = Subtotal − Discount + ShippingCost`.
6. Se a requisição trouxe `expectedTotal` e `expectedTotal ≠ Total` → 422 com o detalhamento (FR-012).
