# Rotas da API

Este documento apresenta as rotas planejadas para a API de Controle de Treinos, atualizadas conforme a implementação final do projeto.

Cada rota informa o método HTTP, o caminho, a descrição, a necessidade de autenticação e os códigos de resposta esperados.

Status: ✅ implementada

## Autenticação

| Método | Rota | Descrição | Token | Respostas | Status |
|---|---|---|---|---|---|
| POST | `/api/auth/cadastro` | Cria a conta de uma nova usuária (nome, e-mail e senha com no mínimo 8 caracteres) | Não | 201 conta criada · 400 dados inválidos · 409 e-mail já cadastrado | ✅ |
| POST | `/api/auth/login` | Autentica a usuária e devolve o token JWT | Não | 200 token gerado · 400 dados inválidos · 401 e-mail ou senha inválidos | ✅ |
| GET | `/api/auth/eu` | Devolve o Id da usuária autenticada | Sim | 200 Id da usuária · 401 token ausente ou inválido | ✅ |

## Exercícios

| Método | Rota | Descrição | Token | Respostas | Status |
|---|---|---|---|---|---|
| GET | `/api/exercicios` | Lista os exercícios da usuária autenticada | Sim | 200 lista (pode ser vazia) · 401 token ausente ou inválido | ✅ |
| GET | `/api/exercicios/{id}` | Busca um exercício da usuária pelo Id | Sim | 200 exercício · 401 token ausente ou inválido · 404 não existe ou pertence a outra usuária | ✅ |
| POST | `/api/exercicios` | Cadastra um exercício com nome, descrição e grupo muscular | Sim | 201 criado, com header `Location` · 400 dados inválidos · 401 token ausente ou inválido | ✅ |
| PUT | `/api/exercicios/{id}` | Altera um exercício da usuária | Sim | 200 alterado · 400 dados inválidos · 401 token ausente ou inválido · 404 não existe ou pertence a outra usuária | ✅ |
| DELETE | `/api/exercicios/{id}` | Exclui um exercício sem vínculos com treinos e sem histórico de execução | Sim | 204 excluído · 401 token ausente ou inválido · 404 não existe ou pertence a outra usuária · 409 exercício vinculado a um treino ou com histórico de execução | ✅ |

Grupos musculares aceitos: Peito, Costas, Pernas, Ombros, Braços, Abdômen ou Outro.

O nome do exercício deve ter entre 2 e 60 caracteres.

Um exercício não pode ser excluído enquanto estiver associado a um treino ou possuir histórico de execução, mesmo que o treino original já tenha sido excluído.

Nesses casos, a API retorna HTTP 409, preservando as sessões e as cargas registradas anteriormente.

## Treinos

| Método | Rota | Descrição | Token | Respostas | Status |
|---|---|---|---|---|---|
| GET | `/api/treinos` | Lista os treinos da usuária autenticada | Sim | 200 lista (pode ser vazia) · 401 token ausente ou inválido | ✅ |
| GET | `/api/treinos/{id}` | Busca um treino da usuária pelo Id, com as séries | Sim | 200 treino · 401 token ausente ou inválido · 404 não existe ou pertence a outra usuária | ✅ |
| POST | `/api/treinos` | Cria um treino com nome, observações e séries | Sim | 201 criado, com header `Location` · 400 dados inválidos · 401 token ausente ou inválido · 404 exercício de alguma série não existe ou pertence a outra usuária | ✅ |
| PUT | `/api/treinos/{id}` | Altera o treino e as séries do plano | Sim | 200 alterado · 400 dados inválidos · 401 token ausente ou inválido · 404 treino ou exercício não existe ou pertence a outra usuária | ✅ |
| DELETE | `/api/treinos/{id}` | Exclui o treino e as séries planejadas, preservando as sessões registradas | Sim | 204 excluído · 401 token ausente ou inválido · 404 não existe ou pertence a outra usuária | ✅ |

Cada série planejada possui exercício, ordem, repetições alvo e carga sugerida.

O HTTP 400 cobre:

- Treino sem nenhuma série.
- Ordem menor que 1.
- Ordem repetida dentro do mesmo treino.
- Carga sugerida fora do intervalo de 0 a 1000 kg.
- Repetições alvo fora do intervalo de 1 a 100.

A carga de 0 kg é válida para exercícios realizados sem peso adicional.

Editar um treino não altera os registros das sessões anteriores.

Ao excluir um treino, as sessões e séries executadas são preservadas. O campo `treinoId` das sessões vinculadas passa a ser `null`.

## Sessões

| Método | Rota | Descrição | Token | Respostas | Status |
|---|---|---|---|---|---|
| POST | `/api/sessoes` | Inicia uma sessão a partir de um treino da usuária, com ou sem séries executadas | Sim | 201 criada, com header `Location` · 400 dados inválidos ou série que não pertence ao treino · 401 token ausente ou inválido · 404 treino não existe ou pertence a outra usuária | ✅ |
| GET | `/api/sessoes` | Lista as sessões da usuária autenticada, com as séries executadas | Sim | 200 lista (pode ser vazia) · 401 token ausente ou inválido | ✅ |
| GET | `/api/sessoes/{id}` | Busca uma sessão da usuária, com as séries executadas | Sim | 200 sessão · 401 token ausente ou inválido · 404 não existe ou pertence a outra usuária | ✅ |
| POST | `/api/sessoes/{id}/series` | Acrescenta uma ou mais séries executadas a uma sessão existente | Sim | 200 sessão atualizada · 400 dados inválidos, série duplicada, série que não pertence ao treino ou plano alterado · 401 token ausente ou inválido · 404 sessão ou treino vinculado indisponível | ✅ |

