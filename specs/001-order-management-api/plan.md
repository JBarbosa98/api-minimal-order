# Implementation Plan: API de Gestão de Pedidos

**Branch**: `001-order-management-api` | **Date**: 2026-12-01 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/001-order-management-api/spec.md`

**Note**: This template is filled in by the `/speckit-plan` command; its definition describes the execution workflow.

## Summary

API HTTP para registrar, consultar, listar e acompanhar pedidos feitos pela Aplicação Web. Ao registrar,
a API valida a entrada, calcula subtotal, desconto de cupom, frete por UF e valor final, e grava o pedido
com status **Criado**. O pedido avança por uma máquina de estados (Criado → Pagamento Aprovado → Em
Separação → Enviado → Entregue) ou é cancelado antes do envio, com motivo; toda mudança fica num
histórico imutável com o responsável (CPF mascarado quando for o cliente).

Abordagem técnica: ASP.NET Core Minimal APIs (.NET 10) com um arquivo de endpoints por recurso, quatro
projetos em camadas (Domain, Application, Infrastructure, Api) que tornam os princípios da constituição
verificáveis pelo compilador, EF Core com SQLite atrás de repositórios (provider trocável para PostgreSQL
por configuração), padrão Result para erros de negócio e ProblemDetails em português para todos os erros.
Decisões detalhadas em [research.md](research.md).

## Technical Context

**Language/Version**: C# 14 / .NET 10 (SDK 10.0.203 disponível)

**Primary Dependencies**: ASP.NET Core Minimal APIs (framework compartilhado), EF Core 10 com
`Microsoft.EntityFrameworkCore.Sqlite` e `Microsoft.EntityFrameworkCore.Design` (justificativas em
[Dependências](#dependências-princípio-vi))

**Storage**: SQLite (arquivo `orders.db`) via EF Core; provider selecionado por configuração
(`Database:Provider`), com PostgreSQL previsto para versão futura

**Testing**: xUnit + `Microsoft.AspNetCore.Mvc.Testing` (`WebApplicationFactory`, SQLite em memória);
fakes escritos à mão, sem biblioteca de mock nem de asserções

**Target Platform**: serviço web multiplataforma (Windows em desenvolvimento; Linux ou contêiner em
produção)

**Project Type**: web-service (API REST)

**Performance Goals**: 95% das consultas e listagens em < 1 s com até 100.000 pedidos (SC-007); 50
criações simultâneas sem perda nem duplicação (SC-008)

**Constraints**: valores monetários exatos ao centavo (SC-002); datas comparáveis e ordenáveis no SQLite;
erros sempre `application/problem+json` em português; nenhum SQL bruto fora da infraestrutura

**Scale/Scope**: 1 recurso exposto (pedidos), 5 rotas, 6 histórias de usuário, ~100 mil pedidos na base
de referência

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Princípio / Regra | Como o plano atende | Pré-pesquisa | Pós-design |
|-------------------|---------------------|:---:|:---:|
| **I. Endpoints finos, dados só via serviços** | `OrderEndpoints.cs` só recebe, chama um serviço de aplicação e traduz o `Result`. `Api` não injeta `DbContext` nem repositórios. Os repositórios são consumidos apenas por serviços em `Application` (R-09, R-19) | ✅ | ✅ |
| **II. Regra de negócio fora do HTTP** | Cálculo de valores, validação de cupom, máquina de estados, cancelamento e validação de CPF ficam em `Domain` e `Application`, que não referenciam ASP.NET Core (R-08). A camada HTTP só faz validação de formato de entrada (DataAnnotations) e conversão de `Result` para status (R-10) | ✅ | ✅ |
| **III. EF Core com provider trocável** | EF Core apenas em `Infrastructure`; `Application` e `Domain` não referenciam EF. Provider escolhido por `Database:Provider` em `AddInfrastructure()`. Sem SQL bruto; o único comando específico de provider (`PRAGMA journal_mode=WAL`, R-21) fica na infraestrutura e é ignorado ao trocar de provider | ✅ | ✅ |
| **IV. Testes obrigatórios** | `UnitTests` (xUnit) cobre toda regra de negócio: `Money`, cálculo de valores, cupons, frete, transições, cancelamento, `Responsible`/CPF e serviços de aplicação. `IntegrationTests` cobre as 5 rotas com `WebApplicationFactory`, incluindo o caminho feliz de cada uma | ✅ | ✅ |
| **V. Validação → 400 ProblemDetails** | Validação nativa do .NET 10 gera `ValidationProblemDetails` 400 com mensagens em português; JSON malformado e `id` inválido também retornam 400 ProblemDetails (R-03, R-18, R-20). Erros de regra de negócio usam 422 ProblemDetails, o que não conflita com o princípio (ficam fora da definição de validação de entrada registrada em Assumptions da spec). `ThrowOnBadRequest` habilitado em todos os ambientes garante ProblemDetails também para JSON malformado e falhas de binding | ✅ | ✅ |
| **VI. Dependências justificadas** | Toda dependência está justificada na seção abaixo e em research.md (R-01 a R-07) | ✅ | ✅ |
| **Stack e convenções** | .NET 10, C#, Minimal APIs, EF Core, xUnit; identificadores em inglês; mensagens ao cliente em português | ✅ | ✅ |
| **Commits** | `tipo(escopo): descrição FR-xxx`; as tarefas (`/speckit-tasks`) indicarão o FR de cada uma | ✅ | ✅ |

**Resultado**: nenhuma violação. Não há itens em Complexity Tracking.

### Dependências (Princípio VI)

| Pacote / ferramenta | Projeto | Problema resolvido | Por que a plataforma não basta | Ref. |
|---------------------|---------|--------------------|--------------------------------|------|
| `Microsoft.EntityFrameworkCore.Sqlite` | Infrastructure | Persistência em SQLite com EF Core | O .NET não traz provider de banco | R-01 |
| `Microsoft.EntityFrameworkCore.Design` (PrivateAssets) + `dotnet-ef` (ferramenta local) | Infrastructure / repositório | Gerar e aplicar migrations | O runtime do EF não gera migrations | R-02 |
| `Microsoft.Extensions.DependencyInjection.Abstractions` | Application | Expor `AddApplication()` (`IServiceCollection`, `TryAddSingleton`) sem referenciar ASP.NET Core | Uma classlib não recebe essas abstrações sem o pacote; referenciar o framework `Microsoft.AspNetCore.App` violaria o Princípio II | R-22 |
| `Microsoft.AspNetCore.Mvc.Testing` | IntegrationTests | Hospedar a API em memória para testes de integração (Princípio IV) | Não há host de testes no SDK base | R-04 |
| `xunit`, `xunit.runner.visualstudio`, `Microsoft.NET.Test.Sdk` | UnitTests, IntegrationTests | Framework e execução de testes | Exigido pela constituição | R-05 |

Escolhas que **evitam** dependência: validação nativa do .NET 10 em vez de FluentValidation (R-03);
asserções do xUnit em vez de FluentAssertions (R-06); fakes à mão em vez de Moq/NSubstitute e
`TimeProvider.Testing` (R-07); `TimeZoneInfo` em vez de NodaTime (R-12).

### Decisões de arquitetura registradas

| Ref. | Decisão |
|------|---------|
| R-08 | Quatro projetos (Domain, Application, Infrastructure, Api) + dois de teste |
| R-09 | Repositórios por agregado e `IUnitOfWork` definidos em Application |
| R-10 | Padrão Result para erros de negócio; exceções só para falhas inesperadas |
| R-11 | `Money` no domínio, inteiro em centavos no banco |
| R-12 | Datas em UTC no banco; horário de Brasília em filtros e respostas |
| R-13 | Concorrência otimista com `Version`, com uma nova tentativa reavaliando o estado |
| R-14 | Id do pedido `Guid` v7 |
| R-15 | Enums como texto no banco e no JSON |
| R-16 | Cupons e frete em tabelas com seed na migration |
| R-17 | Paginação por página e tamanho |
| R-18 | `IExceptionHandler` + ProblemDetails em português |
| R-19 | Um arquivo de endpoints por recurso (`OrderEndpoints.cs`) |
| R-20 | `id` inválido na rota → 400 |
| R-21 | SQLite em modo WAL para escritas concorrentes |

### Diretrizes de SOLID e Clean Code

- **SRP**: um serviço de aplicação por caso de uso (`CreateOrderService`, `GetOrderService`,
  `ListOrdersService`, `ChangeOrderStatusService`, `CancelOrderService`); cálculo de valores isolado em
  `OrderPricingCalculator`; transições em `OrderStatusTransitions`.
- **OCP**: tipos de cupom resolvidos por estratégia (`Coupon.CalculateDiscount` por `CouponType`); novo
  provider de banco entra como novo caso em `AddInfrastructure()` sem tocar em Application.
- **LSP / ISP**: interfaces pequenas por agregado (`IOrderRepository`, `ICouponRepository`,
  `IShippingRateRepository`, `IUnitOfWork`).
- **DIP**: Application define as abstrações; Infrastructure as implementa; Api compõe.
- **Clean Code**: nomes de domínio explícitos, métodos curtos, sem números mágicos (limites como
  constantes nomeadas, ex.: `Order.MaxItems = 100`), value objects imutáveis, nada de `null` para
  representar erro (usa `Result`), `TimeProvider` injetado em vez de `DateTime.Now`.

## Project Structure

### Documentation (this feature)

```text
specs/001-order-management-api/
├── plan.md              # Este arquivo
├── research.md          # Fase 0: decisões e justificativas
├── data-model.md        # Fase 1: entidades, value objects, seed, máquina de estados
├── quickstart.md        # Fase 1: guia de execução e validação
├── contracts/
│   └── orders-api.md    # Fase 1: contrato HTTP
├── checklists/
│   └── requirements.md  # Checklist de qualidade da spec
└── tasks.md             # Fase 2 (/speckit-tasks; não criado por /speckit-plan)
```

### Source Code (repository root)

```text
OrderManagement.slnx
.config/dotnet-tools.json                 # dotnet-ef (ferramenta local)
Directory.Build.props                     # net10.0, Nullable, ImplicitUsings, TreatWarningsAsErrors

