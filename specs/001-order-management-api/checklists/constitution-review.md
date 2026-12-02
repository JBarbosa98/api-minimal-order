# Revisão de conformidade com a constituição: API de Gestão de Pedidos

**Data**: 2026-12-01 | **Tarefa**: T093 | **Constituição**: v1.0.0

Registro da revisão feita ao final da implementação. Não é um checklist de gate: cada item traz a
evidência verificada no código.

## Princípios

| Princípio | Resultado | Evidência |
|-----------|-----------|-----------|
| I. Endpoints finos, dados só via serviços | Conforme | Nenhuma referência a `DbContext`, `DbSet` ou repositório em `src/OrderManagement.Api`. Cada handler em `Endpoints/OrderEndpoints.cs` só converte o id, chama um serviço de aplicação e traduz o `Result`. |
| II. Regra de negócio fora do HTTP | Conforme | Os únicos condicionais na camada HTTP são a conversão do id da rota (`RouteIdParser`). Cálculo de valores, cupom, frete, transições, cancelamento e CPF estão em `Domain`/`Application`. `LayeringTests` garante que `Domain` e `Application` não referenciam ASP.NET Core. |
| III. EF Core com provider trocável | Conforme | EF Core só em `Infrastructure` (`LayeringTests`). Provider escolhido por `Database:Provider` em `AddInfrastructure()`. Único SQL específico de provider: `PRAGMA journal_mode=WAL` em `SqliteWalInterceptor`, justificado em R-21. |
| IV. Testes obrigatórios | Conforme | 206 testes unitários (xUnit) cobrem as regras de negócio; 54 testes de integração com `WebApplicationFactory` cobrem as 5 rotas, cada uma com caminho feliz; mais 1 teste de desempenho opcional (`Category=Performance`). |
| V. Validação → 400 ProblemDetails em português | Conforme | Validação nativa do .NET 10 com mensagens em português; `ThrowOnBadRequest` em todos os ambientes; `ErrorFormatTests` roda em `Production` e confere `application/problem+json` e títulos em português para 400, 404 e 422. |
| VI. Dependências justificadas | Conforme | Pacotes em uso: `Microsoft.EntityFrameworkCore.Sqlite` (R-01), `Microsoft.EntityFrameworkCore.Design` (R-02), `Microsoft.Extensions.DependencyInjection.Abstractions` (R-22, registrada durante a implementação), `Microsoft.AspNetCore.Mvc.Testing` (R-04), `xunit`, `xunit.runner.visualstudio`, `Microsoft.NET.Test.Sdk` (R-05). O `coverlet.collector` trazido pelo template de testes foi removido por não ter justificativa. |
| Stack e convenções | Conforme | .NET 10, C#, Minimal APIs, EF Core, xUnit. Identificadores em inglês; mensagens ao cliente em português. |

## Achados e correções durante a implementação

| Achado | Correção |
|--------|----------|
| `Application` precisava de `IServiceCollection` para `AddApplication()`. | Adicionado `Microsoft.Extensions.DependencyInjection.Abstractions` com justificativa R-22 no plano e no research, antes de usar o pacote. |
| As ferramentas do EF exigem o pacote Design no projeto de inicialização. | `DesignTimeOrderDbContextFactory` em `Infrastructure`, usada como projeto de inicialização das migrations, para não levar o pacote Design para a `Api`. |
| O template de testes incluía `coverlet.collector`. | Removido dos dois projetos de teste. |

## Observações (sem violação)

- Os testes de integração usam SQL bruto (`SELECT COUNT(*)`) para confirmar que nada foi gravado. Está em
  código de teste, fora do alcance do Princípio III, e só lê dados.
- A `Api` referencia tipos do `Domain` (enums nos contratos e `Responsible` no atributo de validação).
  Isso não fere o Princípio II, porque nenhuma decisão de negócio acontece na camada HTTP.
