# Feature Specification: API de Gestão de Pedidos

**Feature Branch**: `001-order-management-api`

**Created**: 2026-12-01

**Status**: Draft

**Input**: User description: "Uma Minimal API que armazene os dados de um pedido. O cliente fará um pedido via Aplicação Web e nossa Minimal API será responsável por receber os dados desse pedido e armazenar no banco de dados. Comportamento esperado: retornar os detalhes completos de um pedido (itens, valores totais, status atual e histórico de alterações); registrar um novo pedido (identificador do cliente, itens com SKU, quantidade e preço unitário, endereço de entrega e método de pagamento); listar pedidos com paginação e filtros por cliente, status, intervalo de datas e canal de venda; permitir transições válidas de estado (Criado → Pagamento Aprovado → Em Separação → Enviado → Entregue); permitir o cancelamento de pedidos elegíveis (antes do envio), exigindo motivo e disparando estorno financeiro e liberação de estoque; rejeitar requisições com campos obrigatórios ausentes, quantidades zeradas/negativas ou formatos inválidos, com mensagens claras (HTTP 400 ou 422). Fora de escopo: cadastro e login de usuário, idempotência na criação de pedidos, cálculo de totais, integrações e eventos."

## Clarifications

### Session 2026-12-01

- Q: Com "cálculo de totais" fora de escopo, de onde vêm os valores do pedido? → A: A API MUST
  calcular e validar automaticamente o subtotal dos itens, a aplicação de cupons de desconto, o valor
  do frete e o valor final do pedido. O cálculo de totais deixa de estar fora de escopo.
- Q: Como "disparar" estorno financeiro e liberação de estoque no cancelamento, se integrações e
  eventos estão fora de escopo? → A: Desconsiderar. Estorno financeiro e liberação de estoque estão
  fora de escopo por enquanto; o cancelamento apenas muda o status e registra o motivo.
- Q: Quem define o preço unitário de cada item: a Aplicação Web ou a API, a partir de uma tabela de
  preços por SKU? → A: A Aplicação Web envia o preço e a API o aceita como verdadeiro; não há tabela de
  preços na API.
- Q: Cupons de desconto e tabela de frete são mantidos só por configuração/carga inicial ou a API
  oferece endpoints de gestão? → A: Somente por configuração/carga inicial; a API não tem endpoints
  para gerenciar cupons nem frete nesta versão.
- Q: O histórico de status deve registrar quem fez cada mudança, já que não há login na API? → A: Sim.
  Toda transição e todo cancelamento exigem um campo "responsável" (texto, até 100 caracteres), gravado
  no histórico; na criação, o responsável é o canal de venda. Quando a ação é feita pelo próprio
  cliente, o responsável pode ser o CPF dele, com dígitos verificadores validados.
- Q: Em qual fuso horário as datas devem ser consideradas (filtros, datas exibidas, validade de
  cupons)? → A: Datas são registradas e devolvidas com indicação de fuso; filtros por data e validade
  de cupons usam o horário de Brasília (America/Sao_Paulo).

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Registrar um novo pedido com totais calculados (Priority: P1)

O cliente finaliza a compra na Aplicação Web, que envia à API os dados do pedido: identificador do
cliente, canal de venda, lista de itens (SKU, quantidade, preço unitário), endereço de entrega e
método de pagamento. A API valida os dados, calcula o subtotal de cada item, o subtotal do pedido, o
frete e o valor final, armazena o pedido com status inicial **Criado**, registra a primeira entrada do
histórico e devolve o identificador do pedido com todos os valores calculados.

**Why this priority**: sem o registro do pedido nenhuma outra capacidade existe. É o núcleo do
produto e, sozinho, já entrega valor: os pedidos feitos na Aplicação Web passam a ficar guardados com
valores confiáveis, calculados pela própria API.

**Independent Test**: enviar um pedido válido sem cupom e verificar que a resposta traz identificador,
status **Criado**, subtotais por item, subtotal do pedido, frete e valor final corretos ao centavo;
enviar pedidos inválidos e verificar a rejeição.

**Acceptance Scenarios**:

1. **Given** um pedido válido com 2 unidades do SKU A a R$ 10,00 e 1 unidade do SKU B a R$ 25,50,
   entregue em uma UF com frete configurado de R$ 15,00, **When** a Aplicação Web o envia, **Then** a
   API armazena o pedido e responde com subtotal do item A = R$ 20,00, subtotal do item B = R$ 25,50,
   subtotal do pedido = R$ 45,50, desconto = R$ 0,00, frete = R$ 15,00 e valor final = R$ 60,50, além
   do identificador gerado, status **Criado**, data/hora de criação e o local de consulta do pedido.