src/
├── OrderManagement.Domain/               # sem dependências
│   ├── Common/          # Result, Error, ErrorType
│   ├── Orders/          # Order, OrderItem, OrderStatusHistoryEntry, OrderStatus,
│   │                    # OrderStatusTransitions, OrderPricingCalculator, OrderPricing,
│   │                    # SalesChannel, PaymentMethod, OrderErrors
│   ├── Coupons/         # Coupon, CouponType, AppliedCoupon, CouponErrors
│   ├── Shipping/        # ShippingRate, ShippingErrors
│   └── ValueObjects/    # Money, ShippingAddress, BrazilianState, Responsible, Cpf
│
├── OrderManagement.Application/          # → Domain
│   ├── Abstractions/    # IOrderRepository, ICouponRepository, IShippingRateRepository,
│   │                    # IUnitOfWork, ConcurrencyConflictException, BusinessTimeZone
│   ├── Orders/
│   │   ├── Common/      # OrderUpdateExecutor (carrega, aplica, salva, 1 nova tentativa em conflito)
│   │   ├── Create/      # CreateOrderCommand, CreateOrderService
│   │   ├── Get/         # GetOrderService
│   │   ├── List/        # ListOrdersQuery, ListOrdersService, OrderSummary, PagedResult
│   │   ├── ChangeStatus/# ChangeOrderStatusCommand, ChangeOrderStatusService
│   │   ├── Cancel/      # CancelOrderCommand, CancelOrderService
│   │   └── OrderDetails.cs   # modelo de leitura retornado pelos serviços
│   └── DependencyInjection.cs  # AddApplication()
│
├── OrderManagement.Infrastructure/       # → Application; EF Core + SQLite
│   ├── Persistence/
│   │   ├── OrderDbContext.cs
│   │   ├── Configurations/   # OrderConfiguration, OrderItemConfiguration,
│   │   │                     # OrderStatusHistoryEntryConfiguration, CouponConfiguration,
│   │   │                     # ShippingRateConfiguration
│   │   ├── Converters/       # MoneyToCentsConverter
│   │   ├── Seed/             # CouponSeed, ShippingRateSeed
│   │   ├── Repositories/     # OrderRepository, CouponRepository, ShippingRateRepository
│   │   ├── UnitOfWork.cs
│   │   └── Migrations/
│   └── DependencyInjection.cs  # AddInfrastructure(config): seleção de provider + WAL
│
└── OrderManagement.Api/                  # → Application, Infrastructure
    ├── Program.cs
    ├── Endpoints/
    │   └── OrderEndpoints.cs   # MapOrderEndpoints(): as 5 rotas de /api/orders
    ├── Contracts/              # CreateOrderRequest, ChangeOrderStatusRequest,
    │                           # CancelOrderRequest, ListOrdersRequest, respostas
    ├── Validation/             # atributos: ResponsibleAttribute, EnumValueAttribute,
    │                           # BrazilianStateAttribute, MaxDecimalPlacesAttribute
    │                           # (mensagens em português)
    ├── ErrorHandling/          # GlobalExceptionHandler, ResultExtensions (Error → IResult)
    ├── Mapping/                # Request → Command, OrderDetails → Response (datas -03:00)
    └── appsettings.json        # ConnectionStrings:Orders, Database:Provider=Sqlite

