# Research: API de Gestão de Pedidos

**Feature**: [spec.md](spec.md) | **Plan**: [plan.md](plan.md) | **Date**: 2026-12-01

Este documento registra as decisões técnicas da feature e suas justificativas. As decisões de
dependência (R-01 a R-07) atendem ao Princípio VI da constituição. As demais (R-08 a R-20) registram
escolhas de arquitetura e design. Todas foram aprovadas pelo responsável pela feature em 2026-12-01.

Itens avaliados e **não adotados** nesta versão: OpenAPI + interface Scalar, provider PostgreSQL e
migrations separadas por provider (ver "Decisões adiadas" ao final).

---

## Dependências (Princípio VI)

### R-01 — `Microsoft.EntityFrameworkCore.Sqlite`

- **Decision**: usar o provider SQLite do EF Core como banco desta versão, referenciado **somente** pelo
  projeto `OrderManagement.Infrastructure`.
- **Rationale**: SQLite foi definido pelo responsável da feature; é um arquivo local, sem servidor, o que
  simplifica desenvolvimento e testes. O EF Core é exigido pelo Princípio III. Confinar o pacote à
  infraestrutura mantém o provider trocável por configuração.
- **Problema resolvido / por que a plataforma não basta**: o .NET não traz provider de banco; o EF Core
  precisa de um pacote de provider.
- **Alternatives considered**: PostgreSQL desde já (exige servidor no ambiente de desenvolvimento;
  adiado); EF Core InMemory (não é banco relacional real, não testa constraints nem SQL gerado).

### R-02 — `Microsoft.EntityFrameworkCore.Design` + ferramenta `dotnet-ef`

- **Decision**: usar o pacote `Microsoft.EntityFrameworkCore.Design` (com `PrivateAssets=all`) no projeto
  de infraestrutura e a ferramenta local `dotnet-ef` (manifesto `.config/dotnet-tools.json`) para criar e
  aplicar migrations.
- **Rationale**: migrations versionam o schema junto com o código e permitem recriar o banco em qualquer
  ambiente.
- **Problema resolvido / por que a plataforma não basta**: o runtime do EF Core não gera migrations; a
  geração depende desse pacote e da ferramenta.
- **Alternatives considered**: `EnsureCreated()` (não evolui schema existente); scripts SQL manuais
  (contraria o Princípio III e espalha SQL).

### R-03 — Validação nativa das Minimal APIs do .NET 10 (sem FluentValidation)

- **Decision**: usar `builder.Services.AddValidation()` do .NET 10 com DataAnnotations nos records de
  requisição e `IValidatableObject` para regras entre campos (SKU duplicado, intervalo de datas). As
  mensagens são definidas em português em cada atributo (`ErrorMessage`). Enums e datas de entrada
  (corpo e query) são recebidos como texto e validados por `EnumValueAttribute` ou pelo
  `IValidatableObject`, para que um valor desconhecido gere erro no campo e não quebre a
  desserialização da requisição inteira.
- **Rationale**: a validação nativa gera automaticamente `ValidationProblemDetails` com HTTP 400 e todos
  os erros por campo (Princípio V, FR-025), sem pacote adicional.
- **Problema resolvido**: validação declarativa de entrada. **Nenhuma dependência nova é adicionada.**
- **Alternatives considered**: FluentValidation (mais expressivo para regras compostas, mas é dependência
  extra e exige filtro próprio para produzir o 400); validação manual no endpoint (verborrágica e propensa
  a inconsistência).

### R-04 — `Microsoft.AspNetCore.Mvc.Testing`

- **Decision**: usar `WebApplicationFactory<Program>` no projeto de testes de integração.
- **Rationale**: o Princípio IV exige ao menos um teste de integração por endpoint exercitando a pipeline
  HTTP real (rotas, DI, validação, serialização, persistência).
- **Problema resolvido / por que a plataforma não basta**: hospedar a aplicação em memória para testes
  exige esse pacote; não há equivalente no SDK base.
- **Alternatives considered**: subir a API como processo separado (lento, frágil, difícil de isolar).

### R-05 — `xunit`, `xunit.runner.visualstudio`, `Microsoft.NET.Test.Sdk`