2. **Given** um pedido cujo subtotal atinge o valor mínimo para frete grátis, **When** é enviado,
   **Then** o frete calculado é R$ 0,00 e o valor final é igual ao subtotal menos o desconto.
3. **Given** a Aplicação Web informa o valor final que exibiu ao cliente e esse valor é igual ao
   calculado pela API, **When** o pedido é enviado, **Then** o pedido é criado normalmente.
4. **Given** a Aplicação Web informa um valor final diferente do calculado pela API, **When** o pedido
   é enviado, **Then** a API recusa com HTTP 422, informa em português o valor esperado e o detalhamento
   (subtotal, desconto, frete, valor final), e nada é armazenado.
5. **Given** um pedido sem o identificador do cliente, **When** é enviado, **Then** a API rejeita com
   HTTP 400 e mensagem em português indicando o campo ausente, e nada é armazenado.
6. **Given** um pedido com um item de quantidade 0 ou negativa, **When** é enviado, **Then** a API
   rejeita com HTTP 400 indicando qual item e qual campo está inválido.
7. **Given** um pedido com lista de itens vazia, **When** é enviado, **Then** a API rejeita com HTTP
   400 informando que o pedido precisa ter ao menos um item.
8. **Given** um pedido com CEP, UF, método de pagamento ou canal de venda em formato/valor inválido,
   **When** é enviado, **Then** a API rejeita com HTTP 400 listando todos os campos inválidos de uma vez.

---

### User Story 2 - Consultar os detalhes de um pedido (Priority: P1)

Um consumidor da API (a Aplicação Web ou a equipe de atendimento/operação) informa o identificador de
um pedido e recebe seus detalhes completos: dados do cliente, canal de venda, itens, composição dos
valores (subtotal, desconto, cupom aplicado, frete, valor final), endereço de entrega, método de
pagamento, status atual e histórico de alterações em ordem cronológica.

**Why this priority**: é a forma de confirmar o que foi registrado e acompanhar o pedido. Junto com a
história 1 forma o MVP mínimo (gravar e ler).

**Independent Test**: criar um pedido e consultá-lo pelo identificador, comparando todos os campos e
valores; consultar um identificador inexistente e verificar a resposta de não encontrado.

**Acceptance Scenarios**:

1. **Given** um pedido existente, **When** é consultado pelo identificador, **Then** a API retorna
   todos os dados do pedido, os itens com subtotal por item, subtotal do pedido, desconto, cupom
   aplicado (se houver), frete, valor final, status atual e histórico completo ordenado da entrada mais
   antiga para a mais recente.
2. **Given** um pedido criado com um cupom que depois foi desativado ou alterado, **When** o pedido é
   consultado, **Then** os valores exibidos são os mesmos calculados na criação.
3. **Given** um identificador que não corresponde a nenhum pedido, **When** é consultado, **Then** a
   API responde HTTP 404 com mensagem em português.
4. **Given** um identificador em formato inválido, **When** é consultado, **Then** a API responde HTTP
   400 com mensagem em português.

---

### User Story 3 - Aplicar cupom de desconto ao pedido (Priority: P2)

Ao registrar o pedido, a Aplicação Web pode informar o código de um cupom de desconto. A API verifica
se o cupom é válido para aquele pedido, calcula o desconto sobre o subtotal dos itens e o reflete no
valor final. Cupons inválidos impedem a criação do pedido, com mensagem clara do motivo.

**Why this priority**: aumenta conversão e é parte do cálculo de valores pedido pelo negócio, mas um
pedido sem cupom já é viável (história 1).

**Independent Test**: com cupons pré-configurados (percentual, valor fixo, expirado, inativo, com
valor mínimo), criar pedidos com cada um e verificar o desconto aplicado ou o motivo da recusa.

**Acceptance Scenarios**:

1. **Given** um cupom ativo e vigente de 10% e um pedido com subtotal de R$ 45,50, **When** o pedido é
   enviado com esse cupom, **Then** o desconto é R$ 4,55 e o valor final é R$ 40,95 mais o frete.
