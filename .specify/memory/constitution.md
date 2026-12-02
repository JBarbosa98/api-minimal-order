<!--
Sync Impact Report
- Version change: (template, sem versão) → 1.0.0
- Princípios definidos (primeira ratificação):
  - [PRINCIPLE_1_NAME] → I. Endpoints Finos, Acesso a Dados Somente via Serviços de Aplicação
  - [PRINCIPLE_2_NAME] → II. Regra de Negócio Fora da Camada HTTP
  - [PRINCIPLE_3_NAME] → III. Persistência com EF Core e Provider Trocável
  - [PRINCIPLE_4_NAME] → IV. Testes Obrigatórios (NÃO NEGOCIÁVEL)
  - [PRINCIPLE_5_NAME] → V. Erros de Validação Retornam 400 com ProblemDetails
  - Adicionado: VI. Dependências Somente com Justificativa Escrita
- Seções adicionadas:
  - Stack e Convenções de Código (antes [SECTION_2_NAME])
  - Fluxo de Desenvolvimento e Commits (antes [SECTION_3_NAME])
  - Governance preenchida (precedência da constituição sobre o plano)
- Seções removidas: nenhuma
- Templates dependentes: leem a constituição em tempo de execução; não alterados por este comando.
- TODOs: nenhum.
-->

# API Minimal Order Constitution

## Core Principles

### I. Endpoints Finos, Acesso a Dados Somente via Serviços de Aplicação

- Endpoints (Minimal APIs) MUST NOT acessar o banco de dados diretamente: é proibido injetar
  ou usar `DbContext`, `DbSet<T>`, repositórios ou conexões de banco em um endpoint.
- Todo acesso a dados a partir de um endpoint MUST passar por um serviço de aplicação.
- A responsabilidade do endpoint se limita a: receber a requisição, delegar ao serviço de
  aplicação e traduzir o resultado em resposta HTTP.

**Rationale**: mantém a camada HTTP substituível e testável, e concentra o acesso a dados
em um único ponto controlado.

### II. Regra de Negócio Fora da Camada HTTP

- Regra de negócio MUST NOT residir em endpoints, handlers HTTP, filtros de endpoint ou
  middlewares.
- Regras de negócio MUST viver no domínio ou em serviços de aplicação, sem dependência de
  tipos de ASP.NET Core (`HttpContext`, `IResult`, `TypedResults` etc.).
- Qualquer decisão condicional baseada em regra do negócio encontrada na camada HTTP é uma
  violação e MUST ser movida antes do merge.

**Rationale**: regras isoladas do transporte podem ser testadas unitariamente e reutilizadas
sem acoplamento ao HTTP.

### III. Persistência com EF Core e Provider Trocável

- A persistência MUST usar Entity Framework Core.
- O provider de banco MUST ser trocável apenas por configuração e registro de dependências:
  código de aplicação e domínio MUST NOT referenciar pacotes ou APIs específicas de provider.
- SQL bruto (`FromSqlRaw`, `ExecuteSqlRaw`, strings SQL, micro-ORMs) MUST NOT aparecer em
  endpoints, serviços de aplicação ou domínio. Se for inevitável, MUST ficar confinado à camada
  de infraestrutura de persistência, com justificativa escrita no plano.

**Rationale**: evita lock-in de banco e SQL espalhado, que dificulta manutenção e migração.

### IV. Testes Obrigatórios (NÃO NEGOCIÁVEL)

- Toda regra de negócio MUST ter teste unitário escrito com xUnit.
- Todo endpoint MUST ter ao menos um teste de integração cobrindo o caminho feliz,
  exercitando a pipeline HTTP real (ex.: `WebApplicationFactory`).
- Uma entrega sem esses testes MUST NOT ser considerada concluída.

**Rationale**: testes unitários garantem a correção das regras; testes de integração garantem
que a composição (rotas, DI, persistência, serialização) funciona de ponta a ponta.

### V. Erros de Validação Retornam 400 com ProblemDetails

- Toda falha de validação de entrada MUST retornar HTTP 400 com corpo `ProblemDetails`
  (`application/problem+json`), preferencialmente `ValidationProblemDetails` com os erros por
  campo.
- Não há exceções: nenhum endpoint MAY retornar erro de validação em outro status ou formato.
- As mensagens de erro no `ProblemDetails` MUST estar em português.

**Rationale**: contrato de erro uniforme e previsível para todos os clientes da API.

### VI. Dependências Somente com Justificativa Escrita

- Nenhuma dependência nova (pacote NuGet, ferramenta, serviço externo) MAY ser adicionada sem
  justificativa escrita no plano da feature (`plan.md`).
- A justificativa MUST informar o problema resolvido e por que a plataforma .NET ou as
  dependências existentes não bastam.

**Rationale**: cada dependência é custo permanente de manutenção, segurança e atualização.

## Stack e Convenções de Código

- Plataforma: .NET 10, linguagem C#, endpoints com ASP.NET Core Minimal APIs.
- Persistência: EF Core (ver Princípio III). Testes: xUnit (ver Princípio IV).
- Nomes de classes, arquivos, namespaces, métodos e demais identificadores de código MUST
  estar em inglês.
- Mensagens de erro expostas ao cliente (incluindo `ProblemDetails`) MUST estar em português.

## Fluxo de Desenvolvimento e Commits

- Commits MUST seguir o formato `tipo(escopo): descrição`, onde `tipo` é um de `feat`, `fix`,
  `refactor`, `test`, `docs`, `chore`, `build`, `ci` ou `perf`.
- Todo commit MUST conter o identificador do requisito atendido (ex.: `FR-001`) ao final da
  descrição. Exemplo: `feat(orders): cria endpoint de criação de pedido FR-001`.
- Revisões de código MUST verificar conformidade com todos os princípios desta constituição
  antes do merge.

## Governance

- Esta constituição prevalece sobre especificações, planos, tarefas e demais práticas.
- Se um plano (`plan.md`) ou lista de tarefas contradisser algum princípio, quem muda é o
  plano: a contradição MUST ser corrigida no plano, nunca tratada como exceção ao princípio.
- Emendas MUST ser feitas por meio de `/speckit-constitution`, com Sync Impact Report e
  atualização de versão e data.
- Versionamento semântico: MAJOR para remoção ou redefinição incompatível de princípios;
  MINOR para princípio ou seção nova ou orientação materialmente ampliada; PATCH para
  esclarecimentos e ajustes de redação.
- Revisão de conformidade: toda fase de plano (`/speckit-plan`) e toda revisão de código MUST
  checar os princípios; violações bloqueiam o avanço até serem resolvidas.

**Version**: 1.0.0 | **Ratified**: 2026-11-30 | **Last Amended**: 2026-11-30