- **Decision**: xUnit como framework de testes unitários e de integração, com o runner e o SDK de testes.
- **Rationale**: exigido pela constituição (Princípio IV e seção Stack).
- **Alternatives considered**: nenhuma (decisão constitucional).

### R-06 — Asserções nativas do xUnit (sem FluentAssertions)

- **Decision**: usar apenas `Assert.*` do xUnit.
- **Rationale**: o FluentAssertions passou a ter licença comercial a partir da versão 8; as asserções do
  xUnit cobrem as necessidades da feature. **Nenhuma dependência nova é adicionada.**
- **Alternatives considered**: FluentAssertions 8+ (licença paga); FluentAssertions 7 (versão congelada);
  Shouldly (gratuito, mas desnecessário).

### R-07 — Sem biblioteca de mock

- **Decision**: não usar Moq, NSubstitute ou similares. Testes de aplicação usam fakes escritos à mão
  (repositórios em memória) e um `FakeTimeProvider` próprio derivado de `TimeProvider`; testes de
  integração usam SQLite em memória.
- **Rationale**: os pontos de variação são poucos e pequenos (repositórios e relógio); fakes explícitos
  são mais legíveis e evitam acoplamento a detalhes de chamada. **Nenhuma dependência nova é
  adicionada** (nem `Microsoft.Extensions.TimeProvider.Testing`).
- **Alternatives considered**: NSubstitute/Moq (dependência extra; Moq teve histórico de problema de
  privacidade); `Microsoft.Extensions.TimeProvider.Testing` (pacote extra para uma classe de poucas linhas).

### R-22 — `Microsoft.Extensions.DependencyInjection.Abstractions` em Application

- **Decision**: referenciar o pacote de abstrações de DI no projeto `OrderManagement.Application` para
  expor `AddApplication(this IServiceCollection)`. Registrado durante a implementação (2026-12-01).
- **Rationale**: a camada de aplicação registra seus próprios serviços (SRP na composição), e o
  pacote contém só interfaces e extensões de registro, sem ASP.NET Core.
- **Problema resolvido / por que a plataforma não basta**: uma classlib `net10.0` não tem
  `IServiceCollection` sem esse pacote; a alternativa (`FrameworkReference` a `Microsoft.AspNetCore.App`)
  levaria ASP.NET Core para a aplicação, violando o Princípio II.
- **Alternatives considered**: registrar os serviços de aplicação no projeto `Api` (funciona, mas espalha
  conhecimento da aplicação pela composição HTTP).

---

## Arquitetura e design

### R-08 — Quatro projetos de produção + dois de teste

- **Decision**: `OrderManagement.Domain`, `OrderManagement.Application`, `OrderManagement.Infrastructure`,
  `OrderManagement.Api`, `OrderManagement.UnitTests`, `OrderManagement.IntegrationTests`.
  Referências: Api → Application, Infrastructure; Infrastructure → Application; Application → Domain.
  Domain não referencia nada.
- **Rationale**: o compilador passa a impedir as violações dos Princípios I a III: `Application` e
  `Domain` não conseguem referenciar EF Core, provider de banco nem ASP.NET Core. Aplica DIP (SOLID).
- **Alternatives considered**: projeto único com pastas (mais simples, mas a separação depende só de
  disciplina e revisão).

### R-09 — Repositórios por agregado

- **Decision**: interfaces `IOrderRepository`, `ICouponRepository`, `IShippingRateRepository` e
  `IUnitOfWork` definidas em `Application`; implementações com EF Core em `Infrastructure`.
- **Rationale**: a aplicação depende de abstrações do seu próprio domínio, não do EF Core (DIP, ISP);
  serviços de aplicação ficam testáveis com fakes (R-07); `Application` nem referencia EF Core.
- **Alternatives considered**: interface `IAppDbContext` exposta à aplicação (menos código, mas leva
  `DbSet`, `Include` e tipos do EF para a camada de aplicação).

### R-10 — Padrão Result para erros de negócio