O HTTP 400 cobre:

- Série que não pertence ao treino da sessão.
- Carga executada fora do intervalo de 0 a 1000 kg.
- Repetições realizadas fora do intervalo de 1 a 100.
- Série parcialmente preenchida, sem carga ou sem repetições.
- Série duplicada na mesma sessão.
- Tentativa de acrescentar séries após a alteração do plano original.

As séries completamente não preenchidas não são gravadas.

A carga de 0 kg é válida quando informada como parte de uma execução real.

As consultas de sessões retornam somente as séries efetivamente executadas.

O registro guarda a carga e as repetições realmente realizadas, separadamente do planejamento.

Se a carga sugerida de um treino mudar de 40 kg para 50 kg, uma sessão anteriormente registrada com 40 kg continua mostrando a carga realmente executada.

Quando o treino original é alterado, é necessário iniciar uma nova sessão para registrar novas séries desse plano.

Quando o treino original é excluído, o histórico permanece disponível para consulta.

## Maior carga

| Método | Rota | Descrição | Token | Respostas | Status |
|---|---|---|---|---|---|
| GET | `/api/exercicios/{id}/maior-carga` | Devolve a maior carga registrada no exercício e a data em que foi executada | Sim | 200 carga e data ou mensagem de ausência de registros · 401 token ausente ou inválido · 404 exercício não existe ou pertence a outra usuária | ✅ |

Campos da resposta (HTTP 200):

| Campo | Tipo | Descrição |
|---|---|---|
| `exercicioId` | inteiro | Id do exercício |
| `nomeExercicio` | texto | Nome do exercício |
| `possuiRegistro` | booleano | Indica se o exercício possui registros de execução |
| `cargaKg` | número ou `null` | Maior carga registrada. `null` quando não há registros |
| `dataHora` | data e hora ou `null` | Data da sessão em que a maior carga foi executada |
| `mensagem` | texto ou `null` | Mensagem informativa quando não há registros |

Regras:

- A maior carga considera somente as séries efetivamente executadas.
- As cargas sugeridas no planejamento não entram no cálculo.
- Séries não preenchidas ficam de fora.
- Quando não há histórico, `possuiRegistro` retorna `false`, `cargaKg` e `dataHora` retornam `null` e `mensagem` informa a ausência de registros.
- A ausência de histórico não é representada por 0 kg.
- Uma carga de 0 kg realmente executada é considerada um registro válido.
- Em caso de empate entre cargas, é considerada a data mais recente.
- Apenas os registros da usuária autenticada são considerados.

Exemplo: registros de 40 kg na terça-feira, 45 kg na quinta-feira e 42,5 kg no sábado retornam 45 kg, com a data de quinta-feira.

## Histórico por período (extra implementado)

Funcionalidade complementar ao MVP, implementada na issue #18.

| Método | Rota | Descrição | Token | Respostas | Status |
|---|---|---|---|---|---|
| GET | `/api/historico?inicio=&fim=` | Lista os registros de execução da usuária dentro do intervalo informado | Sim | 200 lista de registros (pode ser vazia) · 400 datas inválidas ou intervalo incorreto · 401 token ausente ou inválido | ✅ |
| GET | `/api/historico/agrupado?inicio=&fim=&agrupamento=` | Agrupa os registros por semana ou mês, informando a quantidade de sessões e a maior carga registrada em cada período | Sim | 200 histórico agrupado · 400 datas inválidas, intervalo incorreto ou agrupamento inválido · 401 token ausente ou inválido | ✅ |

### Parâmetros

| Parâmetro | Descrição |
|---|---|
| `inicio` | Data inicial do intervalo, no formato `yyyy-MM-dd` |
| `fim` | Data final do intervalo, no formato `yyyy-MM-dd` |
| `agrupamento` | Obrigatório na rota agrupada. Aceita `semana` ou `mes` (`mês` também é aceito) |

### Regras do histórico

- As datas inicial e final são inclusivas.
- O intervalo considera o horário de Brasília (UTC-3).
- A data inicial não pode ser posterior à data final.
- Datas fora dos limites suportados retornam HTTP 400.
- A semana começa na segunda-feira e termina no domingo.
- O mês começa no primeiro dia e termina no último dia.
- Os períodos são limitados ao intervalo solicitado.
- Os registros e períodos são apresentados do mais recente para o mais antigo.
- A quantidade de sessões considera sessões distintas com registros de execução.
- A maior carga corresponde ao maior valor executado no período, acompanhado do nome do exercício e da data da execução.
- Em caso de empate entre cargas, é considerado o registro mais recente.
- Períodos sem registros apresentam quantidade de sessões igual a zero e maior carga igual a `null`.
- Séries não preenchidas e cargas apenas planejadas não são consideradas.
- Apenas os registros da usuária autenticada são retornados.

### Exemplos de consulta

Histórico detalhado:

```http
GET /api/historico?inicio=2026-12-01&fim=2026-12-31
```

Histórico agrupado por semana:

```http
GET /api/historico/agrupado?inicio=2026-12-01&fim=2026-12-31&agrupamento=semana
```

Histórico agrupado por mês:

```http
GET /api/historico/agrupado?inicio=2026-12-01&fim=2026-12-31&agrupamento=mes
```

## Validação das rotas

As rotas implementadas possuem documentação no Swagger e testes automatizados que verificam os principais fluxos, regras de negócio, códigos de resposta e isolamento dos dados entre usuárias.

A documentação interativa está disponível em:

[Swagger da API publicada](https://controle-treino-api-v4i0.onrender.com/swagger)

Para instruções de execução local, exemplos de requisições, arquitetura, regras de negócio e testes automatizados, consulte o [README do projeto](../README.md).