2. **Given** um cupom ativo e vigente de valor fixo R$ 20,00 e um pedido com subtotal de R$ 15,00,
   **When** o pedido é enviado com esse cupom, **Then** o desconto é limitado a R$ 15,00 (o subtotal
   dos itens não fica negativo) e o frete continua sendo cobrado.
3. **Given** um código de cupom que não existe, está inativo, fora do período de validade ou cujo
   valor mínimo de pedido não foi atingido, **When** o pedido é enviado, **Then** a API recusa com HTTP
   422, informa em português o motivo específico, e nada é armazenado.
4. **Given** um código de cupom em formato inválido (ex.: caracteres não permitidos), **When** o pedido
   é enviado, **Then** a API rejeita com HTTP 400.
5. **Given** um código de cupom informado com letras minúsculas ou espaços nas pontas, **When** o
   pedido é enviado, **Then** o cupom é reconhecido normalmente (comparação sem diferenciar maiúsculas
   e ignorando espaços nas pontas).

---

### User Story 4 - Avançar o status do pedido (Priority: P2)

A operação (pagamentos, logística, expedição) registra o avanço do pedido pelo fluxo
**Criado → Pagamento Aprovado → Em Separação → Enviado → Entregue**, informando sempre o responsável
pela mudança. Cada mudança válida atualiza o status atual e adiciona uma entrada ao histórico.
Transições fora dessa sequência são recusadas.

**Why this priority**: dá vida ao ciclo do pedido e alimenta o histórico, mas o produto já tem valor
sem ela (pedidos registrados e consultáveis).

**Independent Test**: criar um pedido, avançá-lo passo a passo até **Entregue** verificando o
histórico a cada passo; tentar pular etapas, voltar etapas e alterar pedido em estado final.

**Acceptance Scenarios**:

1. **Given** um pedido em **Criado**, **When** é solicitada a transição para **Pagamento Aprovado**
   informando o responsável, **Then** o status muda e o histórico ganha uma entrada com status
   anterior, novo status, data/hora e responsável.
2. **Given** um pedido em **Criado**, **When** é solicitada a transição direta para **Enviado**,
   **Then** a API recusa com HTTP 422, informa em português que a transição não é permitida e indica o
   status atual; o pedido não é alterado.
3. **Given** um pedido em **Entregue** ou **Cancelado**, **When** qualquer transição é solicitada,
   **Then** a API recusa com HTTP 422 informando que o pedido está em estado final.
4. **Given** um pedido inexistente, **When** é solicitada uma transição, **Then** a API responde HTTP 404.
5. **Given** um status de destino desconhecido, **When** a transição é solicitada, **Then** a API
   responde HTTP 400.
6. **Given** uma solicitação de transição sem responsável, com responsável vazio ou acima de 100
   caracteres, **When** é enviada, **Then** a API rejeita com HTTP 400 indicando o campo inválido.

---

### User Story 5 - Cancelar um pedido elegível (Priority: P2)

A operação, o atendimento ou o próprio cliente (pela Aplicação Web) cancela um pedido que ainda não
foi enviado, informando obrigatoriamente o motivo e o responsável. Quando quem cancela é o cliente, o
responsável pode ser o CPF dele. O pedido passa a **Cancelado** e o motivo e o responsável ficam
registrados no histórico.

**Why this priority**: o cancelamento é uma operação comum, mas depende da existência de pedidos
(história 1) e das regras de estado (história 4).

**Independent Test**: cancelar pedidos em cada estado elegível e verificar status e motivo no
histórico; tentar cancelar pedidos enviados/entregues/cancelados e sem motivo.

**Acceptance Scenarios**:

1. **Given** um pedido em **Criado**, **Pagamento Aprovado** ou **Em Separação**, **When** é
   solicitado o cancelamento com motivo e responsável, **Then** o status muda para **Cancelado** e o
   histórico registra a transição com o motivo, o responsável e a data/hora.
2. **Given** um pedido em **Enviado** ou **Entregue**, **When** é solicitado o cancelamento, **Then** a
   API recusa com HTTP 422 informando que o pedido não é mais elegível para cancelamento.
3. **Given** uma solicitação de cancelamento sem motivo ou com motivo vazio/só espaços, **When** é
   enviada, **Then** a API rejeita com HTTP 400 indicando que o motivo é obrigatório.
4. **Given** um pedido já **Cancelado**, **When** é solicitado novo cancelamento, **Then** a API recusa
   com HTTP 422 e o histórico não ganha nova entrada.
