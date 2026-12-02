---

description: "Lista de tarefas da feature API de Gestão de Pedidos"
---

# Tasks: API de Gestão de Pedidos

**Input**: Design documents from `/specs/001-order-management-api/`

**Prerequisites**: [plan.md](plan.md), [spec.md](spec.md), [research.md](research.md), [data-model.md](data-model.md), [contracts/orders-api.md](contracts/orders-api.md), [quickstart.md](quickstart.md)

**Tests**: OBRIGATÓRIOS. O Princípio IV da constituição exige teste unitário xUnit para toda regra de
negócio e ao menos um teste de integração (caminho feliz) por endpoint. Em cada história, os testes vêm
primeiro e devem falhar antes da implementação.

**Organization**: tarefas agrupadas por história de usuário para permitir implementação e teste
independentes.

**Commits**: formato `tipo(escopo): descrição FR-xxx` (constituição). Cada tarefa indica entre colchetes
finais os requisitos que atende; use-os na mensagem do commit. Tarefas de infraestrutura sem FR usam o
FR principal da história ou da fase.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: pode rodar em paralelo (arquivos diferentes, sem dependência de tarefa incompleta)
- **[Story]**: história de usuário da tarefa (US1 a US6, conforme [spec.md](spec.md))
- Caminhos relativos à raiz do repositório, conforme a estrutura do [plan.md](plan.md#project-structure)
- Citações `data-model.md Entity.field` apontam para a definição canônica do campo em [data-model.md](data-model.md); a tarefa só repete uma regra quando a acrescenta ou restringe

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: criar a solução, os projetos e as dependências justificadas no plano (R-01 a R-08).

- [X] T001 Criar `OrderManagement.slnx` e `Directory.Build.props` na raiz com `TargetFramework` net10.0, `Nullable` enable, `ImplicitUsings` enable, `TreatWarningsAsErrors` true e `LangVersion` latest [FR-004]
- [X] T002 Criar os projetos `src/OrderManagement.Domain` (classlib), `src/OrderManagement.Application` (classlib), `src/OrderManagement.Infrastructure` (classlib), `src/OrderManagement.Api` (web, template vazio), `tests/OrderManagement.UnitTests` e `tests/OrderManagement.IntegrationTests` (xunit), adicioná-los a `OrderManagement.slnx` e configurar as referências Application→Domain, Infrastructure→Application, Api→Application+Infrastructure, UnitTests→Domain+Application, IntegrationTests→Api (R-08) [FR-004]
- [X] T003 [P] Adicionar `Microsoft.EntityFrameworkCore.Sqlite` e `Microsoft.EntityFrameworkCore.Design` (`PrivateAssets=all`) em `src/OrderManagement.Infrastructure/OrderManagement.Infrastructure.csproj` (R-01, R-02) [FR-004]
- [X] T004 [P] Criar o manifesto de ferramentas locais `.config/dotnet-tools.json` com `dotnet-ef` versão 10.x (R-02) [FR-004]
- [X] T005 [P] Adicionar `Microsoft.AspNetCore.Mvc.Testing` em `tests/OrderManagement.IntegrationTests/OrderManagement.IntegrationTests.csproj` e garantir `xunit`, `xunit.runner.visualstudio` e `Microsoft.NET.Test.Sdk` nos dois projetos de teste, sem bibliotecas de mock ou asserção (R-04 a R-07) [FR-004]
- [X] T006 [P] Criar `.editorconfig` (estilo C#, `file_scoped` namespaces, `var` quando óbvio) e `.gitignore` (.NET, `*.db`, `*.db-wal`, `*.db-shm`) na raiz [FR-004]
- [X] T007 Confirmar que `WebApplicationFactory<Program>` consegue referenciar `Program` (no .NET 10 a classe já é gerada como `public partial`; só declarar `public partial class Program;` em `src/OrderManagement.Api/Program.cs` se a compilação dos testes exigir) e que `dotnet build` passa sem erros [FR-004]

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: tipos de domínio compartilhados, abstrações de aplicação, base de persistência, pipeline HTTP
de erros e infraestrutura de testes.

**⚠️ CRITICAL**: nenhuma história pode começar antes de esta fase terminar.

### Testes da fundação (escrever primeiro)

- [X] T008 [P] Testes unitários de `Money` em `tests/OrderManagement.UnitTests/Domain/MoneyTests.cs`: soma, subtração sem negativo, multiplicação por inteiro, percentual com arredondamento de meio centavo para cima (ex.: 10% de 0,05 = 0,01), `Min`, rejeição de valor negativo e de mais de 2 casas, conforme `data-model.md` Money [FR-011]
- [X] T009 [P] Testes unitários de `Cpf` em `tests/OrderManagement.UnitTests/Domain/CpfTests.cs`: `123.456.789-09` e `12345678909` válidos, dígito verificador errado inválido, todos os dígitos iguais inválido, normalização para 11 dígitos e máscara `***.456.789-**` [FR-033b, FR-033c]
- [X] T010 [P] Testes unitários de `Responsible` em `tests/OrderManagement.UnitTests/Domain/ResponsibleTests.cs`: texto aparado de 1–100 caracteres, vazio/só espaços inválido, >100 inválido, 11 dígitos tratados como CPF (válido armazena só dígitos; inválido falha), exibição mascarada apenas para CPF, conforme `data-model.md` Responsible e `data-model.md` OrderStatusHistoryEntry.Responsible [FR-033a, FR-033b, FR-033c]
- [X] T011 [P] Testes unitários de `BusinessTimeZone` em `tests/OrderManagement.UnitTests/Application/BusinessTimeZoneTests.cs`: o fuso `America/Sao_Paulo` é encontrado; `DateOnly` 2026-01-31 vira intervalo UTC [2026-01-31T03:00Z, 2026-02-01T03:00Z); instante UTC é convertido para offset -03:00 (R-12) [FR-002a, FR-041]
- [X] T012 [P] Testes unitários de `ShippingAddress` em `tests/OrderManagement.UnitTests/Domain/ShippingAddressTests.cs`: CEP com e sem hífen normalizado para 8 dígitos, CEP inválido, UF minúscula normalizada, UF inexistente, tamanhos de cada campo e `Complement` opcional, conforme `data-model.md` ShippingAddress.Street, ShippingAddress.Number, ShippingAddress.Complement, ShippingAddress.District, ShippingAddress.City, ShippingAddress.State e ShippingAddress.ZipCode [FR-024]

### Implementação da fundação

- [X] T013 [P] Criar `Result`, `Result<T>`, `Error` (código, mensagem em português) e `ErrorType` (`Validation`, `NotFound`, `BusinessRule`) em `src/OrderManagement.Domain/Common/Result.cs`, `src/OrderManagement.Domain/Common/Error.cs` e `src/OrderManagement.Domain/Common/ErrorType.cs` (R-10) [FR-025]
- [X] T014 [P] Implementar o value object `Money` em `src/OrderManagement.Domain/ValueObjects/Money.cs` conforme `data-model.md` Money, com `ToCents()`/`FromCents(long)` para persistência (R-11) [FR-011] (depende de T013)
- [X] T015 [P] Criar os enums `OrderStatus`, `SalesChannel` e `PaymentMethod` em `src/OrderManagement.Domain/Orders/OrderStatus.cs`, `src/OrderManagement.Domain/Orders/SalesChannel.cs` e `src/OrderManagement.Domain/Orders/PaymentMethod.cs` com os valores de `data-model.md` Enums, e um método de extensão `ToDisplayName()` com o termo de negócio em português em `src/OrderManagement.Domain/Orders/EnumDisplayNames.cs` [FR-029]
- [X] T016 [P] Implementar `Cpf` em `src/OrderManagement.Domain/ValueObjects/Cpf.cs` (validação de dígitos verificadores, normalização, máscara) e `Responsible` em `src/OrderManagement.Domain/ValueObjects/Responsible.cs` com `Create(string) → Result<Responsible>`, `Value` e `DisplayValue`, conforme `data-model.md` Responsible [FR-033a, FR-033b, FR-033c] (depende de T013)
- [X] T017 [P] Implementar `BrazilianState` (as 27 UFs) em `src/OrderManagement.Domain/ValueObjects/BrazilianState.cs` e o value object `ShippingAddress` com `Create(...) → Result<ShippingAddress>` em `src/OrderManagement.Domain/ValueObjects/ShippingAddress.cs`, conforme `data-model.md` ShippingAddress.Street, ShippingAddress.Number, ShippingAddress.Complement, ShippingAddress.District, ShippingAddress.City, ShippingAddress.State e ShippingAddress.ZipCode [FR-024] (depende de T013)
- [X] T018 Criar as entidades de domínio base, ainda sem comportamento de negócio: `Order` (propriedades com setters privados, construtor privado para o EF, coleções `Items` e `StatusHistory` somente leitura) em `src/OrderManagement.Domain/Orders/Order.cs`; `OrderItem` em `src/OrderManagement.Domain/Orders/OrderItem.cs`; `OrderStatusHistoryEntry` em `src/OrderManagement.Domain/Orders/OrderStatusHistoryEntry.cs`; `ShippingRate` em `src/OrderManagement.Domain/Shipping/ShippingRate.cs`. Seguir `data-model.md` Order.Id, Order.CustomerId, Order.SalesChannel, Order.PaymentMethod, Order.ShippingAddress, Order.Status, Order.Subtotal, Order.Discount, Order.ShippingCost, Order.Total, Order.CreatedAt, Order.UpdatedAt, Order.Version, OrderItem.OrderId, OrderItem.Sku, OrderItem.Quantity, OrderItem.UnitPrice, OrderItem.Subtotal, OrderStatusHistoryEntry.OrderId, OrderStatusHistoryEntry.PreviousStatus, OrderStatusHistoryEntry.NewStatus, OrderStatusHistoryEntry.OccurredAt, OrderStatusHistoryEntry.Responsible, OrderStatusHistoryEntry.Note, ShippingRate.State, ShippingRate.Amount e ShippingRate.FreeShippingThreshold. `Order.AppliedCoupon` não entra aqui: é acrescentada na US3 [FR-004] (depende de T014, T015, T016, T017)
- [X] T019 Criar as abstrações de aplicação em `src/OrderManagement.Application/Abstractions/`: `IOrderRepository.cs` (`AddAsync`, `GetByIdAsync` rastreado com itens e histórico), `IShippingRateRepository.cs` (`GetByStateAsync`), `IUnitOfWork.cs` (`SaveChangesAsync`) e `ConcurrencyConflictException.cs` (R-09, R-13) [FR-004, FR-035] (depende de T018)
- [X] T020 [P] Implementar `BusinessTimeZone` em `src/OrderManagement.Application/Abstractions/BusinessTimeZone.cs`: resolve `America/Sao_Paulo`, converte `DateOnly` em início/fim UTC e `DateTimeOffset` UTC em horário de Brasília (R-12) [FR-002a, FR-041]
- [X] T021 Implementar `OrderUpdateExecutor` em `src/OrderManagement.Application/Orders/Common/OrderUpdateExecutor.cs`: carrega o pedido por id (NotFound → `Error` 404 "Pedido não encontrado."), aplica uma função de domínio que retorna `Result`, salva via `IUnitOfWork` e, em `ConcurrencyConflictException`, recarrega e reaplica uma única vez (R-13) [FR-035] (depende de T013, T018, T019)
- [X] T022 [P] Criar `AddApplication()` em `src/OrderManagement.Application/DependencyInjection.cs` registrando `BusinessTimeZone`, `OrderUpdateExecutor` e `TimeProvider.System` (via `TryAddSingleton`) [FR-004]
- [X] T023 Criar `OrderDbContext` em `src/OrderManagement.Infrastructure/Persistence/OrderDbContext.cs` com `ApplyConfigurationsFromAssembly` e convenções: `Money` → `INTEGER` em centavos via `src/OrderManagement.Infrastructure/Persistence/Converters/MoneyToCentsConverter.cs`, `DateTimeOffset` → `DateTimeOffsetToBinaryConverter`, enums → string (R-11, R-12, R-15) [FR-004, FR-011]
- [X] T024 Implementar `UnitOfWork` em `src/OrderManagement.Infrastructure/Persistence/UnitOfWork.cs`, traduzindo `DbUpdateConcurrencyException` em `ConcurrencyConflictException` (R-13) [FR-035] (depende de T023)
- [X] T025 Criar `AddInfrastructure(IConfiguration)` em `src/OrderManagement.Infrastructure/DependencyInjection.cs`: lê `Database:Provider` (somente `Sqlite`; outro valor lança `NotSupportedException` com mensagem clara) e `ConnectionStrings:Orders`, registra `OrderDbContext`, `IUnitOfWork` e repositórios; adiciona um `IDbConnectionInterceptor` em `src/OrderManagement.Infrastructure/Persistence/SqliteWalInterceptor.cs` que executa `PRAGMA journal_mode=WAL` ao abrir conexões SQLite (R-21, Princípio III) [FR-004]
- [X] T026 [P] Criar `appsettings.json` e `appsettings.Development.json` em `src/OrderManagement.Api/` com `Database:Provider=Sqlite` e `ConnectionStrings:Orders=Data Source=orders.db;Default Timeout=30` [FR-004]
- [X] T027 [P] Implementar `GlobalExceptionHandler` (`IExceptionHandler`) em `src/OrderManagement.Api/ErrorHandling/GlobalExceptionHandler.cs`: `BadHttpRequestException` cuja causa é `JsonException` → 400 ProblemDetails "O corpo da requisição é inválido ou está mal formatado."; demais `BadHttpRequestException` → 400 ProblemDetails "Um ou mais parâmetros da requisição são inválidos."; nenhum texto de exceção em inglês é repassado ao cliente; demais exceções → 500 ProblemDetails "Ocorreu um erro inesperado." sem detalhes internos (R-18) [FR-025]
- [X] T028 [P] Implementar `ResultExtensions` em `src/OrderManagement.Api/ErrorHandling/ResultExtensions.cs`: `Error` de tipo `Validation` → `TypedResults.ValidationProblem` 400; `NotFound` → `TypedResults.Problem` 404; `BusinessRule` → `TypedResults.Problem` 422 com extensão `code` e extensões adicionais opcionais, conforme [contracts/orders-api.md](contracts/orders-api.md) (R-10, R-18) [FR-025, FR-028]
- [X] T029 [P] Implementar o atributo `ResponsibleAttribute` em `src/OrderManagement.Api/Validation/ResponsibleAttribute.cs`, que valida com `Responsible.Create` e usa a mensagem de erro do domínio em português, conforme `data-model.md` Responsible [FR-033a, FR-033b]
- [X] T030 [P] Criar helper `RouteIdParser` em `src/OrderManagement.Api/Endpoints/RouteIdParser.cs`: `Guid.TryParse` do `{id}` em texto; falha → `ValidationProblem` 400 com `errors.id` "O identificador do pedido é inválido." (R-20) [FR-028]
- [X] T031 Configurar `src/OrderManagement.Api/Program.cs`: `AddProblemDetails` (título padrão de validação "Um ou mais campos são inválidos."), `AddExceptionHandler<GlobalExceptionHandler>`, `AddValidation()`, `builder.Services.Configure<RouteHandlerOptions>(o => o.ThrowOnBadRequest = true)` em **todos** os ambientes (para que JSON malformado e falhas de binding cheguem ao `GlobalExceptionHandler` em vez de virarem 400 sem corpo), `JsonStringEnumConverter` (sem aceitar inteiros), `AddApplication()`, `AddInfrastructure()`, `UseExceptionHandler`, aplicação automática de migrations em Development e a chamada `app.MapOrderEndpoints()` sobre um `src/OrderManagement.Api/Endpoints/OrderEndpoints.cs` inicial com o grupo `/api/orders` vazio (R-03, R-18, R-19) [FR-025] (depende de T025, T027)
- [X] T032 [P] Criar `FakeTimeProvider` (derivado de `TimeProvider`, com `SetUtcNow` e `Advance`) em `tests/OrderManagement.UnitTests/Fakes/FakeTimeProvider.cs` e uma cópia em `tests/OrderManagement.IntegrationTests/Infrastructure/FakeTimeProvider.cs` (R-07) [FR-002a]
- [X] T033 Criar fakes em memória em `tests/OrderManagement.UnitTests/Fakes/`: `InMemoryOrderRepository.cs`, `InMemoryShippingRateRepository.cs` e `FakeUnitOfWork.cs` (com opção de lançar `ConcurrencyConflictException` na N-ésima chamada) (R-07) [FR-035] (depende de T018, T019)
- [X] T034 Criar `OrderApiFactory` em `tests/OrderManagement.IntegrationTests/Infrastructure/OrderApiFactory.cs`: `WebApplicationFactory<Program>` com `SqliteConnection("DataSource=:memory:")` mantida aberta, substituição do `OrderDbContext` por essa conexão, `Database.Migrate()` (aplica as migrations reais e o seed via `HasData`), substituição de `TimeProvider` por `FakeTimeProvider` exposto à classe de teste, e helpers `PostJsonAsync`/`ReadProblemAsync` em `tests/OrderManagement.IntegrationTests/Infrastructure/HttpClientExtensions.cs` (R-04) [FR-004] (depende de T031, T032)

**Checkpoint**: a solução compila, `dotnet test` passa nos testes T008–T012 e a API sobe sem rotas de negócio.

---

## Phase 3: User Story 1 - Registrar um novo pedido com totais calculados (Priority: P1) 🎯 MVP

**Goal**: receber o pedido da Aplicação Web, validar a entrada, calcular subtotais, frete por UF e valor
final, gravar com status **Criado** e histórico inicial.

**Independent Test**: `POST /api/orders` com o exemplo da spec (2 × R$ 10,00 + 1 × R$ 25,50, UF SP)
retorna 201 com subtotal 45.50, frete 15.00 e total 60.50; requisições inválidas retornam 400 com todos
os erros; `expectedTotal` divergente retorna 422 sem gravar (quickstart cenários 1, 5, 6, 7).

### Tests for User Story 1 ⚠️

> Escrever primeiro e garantir que falham antes da implementação.

- [X] T035 [P] [US1] Testes unitários de `OrderPricingCalculator` (sem cupom) em `tests/OrderManagement.UnitTests/Domain/OrderPricingCalculatorTests.cs`: exemplo da spec (45.50 + 15.00 = 60.50), frete grátis quando subtotal ≥ `FreeShippingThreshold` (10 × 30.00 → frete 0, total 300.00), limite nulo nunca dá frete grátis, conforme `data-model.md` ShippingRate.Amount, ShippingRate.FreeShippingThreshold e a seção "Cálculo de valores" [FR-006, FR-007, FR-008, FR-010, FR-011]
- [X] T036 [P] [US1] Testes unitários de `Order.Create` em `tests/OrderManagement.UnitTests/Domain/OrderCreateTests.cs`: status `Created`, `Version` 1, `Id` v7, `CreatedAt` = `UpdatedAt` = agora, uma entrada de histórico com `PreviousStatus` nulo e `Responsible` = canal de venda, itens vazios recusados, mais de 100 itens recusados, SKU repetido (sem diferenciar maiúsculas) recusado, valores calculados gravados, conforme `data-model.md` Order.Id, Order.Status, Order.Version, Order.CreatedAt, Order.UpdatedAt, OrderItem.Sku, OrderItem.Quantity, OrderItem.UnitPrice, OrderItem.Subtotal, OrderStatusHistoryEntry.PreviousStatus e OrderStatusHistoryEntry.Responsible [FR-002, FR-003, FR-013, FR-021, FR-022, FR-023]
- [X] T037 [P] [US1] Testes unitários de `CreateOrderService` em `tests/OrderManagement.UnitTests/Application/CreateOrderServiceTests.cs` com fakes: sucesso grava pedido e retorna `OrderDetails`; UF sem `ShippingRate` → `BusinessRule` `shipping.unavailable`; `ExpectedTotal` divergente → `BusinessRule` `order.total_mismatch` com o detalhamento e nada gravado; `ExpectedTotal` igual → sucesso [FR-005, FR-009, FR-012, FR-026]
- [X] T038 [P] [US1] Testes de integração em `tests/OrderManagement.IntegrationTests/CreateOrderEndpointTests.cs`: caminho feliz 201 com `Location`, valores e `statusHistory` conforme [contracts/orders-api.md](contracts/orders-api.md); 400 com `customerId` ausente, `quantity` 0 e `zipCode` "123" listados juntos em `errors` e em português; 400 para JSON malformado; 400 para `salesChannel` desconhecido; 400 para SKU duplicado; 400 para `unitPrice` com 3 casas; 422 `order.total_mismatch` e confirmação de que nada foi gravado [FR-001, FR-005, FR-012, FR-020–FR-026]

### Implementation for User Story 1

- [X] T039 [P] [US1] Adicionar a `ShippingRate` em `src/OrderManagement.Domain/Shipping/ShippingRate.cs` o método `CalculateFor(Money subtotalAfterDiscount) → Money`, e criar `ShippingErrors.Unavailable(uf)` em `src/OrderManagement.Domain/Shipping/ShippingErrors.cs`, conforme `data-model.md` ShippingRate.State, ShippingRate.Amount e ShippingRate.FreeShippingThreshold [FR-008, FR-009]
- [X] T040 [P] [US1] Adicionar a `OrderItem` em `src/OrderManagement.Domain/Orders/OrderItem.cs` a fábrica `Create(sku, quantity, unitPrice) → Result<OrderItem>`, que calcula o subtotal, e a `OrderStatusHistoryEntry` em `src/OrderManagement.Domain/Orders/OrderStatusHistoryEntry.cs` uma fábrica interna usada só pelo agregado (somente leitura após criação), conforme `data-model.md` OrderItem.Sku, OrderItem.Quantity, OrderItem.UnitPrice, OrderItem.Subtotal, OrderStatusHistoryEntry.PreviousStatus, OrderStatusHistoryEntry.NewStatus, OrderStatusHistoryEntry.OccurredAt, OrderStatusHistoryEntry.Responsible e OrderStatusHistoryEntry.Note [FR-006, FR-033, FR-034]
- [X] T041 [US1] Implementar `OrderPricing` (Subtotal, Discount, ShippingCost, Total) em `src/OrderManagement.Domain/Orders/OrderPricing.cs` e `OrderPricingCalculator` em `src/OrderManagement.Domain/Orders/OrderPricingCalculator.cs` seguindo os passos 1, 2, 4 e 5 de "Cálculo de valores" em [data-model.md](data-model.md), com desconto zero nesta história, conforme `data-model.md` Order.Subtotal, Order.Discount, Order.ShippingCost e Order.Total [FR-006, FR-007, FR-008, FR-010, FR-011] (depende de T014, T039)
- [X] T042 [US1] Adicionar ao agregado `Order` a fábrica `Order.Create(customerId, channel, paymentMethod, address, items, pricing, timeProvider) → Result<Order>`, constantes `MaxItems = 100`, `MaxCustomerIdLength = 64`, e `OrderErrors` em `src/OrderManagement.Domain/Orders/Order.cs` e `src/OrderManagement.Domain/Orders/OrderErrors.cs`, conforme `data-model.md` Order.Id, Order.CustomerId, Order.SalesChannel, Order.PaymentMethod, Order.ShippingAddress, Order.Status, Order.CreatedAt, Order.UpdatedAt e Order.Version e as invariantes de Order [FR-002, FR-003, FR-013, FR-023] (depende de T017, T040, T041)
- [X] T043 [US1] Criar o modelo de leitura `OrderDetails` (com itens, pricing, endereço e histórico; o cupom aplicado é incluído na US3 pela T064) e o mapeamento `Order → OrderDetails` em `src/OrderManagement.Application/Orders/OrderDetails.cs` [FR-005, FR-027] (depende de T042)
- [X] T044 [US1] Implementar `CreateOrderCommand` e `CreateOrderService` em `src/OrderManagement.Application/Orders/Create/CreateOrderCommand.cs` e `src/OrderManagement.Application/Orders/Create/CreateOrderService.cs`: busca `ShippingRate` pela UF, calcula valores, compara `ExpectedTotal` (erro `order.total_mismatch` com detalhamento), cria o `Order`, grava via `IOrderRepository` e `IUnitOfWork`; registrar em `AddApplication()` [FR-001, FR-005, FR-009, FR-012, FR-026] (depende de T043)
- [X] T045 [P] [US1] Criar as configurações EF em `src/OrderManagement.Infrastructure/Persistence/Configurations/`: `OrderConfiguration.cs` (PK `Id`, `ShippingAddress` como owned com colunas `ShippingAddress_*`, `Version` como `IsConcurrencyToken`, tamanhos de texto), `OrderItemConfiguration.cs` (índice único `OrderId+Sku`, cascade), `OrderStatusHistoryEntryConfiguration.cs` (cascade, sem update) e `ShippingRateConfiguration.cs`, conforme `data-model.md` Order.CustomerId, Order.SalesChannel, Order.PaymentMethod, Order.Status, Order.Version, OrderItem.OrderId, OrderItem.Sku, OrderStatusHistoryEntry.OrderId, OrderStatusHistoryEntry.Responsible, OrderStatusHistoryEntry.Note, ShippingRate.State, ShippingRate.Amount e ShippingRate.FreeShippingThreshold [FR-004, FR-034, FR-035] (depende de T023, T042)
- [X] T046 [US1] Criar `ShippingRateSeed` com as 27 UFs e os valores de exemplo de [data-model.md](data-model.md#shippingrate-configuração-de-frete) em `src/OrderManagement.Infrastructure/Persistence/Seed/ShippingRateSeed.cs` e aplicá-lo via `HasData` em `ShippingRateConfiguration` (R-16) [FR-008] (depende de T045)
- [X] T047 [P] [US1] Implementar `OrderRepository` (`AddAsync`, `GetByIdAsync` com `Include` de itens e histórico) em `src/OrderManagement.Infrastructure/Persistence/Repositories/OrderRepository.cs` e `ShippingRateRepository` em `src/OrderManagement.Infrastructure/Persistence/Repositories/ShippingRateRepository.cs`; registrar em `AddInfrastructure()` [FR-004] (depende de T045)
- [X] T048 [US1] Gerar a migration inicial com `dotnet ef migrations add InitialCreate --project src/OrderManagement.Infrastructure --startup-project src/OrderManagement.Infrastructure --output-dir Persistence/Migrations` (a factory de design-time em `Infrastructure` mantém o pacote Design fora da Api) e revisar que valores são `INTEGER`, datas `INTEGER` e enums `TEXT`; rodar os testes de integração para validar a migration [FR-004] (depende de T045, T046)
- [X] T049 [P] [US1] Implementar os atributos `MaxDecimalPlacesAttribute` em `src/OrderManagement.Api/Validation/MaxDecimalPlacesAttribute.cs`, `BrazilianStateAttribute` em `src/OrderManagement.Api/Validation/BrazilianStateAttribute.cs` e `EnumValueAttribute` (valida que um texto é um valor do enum informado, sem diferenciar maiúsculas, com a mensagem "Valor inválido para '{campo}'. Valores aceitos: …") em `src/OrderManagement.Api/Validation/EnumValueAttribute.cs`, com mensagens em português [FR-022, FR-024, FR-025]
- [X] T050 [US1] Criar `CreateOrderRequest`, `CreateOrderItemRequest` e `ShippingAddressRequest` em `src/OrderManagement.Api/Contracts/CreateOrderRequest.cs` com DataAnnotations e mensagens em português, `SalesChannel` e `PaymentMethod` recebidos como `string` e validados com `[EnumValue(typeof(...))]` (para que valor desconhecido gere erro por campo e não quebre o JSON inteiro), e `IValidatableObject` para SKU duplicado sem diferenciar maiúsculas, conforme `data-model.md` Order.CustomerId, Order.SalesChannel, Order.PaymentMethod, OrderItem.Sku, OrderItem.Quantity, OrderItem.UnitPrice e os campos de ShippingAddress, mais `ExpectedTotal` (≥ 0, máx. 2 casas) do contrato (R-03) [FR-001, FR-020–FR-025] (depende de T049)
- [X] T051 [US1] Criar `OrderDetailsResponse` e o mapeamento em `src/OrderManagement.Api/Contracts/OrderDetailsResponse.cs` e `src/OrderManagement.Api/Mapping/OrderMappings.cs`: request → `CreateOrderCommand`, convertendo `salesChannel` e `paymentMethod` de texto para os enums do domínio (já validados); `OrderDetails` → resposta com dinheiro em 2 casas, datas com offset de Brasília via `BusinessTimeZone` e `responsible` exibido por `Responsible.DisplayValue`, conforme a seção OrderDetails de [contracts/orders-api.md](contracts/orders-api.md) [FR-002a, FR-005, FR-033c] (depende de T043, T050)
- [X] T052 [US1] Adicionar a rota `POST /api/orders` em `src/OrderManagement.Api/Endpoints/OrderEndpoints.cs`: recebe `CreateOrderRequest`, delega a `CreateOrderService` e retorna `TypedResults.Created("/api/orders/{id}", resposta)` ou `ResultExtensions`; sem nenhuma regra de negócio no handler (Princípios I e II) [FR-001, FR-005] (depende de T044, T051)

**Checkpoint**: T035–T038 passam; quickstart cenários 1, 5, 6 e 7 funcionam.

---

## Phase 4: User Story 2 - Consultar os detalhes de um pedido (Priority: P1)

**Goal**: devolver os detalhes completos de um pedido pelo identificador, com histórico em ordem
cronológica.

**Independent Test**: criar um pedido e fazer `GET /api/orders/{id}`: 200 com todos os campos e
histórico; id inexistente → 404; id mal formado → 400 (quickstart cenários 2 e 15).

### Tests for User Story 2 ⚠️

- [X] T053 [P] [US2] Testes unitários de `GetOrderService` em `tests/OrderManagement.UnitTests/Application/GetOrderServiceTests.cs`: pedido existente → `OrderDetails` com histórico ordenado por `OccurredAt` e desempate por ordem de inserção; inexistente → `NotFound` "Pedido não encontrado." [FR-027, FR-028]
- [X] T054 [P] [US2] Testes de integração em `tests/OrderManagement.IntegrationTests/GetOrderEndpointTests.cs`: caminho feliz 200 comparando todos os campos de OrderDetails com o pedido criado; 404 ProblemDetails em português para Guid inexistente; 400 com `errors.id` para `abc` [FR-027, FR-028]

### Implementation for User Story 2

- [X] T055 [US2] Implementar `GetOrderService` em `src/OrderManagement.Application/Orders/Get/GetOrderService.cs` (consulta via `IOrderRepository.GetByIdAsync`, sem rastreamento quando possível, e mapeamento para `OrderDetails`); registrar em `AddApplication()` [FR-027, FR-028]
- [X] T056 [US2] Adicionar a rota `GET /api/orders/{id}` em `src/OrderManagement.Api/Endpoints/OrderEndpoints.cs` usando `RouteIdParser` e nomeá-la (`WithName("GetOrder")`), e ajustar `POST /api/orders` para gerar o `Location` a partir dessa rota nomeada (R-20) [FR-005, FR-027, FR-028] (depende de T055)

**Checkpoint**: MVP (US1 + US2) completo: pedidos são gravados e consultados.

---

## Phase 5: User Story 3 - Aplicar cupom de desconto ao pedido (Priority: P2)

**Goal**: aceitar um código de cupom opcional na criação, validar e aplicar o desconto sobre o subtotal
dos itens.

**Independent Test**: criar pedidos com `" bemvindo10 "` (desconto 4.55, total 55.95), `EXPIRADO`,
`INATIVO` e `DESCONTO20` abaixo do mínimo (422 com o código específico) e com código mal formado (400)
(quickstart cenários 3 e 4).

### Tests for User Story 3 ⚠️

- [X] T057 [P] [US3] Testes unitários de `Coupon` em `tests/OrderManagement.UnitTests/Domain/CouponTests.cs`: ativo e vigente aplica; inativo → `coupon.inactive`; antes de `ValidFrom` ou depois de `ValidUntil` → `coupon.expired` (limites inclusivos); subtotal abaixo do mínimo → `coupon.minimum_not_reached`; percentual 10% de 45.50 = 4.55; percentual com meio centavo arredonda para cima; valor fixo 20.00 sobre subtotal 15.00 limitado a 15.00; normalização do código (maiúsculas, sem espaços nas pontas), conforme `data-model.md` Coupon.Code, Coupon.Type, Coupon.Value, Coupon.IsActive, Coupon.ValidFrom, Coupon.ValidUntil e Coupon.MinimumOrderValue [FR-015–FR-019]
- [X] T058 [P] [US3] Ampliar `tests/OrderManagement.UnitTests/Domain/OrderPricingCalculatorTests.cs` com cupom: desconto não incide no frete; frete grátis avaliado sobre subtotal após desconto (ex.: subtotal 310.00 com 10% → 279.00 < 300.00 → frete cobrado) [FR-008, FR-010, FR-019]
- [X] T059 [P] [US3] Ampliar `tests/OrderManagement.UnitTests/Application/CreateOrderServiceTests.cs` com cupom: cupom inexistente → `coupon.not_found`; cupom válido grava `AppliedCoupon` com código normalizado; mudar o cupom no repositório depois da criação não altera os valores do pedido; criar `tests/OrderManagement.UnitTests/Fakes/InMemoryCouponRepository.cs` [FR-013, FR-014, FR-017]
- [X] T060 [P] [US3] Testes de integração em `tests/OrderManagement.IntegrationTests/CreateOrderWithCouponEndpointTests.cs` usando o seed: `" bemvindo10 "` → 201 com discount 4.55, total 55.95 e `appliedCoupon.code` `BEMVINDO10`; `EXPIRADO`, `INATIVO`, `DESCONTO20` (subtotal < 100) e `NAOEXISTE` → 422 com `code` correspondente e nada gravado; `"cupom!"` → 400 em `errors.couponCode`. Fixar o relógio do `FakeTimeProvider` em 2026-12-01 [FR-014–FR-019, FR-024]

### Implementation for User Story 3

- [X] T061 [P] [US3] Implementar `CouponType`, `Coupon` (com `Validate(subtotal, now) → Result`, `CalculateDiscount(subtotal) → Money` por tipo e `NormalizeCode(string)`) e `CouponErrors` em `src/OrderManagement.Domain/Coupons/CouponType.cs`, `src/OrderManagement.Domain/Coupons/Coupon.cs` e `src/OrderManagement.Domain/Coupons/CouponErrors.cs`, conforme `data-model.md` Coupon.Code, Coupon.Type, Coupon.Value, Coupon.IsActive, Coupon.ValidFrom, Coupon.ValidUntil e Coupon.MinimumOrderValue [FR-015–FR-019]
- [X] T062 [P] [US3] Implementar o value object `AppliedCoupon` em `src/OrderManagement.Domain/Coupons/AppliedCoupon.cs`, conforme `data-model.md` AppliedCoupon.Code, AppliedCoupon.Type, AppliedCoupon.Value e Order.AppliedCoupon [FR-013]
- [X] T063 [US3] Estender `OrderPricingCalculator` (passo 3 de "Cálculo de valores") para receber um `Coupon` opcional e o instante atual, e acrescentar ao agregado a propriedade anulável `Order.AppliedCoupon`, com `Order.Create` passando a recebê-la e guardá-la, em `src/OrderManagement.Domain/Orders/OrderPricingCalculator.cs` e `src/OrderManagement.Domain/Orders/Order.cs`, conforme `data-model.md` Order.Discount e Order.AppliedCoupon [FR-010, FR-013, FR-018, FR-019] (depende de T061, T062)
- [X] T064 [US3] Criar `ICouponRepository` (`GetByCodeAsync` com código normalizado) em `src/OrderManagement.Application/Abstractions/ICouponRepository.cs` e estender `CreateOrderCommand`/`CreateOrderService` com `CouponCode` opcional: normaliza, busca, `coupon.not_found` se ausente, repassa ao calculador; incluir `AppliedCoupon` em `OrderDetails` [FR-014, FR-015, FR-017] (depende de T063)
- [X] T065 [P] [US3] Criar `CouponConfiguration` em `src/OrderManagement.Infrastructure/Persistence/Configurations/CouponConfiguration.cs`, o seed de [data-model.md](data-model.md#coupon-cupom-de-desconto) em `src/OrderManagement.Infrastructure/Persistence/Seed/CouponSeed.cs`, e mapear `AppliedCoupon` como owned opcional (colunas `AppliedCoupon_*`) em `OrderConfiguration.cs`, conforme `data-model.md` Coupon.Code, Coupon.Value, Coupon.MinimumOrderValue, AppliedCoupon.Code, AppliedCoupon.Type e AppliedCoupon.Value, com `Coupon.ValidFrom` e `Coupon.ValidUntil` convertidos conforme a nota de validade do seed em `data-model.md` (R-16) [FR-013, FR-016]
- [X] T066 [US3] Implementar `CouponRepository` em `src/OrderManagement.Infrastructure/Persistence/Repositories/CouponRepository.cs`, registrar em `AddInfrastructure()`, gerar a migration `AddCoupons` e rodar os testes de integração para validá-la [FR-016] (depende de T064, T065)
- [X] T067 [US3] Adicionar `CouponCode` (opcional, 3–30 caracteres `[A-Za-z0-9-]` após aparar espaços) a `CreateOrderRequest` em `src/OrderManagement.Api/Contracts/CreateOrderRequest.cs`, repassá-lo no mapeamento e incluir `appliedCoupon` em `OrderDetailsResponse` (percentual exibido como 10, valor fixo em reais), conforme `data-model.md` Coupon.Code, AppliedCoupon.Code, AppliedCoupon.Type e AppliedCoupon.Value [FR-001, FR-024, FR-027] (depende de T064)

**Checkpoint**: T057–T060 passam; quickstart cenários 3 e 4 funcionam; US1 e US2 continuam passando.

---

## Phase 6: User Story 4 - Avançar o status do pedido (Priority: P2)

**Goal**: aplicar somente as transições de avanço permitidas, registrando responsável e observação no
histórico.

**Independent Test**: criar pedido e avançar `PaymentApproved` → `Picking` → `Shipped` → `Delivered`
(200 em cada passo, 5 entradas no histórico); `Created` → `Shipped` → 422; sem `responsible` → 400
(quickstart cenários 8 e 9).

### Tests for User Story 4 ⚠️

- [X] T068 [P] [US4] Testes unitários de `OrderStatusTransitions` em `tests/OrderManagement.UnitTests/Domain/OrderStatusTransitionsTests.cs`: as 4 transições permitidas; todas as demais combinações recusadas (teoria com `MemberData`); `Delivered` e `Cancelled` finais, conforme `data-model.md` Order.Status e a tabela "Máquina de estados" [FR-029–FR-032]
- [X] T069 [P] [US4] Testes unitários de `Order.AdvanceTo` em `tests/OrderManagement.UnitTests/Domain/OrderAdvanceToTests.cs`: transição válida muda status, incrementa `Version`, atualiza `UpdatedAt` e acrescenta entrada com anterior, novo, data, responsável e observação; transição inválida → `order.invalid_transition` com status atual em português e pedido inalterado; estado final → `order.final_status`; mesmo status → recusado; `AdvanceTo(Cancelled)` → `order.use_cancellation`, conforme `data-model.md` Order.Version, Order.UpdatedAt, OrderStatusHistoryEntry.NewStatus e OrderStatusHistoryEntry.Note [FR-031–FR-034]
- [X] T070 [P] [US4] Testes unitários de `ChangeOrderStatusService` em `tests/OrderManagement.UnitTests/Application/ChangeOrderStatusServiceTests.cs`: pedido inexistente → `NotFound`; sucesso grava; `FakeUnitOfWork` lançando conflito uma vez → reaplica e conclui; conflito em que o estado recarregado torna a transição inválida → `BusinessRule` [FR-035]
- [X] T071 [P] [US4] Testes de integração em `tests/OrderManagement.IntegrationTests/ChangeOrderStatusEndpointTests.cs`: fluxo completo até `Delivered` com 200 e histórico de 5 entradas; 422 `order.invalid_transition` para `Created`→`Shipped`; 422 `order.final_status` após `Delivered`; 400 sem `responsible`, com `responsible` de 101 caracteres e com `targetStatus` desconhecido; 404 para pedido inexistente [FR-029–FR-033a]

### Implementation for User Story 4

- [X] T072 [P] [US4] Implementar `OrderStatusTransitions` (tabela de transições de avanço e verificação de estado final) em `src/OrderManagement.Domain/Orders/OrderStatusTransitions.cs`, conforme a tabela "Máquina de estados" de [data-model.md](data-model.md) [FR-030, FR-032]
- [X] T073 [US4] Implementar `Order.AdvanceTo(OrderStatus target, Responsible responsible, string? note, TimeProvider) → Result` e os erros `order.invalid_transition`, `order.final_status` e `order.use_cancellation` (mensagens com `ToDisplayName()`) em `src/OrderManagement.Domain/Orders/Order.cs` e `src/OrderManagement.Domain/Orders/OrderErrors.cs`, conforme `data-model.md` Order.Status, Order.UpdatedAt, Order.Version e OrderStatusHistoryEntry.Note [FR-031, FR-033, FR-034] (depende de T072)
- [X] T074 [US4] Implementar `ChangeOrderStatusCommand` e `ChangeOrderStatusService` (via `OrderUpdateExecutor`) em `src/OrderManagement.Application/Orders/ChangeStatus/ChangeOrderStatusCommand.cs` e `src/OrderManagement.Application/Orders/ChangeStatus/ChangeOrderStatusService.cs`; registrar em `AddApplication()` [FR-030, FR-035] (depende de T073)
- [X] T075 [US4] Criar `ChangeOrderStatusRequest` (`TargetStatus` obrigatório, recebido como `string` e validado com `[EnumValue(typeof(OrderStatus))]`, `Responsible` com `[Responsible]`, `Note` até 500) em `src/OrderManagement.Api/Contracts/ChangeOrderStatusRequest.cs`, conforme `data-model.md` OrderStatusHistoryEntry.Responsible e OrderStatusHistoryEntry.Note, e adicionar a rota `POST /api/orders/{id}/status-transitions` em `src/OrderManagement.Api/Endpoints/OrderEndpoints.cs` retornando 200 com `OrderDetailsResponse` [FR-030, FR-033a] (depende de T074)

**Checkpoint**: T068–T071 passam; quickstart cenários 8 e 9 funcionam.

---

## Phase 7: User Story 5 - Cancelar um pedido elegível (Priority: P2)

**Goal**: cancelar pedidos em `Created`, `PaymentApproved` ou `Picking`, exigindo motivo e responsável
(que pode ser o CPF do cliente).

**Independent Test**: cancelar pedido `PaymentApproved` com motivo e CPF `123.456.789-09` → 200 com
histórico mostrando `***.456.789-**`; cancelar pedido `Delivered` → 422; sem motivo ou com CPF
`111.111.111-11` → 400 (quickstart cenários 10, 11 e 12).

### Tests for User Story 5 ⚠️

- [X] T076 [P] [US5] Testes unitários de `Order.Cancel` em `tests/OrderManagement.UnitTests/Domain/OrderCancelTests.cs`: cancelável em `Created`, `PaymentApproved` e `Picking`; `Shipped`, `Delivered` e `Cancelled` → `order.not_cancellable` sem nova entrada; motivo vazio/só espaços ou >500 recusado; histórico com motivo e responsável; `Version` incrementada, conforme `data-model.md` OrderStatusHistoryEntry.Note e OrderStatusHistoryEntry.Responsible [FR-036–FR-039]
- [X] T077 [P] [US5] Testes unitários de `CancelOrderService` em `tests/OrderManagement.UnitTests/Application/CancelOrderServiceTests.cs`: inexistente → `NotFound`; sucesso grava; conflito concorrente com pedido já `Shipped` no recarregamento → `order.not_cancellable` [FR-035, FR-036, FR-038]
- [X] T078 [P] [US5] Testes de integração em `tests/OrderManagement.IntegrationTests/CancelOrderEndpointTests.cs`: caminho feliz 200 com `status` `Cancelled` e histórico com CPF mascarado e motivo; 422 após avançar até `Shipped`; 422 em pedido já cancelado; 400 sem `reason`; 400 com `responsible` `111.111.111-11`; 404 para pedido inexistente [FR-033b, FR-033c, FR-036–FR-039]

### Implementation for User Story 5

- [X] T079 [US5] Implementar `Order.Cancel(string reason, Responsible responsible, TimeProvider) → Result` e o erro `order.not_cancellable` em `src/OrderManagement.Domain/Orders/Order.cs` e `src/OrderManagement.Domain/Orders/OrderErrors.cs`, conforme `data-model.md` OrderStatusHistoryEntry.Note (motivo obrigatório no cancelamento) [FR-036–FR-039]
- [X] T080 [US5] Implementar `CancelOrderCommand` e `CancelOrderService` (via `OrderUpdateExecutor`) em `src/OrderManagement.Application/Orders/Cancel/CancelOrderCommand.cs` e `src/OrderManagement.Application/Orders/Cancel/CancelOrderService.cs`; registrar em `AddApplication()` [FR-035, FR-036] (depende de T079)
- [X] T081 [US5] Criar `CancelOrderRequest` (`Reason` obrigatório 1–500 não só espaços, `Responsible` com `[Responsible]`) em `src/OrderManagement.Api/Contracts/CancelOrderRequest.cs`, conforme `data-model.md` OrderStatusHistoryEntry.Note e OrderStatusHistoryEntry.Responsible, e adicionar a rota `POST /api/orders/{id}/cancellation` em `src/OrderManagement.Api/Endpoints/OrderEndpoints.cs` retornando 200 com `OrderDetailsResponse` [FR-036, FR-037] (depende de T080)

**Checkpoint**: T076–T078 passam; quickstart cenários 10, 11 e 12 funcionam.

---

## Phase 8: User Story 6 - Listar pedidos com filtros e paginação (Priority: P3)

**Goal**: listar pedidos paginados, filtrando por cliente, status, canal e intervalo de datas em horário
de Brasília.

**Independent Test**: com pedidos conhecidos de clientes, status, canais e datas variados, cada filtro
isolado e combinado devolve exatamente os pedidos esperados com metadados corretos; parâmetros inválidos
→ 400 (quickstart cenários 13 e 14).

### Tests for User Story 6 ⚠️

- [X] T082 [P] [US6] Testes unitários de `ListOrdersService` em `tests/OrderManagement.UnitTests/Application/ListOrdersServiceTests.cs`: converte `From`/`To` em intervalo UTC de dias inteiros de Brasília; calcula `TotalPages` (ex.: 45 itens / 20 = 3); página além da última → lista vazia com metadados; padrões `Page` 1 e `PageSize` 20; ampliar `tests/OrderManagement.UnitTests/Fakes/InMemoryOrderRepository.cs` com `SearchAsync` [FR-040–FR-043]
- [X] T083 [P] [US6] Testes de integração em `tests/OrderManagement.IntegrationTests/ListOrdersEndpointTests.cs`: sem filtros ordena por `createdAt` desc; filtro por cliente; filtros combinados status + canal + datas; pedido criado às 22h de 31/01 em Brasília (relógio fixado em 2026-02-01T01:00Z) aparece em `from=to=2026-01-31` e não em `2026-02-01`; página além da última; nenhum resultado → total 0; 400 para `page=0`, `pageSize=500`, `from` > `to`, `status=Foo` e `from=2026-13-01`; resumo com `itemCount` e `total` [FR-040–FR-045]

### Implementation for User Story 6

- [X] T084 [P] [US6] Criar `ListOrdersQuery`, `OrderSummary` e `PagedResult<T>` em `src/OrderManagement.Application/Orders/List/ListOrdersQuery.cs`, `src/OrderManagement.Application/Orders/List/OrderSummary.cs` e `src/OrderManagement.Application/Orders/List/PagedResult.cs`, com constantes `DefaultPageSize = 20` e `MaxPageSize = 100` [FR-040, FR-043, FR-044]
- [X] T085 [US6] Adicionar `SearchAsync(OrderSearchCriteria criteria, int page, int pageSize)` (critérios com intervalo UTC já resolvido) a `src/OrderManagement.Application/Abstractions/IOrderRepository.cs` e implementar `ListOrdersService` em `src/OrderManagement.Application/Orders/List/ListOrdersService.cs` usando `BusinessTimeZone`; registrar em `AddApplication()` [FR-041, FR-042] (depende de T084)
- [X] T086 [US6] Implementar `SearchAsync` em `src/OrderManagement.Infrastructure/Persistence/Repositories/OrderRepository.cs`: filtros combinados, `CountAsync`, ordenação `CreatedAt` desc e `Id` desc, `Skip/Take` e projeção direta para `OrderSummary` sem carregar histórico (R-17), conforme `data-model.md` Order.CustomerId, Order.Status, Order.SalesChannel, Order.CreatedAt e Order.Total [FR-041–FR-044] (depende de T085)
- [X] T087 [US6] Adicionar índices em `Order.CustomerId`, `Order.Status`, `Order.SalesChannel` e `Order.CreatedAt` em `src/OrderManagement.Infrastructure/Persistence/Configurations/OrderConfiguration.cs`, conforme os índices de Order em [data-model.md](data-model.md), gerar a migration `AddOrderListingIndexes` e rodar os testes de integração para validá-la (SC-007) [FR-041]
- [X] T088 [US6] Criar `ListOrdersRequest` (para `[AsParameters]`, com `CustomerId` até 64, `Status`, `SalesChannel`, `From` e `To` recebidos como `string?` e validados no `IValidatableObject` (enum válido, data no formato `yyyy-MM-dd`, `From` ≤ `To`) com erro por campo, `Page` ≥ 1, `PageSize` 1–100, mensagens em português) e `PagedResponse<OrderSummaryResponse>` em `src/OrderManagement.Api/Contracts/ListOrdersRequest.cs` e `src/OrderManagement.Api/Contracts/OrderSummaryResponse.cs`; garantir que valores inválidos de enum/data na query resultem em 400 ProblemDetails em português; adicionar a rota `GET /api/orders` em `src/OrderManagement.Api/Endpoints/OrderEndpoints.cs` [FR-040, FR-045] (depende de T085)

**Checkpoint**: T082–T083 passam; quickstart cenários 13 e 14 funcionam; todas as histórias passam.

---

## Phase 9: Polish & Cross-Cutting Concerns

**Purpose**: critérios de sucesso transversais, conformidade com a constituição e validação final.

- [X] T089 [P] Teste de arquitetura em `tests/OrderManagement.UnitTests/Architecture/LayeringTests.cs` (reflexão sobre `Assembly.GetReferencedAssemblies`, sem dependência nova): `Domain` não referencia nenhum projeto nem `Microsoft.EntityFrameworkCore`/`Microsoft.AspNetCore`; `Application` não referencia `Microsoft.EntityFrameworkCore` nem `Microsoft.AspNetCore` (Princípios I a III) [FR-004]
- [X] T090 [P] Teste de integração de concorrência em `tests/OrderManagement.IntegrationTests/ConcurrencyTests.cs`: 50 `POST /api/orders` em paralelo contra SQLite em arquivo temporário (WAL) resultam em 50 pedidos distintos; cancelamento e envio simultâneos no mesmo pedido aplicam só um e mantêm o histórico consistente (SC-008) [FR-035]
- [X] T091 [P] Teste de desempenho em `tests/OrderManagement.IntegrationTests/PerformanceTests.cs`, marcado com `[Trait("Category", "Performance")]` e fora da execução padrão: usa SQLite em arquivo temporário, gera 100.000 pedidos pelo próprio `OrderDbContext` em lotes de 5.000 com `ChangeTracker.AutoDetectChangesEnabled = false`, mede 50 chamadas de `GET /api/orders` com filtros combinados e 50 de `GET /api/orders/{id}` e confirma p95 < 1 s (SC-007) [FR-041]
- [X] T092 [P] Teste de integração em `tests/OrderManagement.IntegrationTests/ErrorFormatTests.cs` garantindo que todas as respostas 400, 404 e 422 têm `Content-Type: application/problem+json` e textos em português, incluindo um cenário com a factory em ambiente `Production` (`builder.UseEnvironment("Production")`) que envia JSON malformado e `?status=Foo` e verifica 400 `application/problem+json` em português (Princípio V) [FR-025]
- [X] T093 Revisão de conformidade: endpoints sem regra de negócio nem acesso a dados (Princípios I e II), nenhum SQL bruto fora de `Infrastructure` (Princípio III), nenhuma dependência além das justificadas em [plan.md](plan.md#dependências-princípio-vi) (Princípio VI), identificadores em inglês e mensagens em português; registrar achados e correções em `specs/001-order-management-api/checklists/constitution-review.md` [FR-025]
- [X] T094 Executar todos os cenários de [quickstart.md](quickstart.md) contra a API em execução com `orders.db` recém-criado e corrigir divergências [FR-001–FR-045]

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: sem dependências.
- **Foundational (Phase 2)**: depende do Setup; bloqueia todas as histórias.
- **US1 (Phase 3)**: depende da Fundação. Cria o agregado `Order`, a persistência e a rota de criação.
- **US2 (Phase 4)**: depende de US1 (precisa de pedidos gravados e do `OrderDetails`).
- **US3, US4, US5, US6 (Phases 5–8)**: dependem de US1; são independentes entre si e de US2.
- **Polish (Phase 9)**: depende das histórias desejadas.

### User Story Dependencies

```text
Setup → Foundational → US1 ─┬─► US2 (P1, fecha o MVP)
                            ├─► US3 (P2, cupons)
                            ├─► US4 (P2, transições)
                            ├─► US5 (P2, cancelamento)
                            └─► US6 (P3, listagem)
                                        └─► Polish
```

- US4 e US5 compartilham `OrderUpdateExecutor` e `ResponsibleAttribute`, criados na Fundação, por isso
  não dependem uma da outra.
- US3, US4, US5 e US6 alteram `OrderEndpoints.cs` e `Order.cs`; se executadas em paralelo, integrar com
  cuidado nesses dois arquivos.

### Within Each User Story

- Testes primeiro, falhando antes da implementação (Princípio IV).
- Domínio → aplicação → infraestrutura → contratos e endpoint.
- História concluída e testada antes de passar para a próxima prioridade.

### Parallel Opportunities

- Setup: T003–T006.
- Fundação: testes T008–T012; implementação T013 primeiro, depois T014–T017 em paralelo, e também T020, T022, T026–T030 e T032 (T018 depende dos value objects; T019 e T033 dependem de T018).
- Em cada história, todos os testes marcados [P] e as entidades de domínio marcadas [P].
- Após US1: US3, US4, US5 e US6 podem ser desenvolvidas em paralelo por pessoas diferentes.
- Polish: T089–T092.

---

## Parallel Example: User Story 1

```bash
# Testes de US1 juntos (devem falhar):
Task: "T035 Testes de OrderPricingCalculator em tests/OrderManagement.UnitTests/Domain/OrderPricingCalculatorTests.cs"
Task: "T036 Testes de Order.Create em tests/OrderManagement.UnitTests/Domain/OrderCreateTests.cs"
Task: "T037 Testes de CreateOrderService em tests/OrderManagement.UnitTests/Application/CreateOrderServiceTests.cs"
Task: "T038 Testes de integração em tests/OrderManagement.IntegrationTests/CreateOrderEndpointTests.cs"

# Peças de domínio de US1 juntas:
Task: "T039 ShippingRate em src/OrderManagement.Domain/Shipping/ShippingRate.cs"
Task: "T040 OrderItem e OrderStatusHistoryEntry em src/OrderManagement.Domain/Orders/"
```

## Parallel Example: após US1

```bash
Task: "Phase 5 (US3) — cupons"
Task: "Phase 6 (US4) — transições de status"
Task: "Phase 7 (US5) — cancelamento"
Task: "Phase 8 (US6) — listagem"
```

---

## Implementation Strategy

### MVP First (US1 + US2)

1. Phase 1: Setup.
2. Phase 2: Foundational (bloqueia tudo).
3. Phase 3: US1 (criar pedido com valores calculados).
4. Phase 4: US2 (consultar pedido).
5. **Parar e validar**: quickstart cenários 1, 2, 5, 6, 7 e 15.

### Incremental Delivery

1. Setup + Fundação → base pronta.
2. US1 + US2 → MVP (pedidos gravados e consultáveis).
3. US3 → cupons.
4. US4 → ciclo de status.
5. US5 → cancelamento.
6. US6 → listagem.
7. Polish → critérios de desempenho, concorrência e conformidade.

Cada incremento mantém as histórias anteriores passando.

---

## Notes

- [P] = arquivos diferentes, sem dependência de tarefa incompleta.
- [USn] liga a tarefa à história para rastreabilidade.
- Fazer commit ao fim de cada tarefa ou grupo lógico, no formato `tipo(escopo): descrição FR-xxx`
  (ex.: `feat(orders): cria endpoint de criação de pedido FR-001`).
- Parar em qualquer checkpoint para validar a história de forma independente.
- Evitar: tarefas vagas, conflitos no mesmo arquivo em paralelo, dependências entre histórias que quebrem
  a independência.