- **Decision**: operações de domínio e de aplicação retornam `Result`/`Result<T>` com um `Error`
  (código, mensagem em português, tipo: `Validation`, `NotFound`, `BusinessRule`). A camada HTTP traduz o
  tipo para status (400, 404, 422). Exceções ficam para falhas inesperadas, tratadas globalmente como 500.
- **Rationale**: fluxo explícito, sem exceções para controle de fluxo; o domínio não conhece HTTP
  (Princípio II).
- **Alternatives considered**: exceções de domínio mapeadas por middleware (fluxo implícito, custo de
  exceções, fácil esquecer um mapeamento).

### R-11 — Dinheiro como `Money` no domínio e inteiro em centavos no banco

- **Decision**: value object `Money` (decimal, 2 casas, arredondamento `MidpointRounding.AwayFromZero`);
  persistido como `INTEGER` em centavos via `ValueConverter`.
- **Rationale**: o SQLite não tem tipo decimal (o EF grava como `TEXT`, quebrando soma, comparação e
  ordenação). Centavos inteiros se comportam igual em SQLite e PostgreSQL. O arredondamento atende ao
  FR-011 (meio centavo para cima).
- **Alternatives considered**: `decimal` como `TEXT` (consultas incorretas); `double` (erro de
  representação binária, inaceitável para dinheiro).

### R-12 — Datas em UTC no banco; horário de Brasília na borda

- **Decision**: o domínio usa `DateTimeOffset` em UTC obtido de `TimeProvider`; o banco grava com
  `DateTimeOffsetToBinaryConverter` (inteiro ordenável). Filtros de data (`DateOnly`) são convertidos para
  o intervalo UTC equivalente ao dia inteiro em `America/Sao_Paulo`; respostas exibem datas com offset de
  Brasília (ex.: `2026-12-01T14:30:00-03:00`). Validade de cupons é comparada no instante UTC.
- **Rationale**: o provider SQLite não compara nem ordena `DateTimeOffset` em consultas; inteiros sim. O
  fuso é resolvido por `TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo")` (IANA funciona no
  Windows via ICU desde o .NET 6). Sem dependência (NodaTime descartado).
- **Alternatives considered**: `DateTime` local (ambíguo); `DateTimeOffset` como texto (não ordena);
  NodaTime (dependência extra).

### R-13 — Concorrência otimista por versão

- **Decision**: o pedido tem uma propriedade `Version` (inteiro) marcada como `IsConcurrencyToken()` e
  incrementada pelo domínio a cada mudança. Em `DbUpdateConcurrencyException`, a infraestrutura lança
  `ConcurrencyConflictException` (definida em `Application`); o serviço recarrega o pedido e reaplica a
  operação **uma vez**, de modo que a segunda solicitação é avaliada contra o estado resultante (422 se a
  transição deixou de ser válida).
- **Rationale**: atende FR-035 e o edge case de cancelar e enviar simultaneamente. SQLite não tem
  `rowversion`; um token manual funciona igual em SQLite e PostgreSQL.
- **Alternatives considered**: lock pessimista (não portável no SQLite); última escrita vence (viola FR-035).

### R-14 — Identificador do pedido como `Guid` v7

- **Decision**: `Guid.CreateVersion7(timeProvider.GetUtcNow())`, gerado no domínio.
- **Rationale**: não revela volume de pedidos (diferente de sequencial) e é ordenável no tempo, o que
  reduz fragmentação de índice. Nativo do .NET 9+.
- **Alternatives considered**: inteiro sequencial (expõe volume); Guid v4 (fragmenta índice).

### R-15 — Enums gravados como texto

- **Decision**: `OrderStatus`, `SalesChannel`, `PaymentMethod` e `CouponType` persistidos com
  `HasConversion<string>()` e serializados em JSON como string (`JsonStringEnumConverter`).
- **Rationale**: banco e payloads legíveis; reordenar valores do enum não corrompe dados.
- **Alternatives considered**: inteiros (ilegíveis, frágeis a reordenação).

### R-16 — Cupons e frete em tabelas com seed na migration

- **Decision**: tabelas `Coupons` e `ShippingRates` populadas com `HasData` (27 UFs, com valor de frete e
  limite de frete grátis por UF; cupons de exemplo). Alterações futuras são feitas por nova migration ou
  por carga direta na tabela, sem endpoints (decisão de clarificação).