5. **Given** um cancelamento solicitado pelo cliente com o responsável igual a um CPF válido (com ou
   sem pontuação), **When** é enviado, **Then** o pedido é cancelado e o histórico registra o CPF como
   responsável.
6. **Given** um responsável composto por 11 dígitos (com ou sem pontuação) que não formam um CPF
   válido, **When** o cancelamento é enviado, **Then** a API rejeita com HTTP 400 informando que o CPF
   é inválido.

---

### User Story 6 - Listar pedidos com filtros e paginação (Priority: P3)

A operação ou o atendimento lista pedidos filtrando por cliente, status, intervalo de datas de criação
e canal de venda, navegando pelos resultados em páginas.

**Why this priority**: facilita acompanhamento e atendimento, mas pedidos individuais já podem ser
consultados pelo identificador (história 2).

**Independent Test**: criar um conjunto conhecido de pedidos com clientes, status, datas e canais
variados e verificar que cada filtro, isolado e combinado, devolve exatamente os pedidos esperados, com
metadados de paginação corretos.

**Acceptance Scenarios**:

1. **Given** pedidos existentes, **When** a listagem é solicitada sem filtros, **Then** a API retorna a
   primeira página com o tamanho padrão, ordenada do pedido mais recente para o mais antigo, com o total
   de itens, o total de páginas, a página atual e o tamanho da página.
2. **Given** pedidos de vários clientes, **When** a listagem é filtrada por um cliente, **Then** somente
   os pedidos daquele cliente são retornados.
3. **Given** filtros combinados (ex.: status **Enviado**, canal **Web**, um intervalo de datas),
   **When** a listagem é solicitada, **Then** somente os pedidos que atendem a todos os filtros são
   retornados.
4. **Given** uma página além da última, **When** é solicitada, **Then** a API retorna lista vazia com
   os metadados de paginação corretos (não é erro).
5. **Given** data inicial posterior à data final, número de página menor que 1, tamanho de página fora
   dos limites ou status/canal desconhecido, **When** a listagem é solicitada, **Then** a API rejeita
   com HTTP 400 e mensagem em português.
6. **Given** nenhum pedido atende aos filtros, **When** a listagem é solicitada, **Then** a API retorna
   lista vazia com total 0.

---

### Edge Cases

- Mesmo SKU repetido em mais de um item do mesmo pedido: rejeitado com HTTP 400 indicando o SKU
  duplicado (o cliente deve consolidar a quantidade em um único item).
- Pedido com mais de 100 itens: rejeitado com HTTP 400.
- Preço unitário zero, negativo ou com mais de duas casas decimais: rejeitado com HTTP 400.
- Quantidade não inteira (ex.: 1,5): rejeitada com HTTP 400.
- Desconto percentual que gera fração de centavo (ex.: 10% de R$ 0,05): arredondado para o centavo mais
  próximo, com meio centavo arredondado para cima.
- Cupom de valor fixo maior que o subtotal dos itens: desconto limitado ao subtotal; o frete não é
  descontado.
- Cupom cuja validade termina durante o dia: a validade é avaliada no momento do recebimento do pedido,
  no horário de Brasília.
- Pedido criado às 22h de 31/01 no horário de Brasília (já 01/02 em UTC): aparece no filtro do dia
  31/01, não no de 01/02.
- Mais de um cupom no mesmo pedido: não suportado; a requisição aceita no máximo um código.
- UF sem valor de frete configurado: pedido recusado com HTTP 422 informando que não é possível
  calcular o frete para o destino.
- Valor final informado pela Aplicação Web com mais de duas casas decimais: rejeitado com HTTP 400.
- Corpo da requisição ausente ou malformado: rejeitado com HTTP 400 com mensagem genérica de formato
  inválido, sem expor detalhes internos.
- Campos de texto preenchidos apenas com espaços são tratados como ausentes.
- Duas solicitações concorrentes de mudança de status para o mesmo pedido (ex.: cancelar e enviar ao
  mesmo tempo): apenas uma é aplicada; a outra é recusada com base no estado resultante, sem deixar o
  pedido ou o histórico inconsistentes.
- Requisição repetida de criação do mesmo pedido gera um novo pedido (idempotência fora de escopo).
- Filtro de intervalo de datas com apenas uma das pontas informada: aplicado como "a partir de" ou
  "até" a data informada.