tests/
├── OrderManagement.UnitTests/            # → Domain, Application
│   ├── Domain/          # MoneyTests, OrderPricingCalculatorTests, CouponTests,
│   │                    # OrderStatusTransitionsTests, OrderCancelTests, CpfTests,
│   │                    # ResponsibleTests, ShippingAddressTests
│   ├── Application/     # CreateOrderServiceTests, ChangeOrderStatusServiceTests,
│   │                    # CancelOrderServiceTests, ListOrdersServiceTests
│   └── Fakes/           # InMemoryOrderRepository, InMemoryCouponRepository,
│                        # InMemoryShippingRateRepository, FakeUnitOfWork, FakeTimeProvider
└── OrderManagement.IntegrationTests/     # → Api
    ├── Infrastructure/  # OrderApiFactory (WebApplicationFactory + SQLite em memória)
    ├── CreateOrderEndpointTests.cs
    ├── GetOrderEndpointTests.cs
    ├── ListOrdersEndpointTests.cs
    ├── ChangeOrderStatusEndpointTests.cs
    └── CancelOrderEndpointTests.cs
```

**Structure Decision**: solução com quatro projetos de produção em `src/` e dois de teste em `tests/`
(R-08). As referências entre projetos impõem a direção Api → Application → Domain e
Infrastructure → Application, de modo que violações dos Princípios I a III quebram a compilação. Há um
único arquivo de endpoints (`OrderEndpoints.cs`) porque o pedido é o único recurso exposto (R-19).

## Fluxo de uma requisição (referência)

```text
HTTP → OrderEndpoints (valida formato via AddValidation; converte id)
     → XxxService (Application: orquestra, busca cupom/frete, chama o domínio, salva via IUnitOfWork)
     → Order / OrderPricingCalculator / OrderStatusTransitions (Domain: regras, retorna Result)
     ← Result<OrderDetails>
     ← ResultExtensions: sucesso → 200/201; Validation → 400; NotFound → 404; BusinessRule → 422
```

## Riscos e mitigação

| Risco | Mitigação |
|-------|-----------|
| Validação nativa do .NET 10 não cobrir algum caso (ex.: mensagem de enum inválido no JSON) | Teste de integração para cada regra de 400; se necessário, o `GlobalExceptionHandler` traduz `BadHttpRequestException`/`JsonException` para 400 em português |
| Fuso `America/Sao_Paulo` indisponível no ambiente de execução (contêiner sem ICU/tzdata) | Documentar a exigência de tzdata no contêiner; teste unitário de `BusinessTimeZone` falha cedo se o fuso não for encontrado |
| Escritas concorrentes no SQLite (SC-008) | WAL + timeout (R-21) e teste de integração com 50 criações paralelas |
| Troca futura para PostgreSQL | Provider isolado em `AddInfrastructure()`; centavos e datas binárias portáveis; migrations por provider entram junto com o PostgreSQL |

## Complexity Tracking

> **Fill ONLY if Constitution Check has violations that must be justified**

Nenhuma violação da constituição. As decisões que adicionam estrutura (quatro projetos, repositórios)
estão justificadas em [research.md](research.md) (R-08, R-09) e não contrariam nenhum princípio.