- **Rationale**: dados consultáveis por SQL, versionados junto do schema e prontos nos testes de integração
  (`EnsureCreated`/`Migrate` aplicam o seed).
- **Alternatives considered**: `appsettings.json` (sem consulta, mistura configuração técnica com dado de
  negócio).

### R-17 — Paginação por página e tamanho (offset)

- **Decision**: `page` (≥ 1, padrão 1) e `pageSize` (1–100, padrão 20) com `Skip/Take`, `COUNT` para o
  total e ordenação por `CreatedAt` desc e `Id` desc (desempate estável).
- **Rationale**: é o que a spec pede (FR-040 a FR-043, incluindo total de itens e de páginas).
- **Alternatives considered**: keyset/cursor (melhor em volumes muito altos, mas não entrega total nem
  salto de página).

### R-18 — Erros padronizados com ProblemDetails

- **Decision**: `AddProblemDetails()` + `IExceptionHandler` global. Corpo malformado
  (`BadHttpRequestException`) → 400 com mensagem genérica em português; exceções inesperadas → 500 sem
  detalhes internos. Erros de `Result` → `TypedResults.Problem` (404/422) ou `ValidationProblem` (400),
  sempre `application/problem+json` e em português. `RouteHandlerOptions.ThrowOnBadRequest = true` em
  todos os ambientes: sem isso, fora de Development as Minimal APIs respondem a JSON malformado e a
  falhas de binding com 400 sem corpo, sem passar pelo tratador global.
- **Rationale**: Princípio V e FR-025 (formato único).
- **Alternatives considered**: corpos de erro customizados por endpoint (inconsistentes).

### R-19 — Um arquivo de endpoints por recurso

- **Decision**: `Endpoints/OrderEndpoints.cs` com o método de extensão `MapOrderEndpoints()` registrando o
  grupo `/api/orders`. Transições e cancelamento são sub-rotas (`/api/orders/{id}/status-transitions`,
  `/api/orders/{id}/cancellation`). Cada handler apenas recebe, delega ao serviço de aplicação e traduz
  o resultado.
- **Rationale**: pedido do responsável pela feature; é o único recurso exposto (cupons e frete não têm
  endpoints). Mantém endpoints finos (Princípio I).
- **Alternatives considered**: um arquivo por endpoint (fragmentação excessiva para 5 rotas).

### R-20 — Identificador inválido na rota retorna 400

- **Decision**: o parâmetro `{id}` é recebido como `string` e convertido com `Guid.TryParse`; formato
  inválido → `ValidationProblem` 400 em português.
- **Rationale**: a spec exige 400 para identificador mal formado (User Story 2, cenário 4). Uma restrição
  de rota `{id:guid}` devolveria 404, e o binding direto para `Guid` devolveria 400 sem corpo
  `ProblemDetails` em português.
- **Alternatives considered**: `{id:guid}` (404, contraria a spec); filtro de endpoint genérico
  (indireção desnecessária para um único parâmetro).

### R-21 — SQLite com WAL para escritas concorrentes

- **Decision**: ao iniciar, a infraestrutura executa `PRAGMA journal_mode=WAL` na conexão SQLite; a
  connection string mantém `Default Timeout=30`.
- **Rationale**: SC-008 (50 criações simultâneas sem perda): o WAL permite leituras durante escritas e o
  timeout faz as escritas aguardarem o lock em vez de falhar. Fica confinado à infraestrutura (Princípio
  III) e é ignorado ao trocar de provider.
- **Alternatives considered**: modo de journal padrão (bloqueia leituras durante escritas).

---

## Decisões adiadas

| Item | Motivo |
|------|--------|
| `Microsoft.AspNetCore.OpenApi` + Scalar | Não aprovado nesta versão; o contrato fica documentado em [contracts/orders-api.md](contracts/orders-api.md). |
| `Npgsql.EntityFrameworkCore.PostgreSQL` | Troca de provider prevista para versão futura; exigirá justificativa própria no plano. |
| Migrations separadas por provider | Será necessária ao adicionar o PostgreSQL; hoje há um único conjunto de migrations em `Infrastructure`. |