- Transição para o mesmo status em que o pedido já está: recusada com HTTP 422.
- Responsável que parece CPF (11 dígitos, com ou sem a pontuação 000.000.000-00) mas tem dígitos
  verificadores inválidos ou todos os dígitos iguais (ex.: 111.111.111-11): rejeitado com HTTP 400.

## Requirements *(mandatory)*

### Functional Requirements

**Registro de pedido**

- **FR-001**: O sistema MUST permitir registrar um pedido contendo: identificador do cliente, canal de
  venda, lista de itens (SKU, quantidade, preço unitário), endereço de entrega, método de pagamento e,
  opcionalmente, um código de cupom de desconto e o valor final exibido ao cliente.
- **FR-002**: O sistema MUST atribuir a cada pedido registrado um identificador único gerado pelo
  próprio sistema, a data/hora de criação e o status inicial **Criado**.
- **FR-002a**: Todas as datas/horas (criação, última atualização, entradas do histórico) MUST ser
  registradas e devolvidas com indicação explícita de fuso horário.
- **FR-003**: O sistema MUST registrar no histórico do pedido a entrada de criação (status **Criado** e
  data/hora).
- **FR-004**: O sistema MUST armazenar o pedido de forma persistente, de modo que ele continue
  disponível para consulta após reinícios do sistema.
- **FR-005**: O sistema MUST responder à criação bem-sucedida com o identificador do pedido, seus dados,
  a composição completa dos valores e a referência para consultá-lo.

**Cálculo de valores**

- **FR-006**: O sistema MUST calcular o subtotal de cada item como quantidade × preço unitário.
- **FR-007**: O sistema MUST calcular o subtotal do pedido como a soma dos subtotais dos itens.
- **FR-008**: O sistema MUST calcular o frete a partir do valor configurado para a UF de entrega; quando
  o subtotal do pedido após o desconto for maior ou igual ao valor mínimo configurado para frete grátis,
  o frete MUST ser R$ 0,00.
- **FR-009**: O sistema MUST recusar com HTTP 422 o pedido cuja UF de entrega não tenha valor de frete
  configurado.
- **FR-010**: O sistema MUST calcular o valor final como subtotal do pedido − desconto + frete.
- **FR-011**: Todos os valores monetários MUST ser expressos em reais com duas casas decimais; frações
  de centavo MUST ser arredondadas para o centavo mais próximo, com meio centavo arredondado para cima.
- **FR-012**: Quando a Aplicação Web informar o valor final exibido ao cliente, o sistema MUST
  compará-lo ao valor final calculado e, se forem diferentes, recusar o pedido com HTTP 422 informando o
  detalhamento calculado (subtotal, desconto, frete, valor final).
- **FR-013**: Os valores calculados (subtotais, desconto, frete, valor final) e os dados do cupom
  aplicado MUST ser armazenados no pedido no momento da criação e não MUST mudar se a configuração de
  cupons ou de frete for alterada depois.

**Cupons de desconto**

- **FR-014**: O sistema MUST aceitar no máximo um cupom por pedido.
- **FR-015**: O sistema MUST reconhecer o código do cupom sem diferenciar maiúsculas de minúsculas e
  ignorando espaços nas pontas.
- **FR-016**: O sistema MUST aplicar o cupom somente se ele existir, estiver ativo, estiver dentro do
  período de validade no momento do recebimento do pedido (avaliado no horário de Brasília) e se o
  subtotal do pedido atingir o valor mínimo exigido pelo cupom (quando houver).
- **FR-017**: O sistema MUST recusar com HTTP 422 o pedido com cupom inexistente, inativo, fora da
  validade ou com valor mínimo não atingido, informando em português o motivo específico.
- **FR-018**: O sistema MUST suportar cupons percentuais (desconto = percentual × subtotal do pedido) e
  de valor fixo (desconto = valor do cupom).
- **FR-019**: O desconto MUST incidir apenas sobre o subtotal dos itens, nunca sobre o frete, e MUST ser
  limitado ao subtotal do pedido (o subtotal após desconto nunca fica negativo).

**Validação de entrada**

- **FR-020**: O sistema MUST rejeitar com HTTP 400 requisições com campos obrigatórios ausentes, vazios
  ou compostos apenas de espaços.
- **FR-021**: O sistema MUST rejeitar com HTTP 400 itens com quantidade zero, negativa ou não inteira.
- **FR-022**: O sistema MUST rejeitar com HTTP 400 itens com preço unitário menor ou igual a zero ou com
  mais de duas casas decimais, e valor final informado negativo ou com mais de duas casas decimais.
- **FR-023**: O sistema MUST rejeitar com HTTP 400 pedidos sem itens, com mais de 100 itens ou com SKU
  repetido.
- **FR-024**: O sistema MUST rejeitar com HTTP 400 valores em formato inválido, incluindo: CEP que não
  tenha 8 dígitos, UF que não seja uma das 27 unidades federativas, método de pagamento ou canal de
  venda fora dos valores aceitos, SKU ou código de cupom fora do formato aceito e textos acima do
  tamanho máximo.
- **FR-025**: As respostas de erro de validação MUST seguir um formato padronizado e único para toda a
  API, com mensagens em português e a lista de todos os campos inválidos encontrados na requisição (não
  apenas o primeiro).
- **FR-026**: Nenhum dado MUST ser armazenado ou alterado quando a requisição for rejeitada.

**Consulta de pedido**

- **FR-027**: O sistema MUST retornar, para um identificador existente, os detalhes completos do
  pedido: identificador, cliente, canal de venda, itens (SKU, quantidade, preço unitário e subtotal),
  subtotal do pedido, cupom aplicado (código e tipo/valor do desconto), desconto, frete, valor final,
  endereço de entrega, método de pagamento, status atual, datas de criação e de última atualização e
  histórico de alterações.
- **FR-028**: O sistema MUST responder HTTP 404 com mensagem em português quando o pedido não existir.

**Transições de status**

- **FR-029**: O sistema MUST reconhecer os status: **Criado**, **Pagamento Aprovado**, **Em Separação**,
  **Enviado**, **Entregue** e **Cancelado**.
- **FR-030**: O sistema MUST permitir apenas as transições de avanço: Criado → Pagamento Aprovado;
  Pagamento Aprovado → Em Separação; Em Separação → Enviado; Enviado → Entregue.
- **FR-031**: O sistema MUST recusar com HTTP 422 qualquer outra transição (pular etapas, retroceder,
  repetir o status atual ou alterar pedido em estado final), informando em português o status atual e o
  motivo da recusa.
- **FR-032**: **Entregue** e **Cancelado** MUST ser estados finais.
- **FR-033**: Toda mudança de status MUST gerar uma entrada no histórico contendo status anterior, novo
  status, data/hora, responsável e, quando aplicável, motivo ou observação informada.
- **FR-033a**: Toda solicitação de transição de status e de cancelamento MUST informar o responsável
  (texto não vazio, até 100 caracteres); ausência ou formato inválido resulta em HTTP 400. Na entrada de
  criação do histórico, o responsável MUST ser o canal de venda do pedido.
- **FR-033b**: Quando o responsável for composto por 11 dígitos (com ou sem a pontuação
  000.000.000-00), o sistema MUST tratá-lo como CPF, validar os dígitos verificadores, recusar CPFs com
  todos os dígitos iguais e armazená-lo apenas com os dígitos; CPF inválido resulta em HTTP 400.
- **FR-033c**: Nas respostas da API, o CPF registrado como responsável MUST ser exibido mascarado,
  mostrando apenas os dígitos centrais (formato ***.456.789-**).
- **FR-034**: O histórico MUST ser somente de acréscimo: entradas existentes não podem ser alteradas nem
  removidas.
- **FR-035**: Mudanças de status concorrentes no mesmo pedido MUST ser tratadas de modo que apenas uma
  seja aplicada e o pedido permaneça consistente com seu histórico.

**Cancelamento**

- **FR-036**: O sistema MUST permitir cancelar pedidos nos status **Criado**, **Pagamento Aprovado** ou
  **Em Separação**.
- **FR-037**: O cancelamento MUST exigir um motivo não vazio, com até 500 caracteres; ausência de motivo
  resulta em HTTP 400.
- **FR-038**: O sistema MUST recusar com HTTP 422 o cancelamento de pedidos em **Enviado**,
  **Entregue** ou **Cancelado**.
- **FR-039**: Ao cancelar, o sistema MUST registrar no histórico a transição para **Cancelado** com o
  motivo informado.

**Listagem**

- **FR-040**: O sistema MUST permitir listar pedidos com paginação, com página padrão 1, tamanho de
  página padrão 20 e tamanho máximo 100.
- **FR-041**: O sistema MUST permitir filtrar a listagem por identificador do cliente, status, canal de
  venda e intervalo de datas de criação (data inicial e/ou final, inclusivas), isoladamente ou
  combinados. As datas do filtro MUST ser interpretadas como dias inteiros no horário de Brasília
  (America/Sao_Paulo): da 00:00:00 da data inicial até 23:59:59 da data final.
- **FR-042**: A listagem MUST ser ordenada por data de criação, do mais recente para o mais antigo.
- **FR-043**: Cada página MUST informar a página atual, o tamanho da página, o total de pedidos que
  atendem aos filtros e o total de páginas.
- **FR-044**: Cada item da listagem MUST trazer um resumo do pedido: identificador, cliente, canal de
  venda, status atual, valor final, quantidade de itens (número de linhas distintas de item, não a soma
  das unidades) e data de criação.
- **FR-045**: O sistema MUST rejeitar com HTTP 400 parâmetros de listagem inválidos (página < 1, tamanho
  fora de 1–100, data inicial posterior à final, status ou canal desconhecido, datas em formato
  inválido).

### Key Entities *(include if feature involves data)*

- **Pedido**: compra feita por um cliente. Atributos: identificador único, identificador do cliente,
  canal de venda, método de pagamento, endereço de entrega, status atual, subtotal, desconto, frete,
  valor final, cupom aplicado (cópia do código, tipo e valor no momento da criação), datas de criação e
  de última atualização. Possui um ou mais itens e um histórico.
- **Item do Pedido**: produto comprado dentro de um pedido. Atributos: SKU, quantidade (inteiro
  positivo), preço unitário (duas casas decimais), subtotal calculado. Pertence a um único pedido; o SKU
  é único dentro do pedido.
- **Endereço de Entrega**: destino do pedido. Atributos: logradouro, número, complemento (opcional),
  bairro, cidade, UF, CEP. Faz parte do pedido (não é cadastro reutilizável).
- **Histórico de Status**: registro imutável de cada mudança de status. Atributos: status anterior
  (vazio na criação), novo status, data/hora, responsável (canal de venda na criação; operador, sistema
  ou CPF do cliente nas demais entradas), motivo/observação (obrigatório no cancelamento).
- **Cupom de Desconto**: regra de desconto pré-configurada. Atributos: código único, tipo (percentual
  ou valor fixo), valor do desconto, ativo/inativo, início e fim da validade, valor mínimo de pedido
  (opcional).
- **Configuração de Frete**: valor de frete por UF de destino e valor mínimo de subtotal (após desconto)
  para frete grátis.
- **Status do Pedido**: conjunto fechado — Criado, Pagamento Aprovado, Em Separação, Enviado, Entregue,
  Cancelado — com as transições permitidas definidas em FR-030 e FR-036.
- **Método de Pagamento**: conjunto fechado — Cartão de Crédito, Cartão de Débito, Pix, Boleto.
- **Canal de Venda**: conjunto fechado — Web, Aplicativo, Loja Física, Marketplace, Televendas.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 100% dos pedidos válidos enviados pela Aplicação Web são armazenados e podem ser
  consultados imediatamente após a confirmação de criação, com dados idênticos aos enviados.
- **SC-002**: 100% dos pedidos têm subtotal, desconto, frete e valor final corretos ao centavo em todos
  os cenários de teste de aceitação (com e sem cupom, com e sem frete grátis, com arredondamento).
- **SC-003**: 0 pedidos são criados com valor final diferente do exibido ao cliente quando a Aplicação
  Web informa esse valor.
- **SC-004**: 100% das requisições com campos obrigatórios ausentes, quantidades zeradas/negativas,
  formatos inválidos ou cupons inválidos são rejeitadas sem gravar dados, e a mensagem de erro permite
  ao consumidor identificar o campo e o problema sem consultar a equipe técnica.
- **SC-005**: 0 pedidos chegam a um status por meio de transição não permitida; todo pedido tem um
  histórico que reconstrói fielmente a sequência de status desde a criação.
- **SC-006**: 100% dos pedidos cancelados têm motivo registrado no histórico, e 100% das entradas do
  histórico identificam o responsável pela mudança.
- **SC-007**: 95% das consultas de pedido e das listagens são respondidas em menos de 1 segundo com uma
  base de até 100.000 pedidos.
- **SC-008**: A criação de pedidos suporta ao menos 50 pedidos simultâneos sem perda nem duplicação de
  dados.
- **SC-009**: Os filtros da listagem retornam exatamente o conjunto esperado (sem omissões ou intrusos)
  em 100% dos cenários de teste de aceitação.

## Assumptions

- **Autenticação e autorização** estão fora de escopo: a API será exposta apenas a consumidores
  confiáveis (Aplicação Web e ferramentas internas de operação), e qualquer controle de acesso fica a
  cargo de uma camada externa. Não há distinção de permissões entre quem cria, transiciona ou cancela.
  O responsável informado nas transições é declarado por quem chama a API e não é verificado; a API
  não confere se o CPF informado pertence ao cliente do pedido.
- **CPF (LGPD)**: o CPF aparece apenas como responsável no histórico, é guardado só com os dígitos e é
  exibido mascarado nas respostas; o identificador do cliente do pedido continua sendo uma referência
  genérica e não precisa ser CPF.
- **Cliente**: o identificador do cliente é fornecido pela Aplicação Web e tratado como referência
  opaca (texto não vazio, até 64 caracteres); a API não valida se o cliente existe.
- **Canal de venda** não foi listado entre os dados de criação, mas é necessário para o filtro de
  listagem; por isso é um campo obrigatório na criação, com valores fixos listados nas entidades.
- **Preço unitário** é informado pela Aplicação Web e aceito como verdade; a API não mantém tabela de
  preços, não consulta catálogo (integrações fora de escopo) nem valida se o SKU existe. O risco de
  preço adulterado é aceito porque somente consumidores confiáveis acessam a API.
- **Cupons pré-configurados**: os cupons são cadastrados pela equipe por configuração ou carga inicial;
  criar, editar e desativar cupons pela API está fora de escopo nesta versão. Não há controle de limite
  de uso por cupom ou por cliente.
- **Frete por tabela**: o frete é calculado por uma tabela simples de valor por UF com limite de frete
  grátis, mantida apenas por configuração ou carga inicial (sem endpoints de gestão). Não considera peso, dimensões, prazo ou transportadora (cotação com
  transportadoras é integração e está fora de escopo).
- **Valor final informado é opcional**: se a Aplicação Web não o enviar, o pedido é criado com os
  valores calculados pela API, sem comparação.
- **Moeda única**: todos os valores estão em Real (BRL), com duas casas decimais.
- **Fuso horário**: a operação e os clientes estão no Brasil; o horário de Brasília (America/Sao_Paulo)
  é a referência para "dia" em filtros e validade de cupons.
- **Endereço brasileiro**: CEP com 8 dígitos e UF entre as 27 unidades federativas; não há validação de
  existência do CEP.
- **SKU**: texto de 1 a 50 caracteres, com letras, dígitos e hífen. **Código de cupom**: 3 a 30
  caracteres, com letras, dígitos e hífen.
- **Status de pagamento e logística** são informados à API por quem opera o pedido; a API não consulta
  gateways de pagamento nem transportadoras.
- **Códigos de erro**: falhas de validação de entrada usam HTTP 400 (conforme a constituição do
  projeto); requisições bem formadas que violam regra de negócio (transição não permitida, cancelamento
  de pedido não elegível, cupom inválido, frete indisponível para a UF, divergência de valor final) usam
  HTTP 422; recurso inexistente usa HTTP 404.
- **Validação de entrada × regra de negócio**: *validação de entrada* é tudo que se verifica só olhando
  a requisição: presença, formato, tamanho, faixa, valores de enum e coerência entre campos da própria
  requisição (ex.: SKU duplicado, data inicial ≤ data final). Essas falhas sempre retornam HTTP 400,
  conforme o Princípio V da constituição. *Regra de negócio* é o que depende do estado do sistema ou de
  dados cadastrados: cupom inexistente, inativo, vencido ou abaixo do mínimo; UF sem frete configurado;
  valor final informado diferente do calculado; transição ou cancelamento não permitidos. Essas
  retornam HTTP 422.
- **Itens imutáveis**: após a criação, itens, valores, endereço e método de pagamento não podem ser
  alterados nesta versão; apenas o status muda.
- **Retenção**: pedidos não são excluídos nesta versão; pedidos cancelados permanecem consultáveis.
- **Fora de escopo**: cadastro e login de usuário, idempotência na criação de pedidos, estorno
  financeiro e liberação de estoque no cancelamento, gestão de cupons e da tabela de frete pela API,
  cotação de frete com
  transportadoras, integrações com sistemas externos e publicação de eventos.
