# Controle de Treinos API

API REST em .NET 10 para mulheres que treinam sozinhas na academia organizarem exercícios, planejarem treinos, registrarem sessões e acompanharem sua evolução por meio das cargas realmente executadas. Não há front-end: o cliente da API é o Swagger.

## Sumário

- [Problema e público](#problema-e-público)
- [MVP planejado](#mvp-planejado)
- [Extras](#extras)
- [Tecnologias](#tecnologias)
- [Como executar localmente](#como-executar-localmente)
- [Testes automatizados](#testes-automatizados)
- [Testar pelo Swagger](#testar-pelo-swagger)
- [Diagrama das entidades](#diagrama-das-entidades)
- [Documentação da API](#documentação-da-api)

## Problema e público

### Em três frases

Mulheres que treinam sozinhas na academia, em geral iniciantes ou intermediárias, não têm um registro organizado das cargas e das repetições, e por isso não sabem de onde partir no próximo treino nem se estão evoluindo. Isso importa porque, sem uma referência objetiva de evolução, a motivação cai e os resultados estagnam. O objetivo do projeto é registrar o que foi realmente executado em cada sessão e permitir consultar a evolução.

### Quem é a usuária

Mulheres que frequentam academia e treinam sem acompanhamento profissional. Trabalhamos com duas personas:

| Persona | Perfil | O que precisa | Principais dores |
|---|---|---|---|
| **Camila**, 24 anos | Iniciante, treina sozinha há 3 meses | Saber qual carga usar, ter um treino fácil de seguir e ver a evolução | Esquece a carga da semana anterior e perde a motivação sem resultado visível |
| **Fernanda**, 31 anos | Intermediária/avançada, treina há 5 anos, 5 vezes por semana | Consultar a maior carga, ver a evolução por semana e por mês e ajustar o treino sem perder o histórico | Dados espalhados e muito tempo digitando as mesmas informações |

Hoje, as duas usam fichas de papel ou aplicativos genéricos e confusos, sem uma visão organizada da evolução.

### Respostas às perguntas do enunciado

**Quem é a usuária? Há quanto tempo treina e o que usa hoje para anotar o treino?**

Camila treina há cerca de 3 meses e Fernanda há 5 anos. Ambas anotam em fichas de papel ou em aplicativos genéricos, e os dados ficam espalhados.

**Em que momento do treino ela sente mais falta de uma informação?**

Na hora de escolher a carga de um exercício, quando ela não lembra o que levantou na semana anterior. Esse é o momento em que ela mais sente falta de uma referência.

**Qual informação ela quer ver primeiro?**

A maior carga de cada exercício. Depois dela, vêm o histórico e a evolução por semana e por mês, que ficam como extras.

**Quais dados ela não quer digitar toda vez?**

Os exercícios e a estrutura do treino (exercícios, ordem, repetições e carga sugerida). Por isso a usuária monta o treino uma vez e, a cada sessão, só informa a carga e as repetições que realmente executou.

A possibilidade de oferecer uma lista inicial de exercícios comuns ao criar a conta ficou fora do MVP.

<!-- REVISAR: respostas 2 e 4 foram deduzidas das personas e do enunciado; confirmar com o grupo. -->

## MVP planejado

O MVP reúne as funcionalidades necessárias para resolver o problema de ponta a ponta, desde o cadastro da usuária até a consulta da maior carga registrada em cada exercício.

| Funcionalidade | Faz parte do MVP? | Situação no código | Justificativa |
|---|---|---|---|
| Cadastro e login com token | Sim | Implementado | Permite autenticação e isolamento dos dados de cada usuária |
| Cadastro de exercícios | Sim | Implementado | Permite organizar os exercícios utilizados nos treinos |
| Treino com séries | Sim | Implementado | Define o planejamento que a usuária seguirá durante o treino |
| Registro de sessão | Sim | Implementado | Registra as cargas e repetições realmente executadas |
| Consulta da maior carga | Sim | Implementado | Permite consultar a maior carga já executada e saber de onde partir no próximo treino |

### O que já está implementado

- Cadastro e login com JWT; e-mail único e senha com pelo menos 8 caracteres, armazenada como hash.
- CRUD de exercícios autenticado, com dados isolados por usuária.
- Validação do nome do exercício (2 a 60 caracteres) e do grupo muscular.
- Exercício associado a um item de treino não pode ser excluído (resposta 409).
- CRUD de treinos autenticado, com nome, observações e séries ordenadas por exercício, repetições alvo e carga sugerida.
- Validação de pelo menos uma série por treino, ordem única e positiva, repetições de 1 a 100 e carga sugerida de 0 a 1000 kg.
- Os exercícios utilizados no planejamento precisam pertencer à usuária autenticada.
- Criação de sessões a partir de um treino existente.
- Registro de séries executadas de uma só vez ou gradualmente.
- Listagem e consulta individual das sessões.
- Preservação do histórico após alterações ou exclusão de um treino.
- Consulta da maior carga efetivamente executada por exercício, incluindo a data da sessão.
- Isolamento dos exercícios, treinos, sessões e registros por usuária autenticada.

### Regras de negócio das sessões

- Uma sessão deve estar associada a um treino da usuária no momento da criação.
- É possível iniciar uma sessão sem séries executadas.
- As séries registradas devem pertencer ao treino da sessão.
- A carga executada deve estar entre 0 e 1000 kg.
- As repetições realizadas devem estar entre 1 e 100.
- Uma carga de 0 kg é válida quando efetivamente executada.
- Séries sem carga e repetições não são persistidas.
- Séries parcialmente preenchidas são recusadas.
- Séries duplicadas não são permitidas.
- Listas e elementos nulos são recusados.
- Caso uma solicitação contenha registros inválidos, nenhum novo registro dessa solicitação é salvo.
- Alterar ou excluir um treino não modifica os registros já executados.
- Caso o planejamento seja alterado, a usuária deve iniciar uma nova sessão para registrar novas séries.
- Sessões antigas sem identificação do planejamento original permanecem disponíveis para consulta, mas não permitem novos registros.
- Após a exclusão de um treino, suas sessões continuam disponíveis para consulta, com `treinoId` nulo.

### Regras de negócio da maior carga

- A maior carga considera somente séries efetivamente executadas.
- Cargas sugeridas no planejamento não entram no cálculo.
- Séries não executadas não entram no cálculo.
- Em caso de empate, considera-se o registro mais recente.
- Quando não existe histórico, a API informa que não há registros, sem retornar uma carga fictícia de 0 kg.
- A consulta retorna somente informações da usuária autenticada.
- Exercícios inexistentes ou pertencentes a outra usuária retornam 404.

## Extras

### Histórico por período (implementado)

Além das funcionalidades do MVP, a API permite consultar o histórico de séries executadas em um intervalo de datas e visualizar os resultados agrupados por semana ou por mês.

- Consulta detalhada dos registros executados.
- Filtro por data inicial e final, ambas inclusivas.
- Agrupamento semanal, de segunda-feira a domingo.
- Agrupamento mensal, do primeiro ao último dia do mês.
- Quantidade de sessões com séries executadas e maior carga registrada em cada período.
- Ordenação dos períodos do mais recente para o mais antigo.
- O primeiro e o último período respeitam os limites das datas solicitadas.
- Séries não executadas não entram no histórico.
- Cargas planejadas não entram no cálculo da maior carga.
- Sessões sem séries executadas não entram na contagem.
- Períodos sem registros retornam zero sessões e maior carga nula.
- Carga de 0 kg é considerada quando efetivamente executada.
- Dados isolados por usuária autenticada.
- Datas consideradas no horário de Brasília (UTC-3), com data e hora dos registros retornadas em UTC.

### Funcionalidades fora do MVP e não implementadas

- Evolução da carga de um exercício ao longo do tempo.
- Volume semanal por grupo muscular.
- Lista inicial de exercícios ao criar a conta.
- Edição e exclusão da própria conta.

<!-- REVISAR: confirmar com o grupo a classificação da edição e exclusão da própria conta. -->

## Tecnologias

- .NET 10 e ASP.NET Core Web API (Controllers)
- Arquitetura em camadas: Controller, Service e Repository
- Entity Framework Core com migrations e SQLite
- Autenticação por token JWT
- Swagger para documentação e demonstração
- xUnit para testes automatizados
- Git e GitHub (branches, Conventional Commits, Pull Requests e GitHub Projects)

## Como executar localmente

### Pré-requisitos

- [.NET SDK 10](https://dotnet.microsoft.com/download)
- Git
- Ferramenta do Entity Framework Core: `dotnet tool install --global dotnet-ef`

### Passo a passo

1. Clone o repositório e entre na pasta:

   ```bash
   git clone https://github.com/malulimaa/Projeto_Final.git
   cd Projeto_Final
   ```

2. Configure os segredos. Nenhum segredo fica no repositório: use o `user-secrets` no ambiente local.

   ```bash
   cd ControleTreinoApi
   dotnet user-secrets set "Jwt:Key" "SUBSTITUA_POR_UMA_CHAVE_ALEATORIA_DE_32_CARACTERES_OU_MAIS"
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Data Source=treinos.db"
   ```

   O projeto já possui `UserSecretsId`, então não é necessário executar `dotnet user-secrets init`. Substitua o valor de exemplo de `Jwt:Key` por uma chave aleatória com pelo menos 32 caracteres.

3. Volte para a raiz do repositório, restaure, compile e rode os testes:

   ```bash
   cd ..
   dotnet restore
   dotnet build -c Release
   dotnet test -c Release
   ```

4. Entre novamente na pasta da API e aplique as migrations:

   ```bash
   cd ControleTreinoApi
   dotnet ef database update
   ```

   O SQLite cria o arquivo `treinos.db` no diretório de execução, neste caso `ControleTreinoApi`.

5. Execute a API pelo perfil HTTP:

   ```bash
   dotnet run --launch-profile http
   ```

6. Abra o Swagger em http://localhost:5049/swagger.

## Testes automatizados

Os testes não dependem de banco publicado nem de user-secrets: os testes de endpoint sobem a API em memória utilizando SQLite em memória.

Na raiz do repositório:

```bash
dotnet test -c Release
```

Para rodar os testes classificados por categoria:

```bash
dotnet test -c Release --filter "Category=Unit"
```

```bash
dotnet test -c Release --filter "Category=Integration"
```

- `Unit`: regras dos serviços de exercícios, treinos, sessões, maior carga e histórico, testadas com repositórios fake, além das validações de entrada.
- Testes de integração: endpoints reais de autenticação, exercícios, treinos, sessões, maior carga e histórico, incluindo isolamento por usuária, persistência, validações e códigos de resposta.

### Testes de sessões

Os testes automatizados de sessões contemplam:

- Criação de sessões com e sem séries executadas.
- Registro gradual das séries.
- Listagem e consulta individual das sessões.
- Validação de cargas e repetições.
- Rejeição de séries duplicadas.
- Rejeição de séries pertencentes a outro treino.
- Séries não preenchidas e parcialmente preenchidas.
- Validação de listas e elementos nulos.
- Preservação do histórico após alteração ou exclusão do treino.
- Bloqueio de novos registros quando o planejamento original é alterado.
- Preservação dos registros anteriores em caso de solicitação inválida.
- Isolamento dos dados por usuária.
- Autenticação e códigos de resposta HTTP.

Para executar os testes de sessões:

```bash
dotnet test -c Release --filter "FullyQualifiedName~Sessoes"
```

### Testes da maior carga

Os testes automatizados da maior carga contemplam:

- Consulta da maior carga efetivamente executada.
- Exclusão das cargas planejadas do cálculo.
- Exclusão de séries não executadas.
- Exercícios sem histórico de execução.
- Retorno da data da maior carga registrada.
- Isolamento dos dados por usuária.
- Exercícios inexistentes ou pertencentes a outra usuária.
- Autenticação e códigos de resposta HTTP.

Para executar os testes específicos da maior carga:

```bash
dotnet test -c Release --filter "FullyQualifiedName~MaiorCarga"
```

### Testes do histórico

A funcionalidade de histórico possui testes unitários e de integração que validam:

- Datas obrigatórias e intervalos inválidos.
- Limites máximos de datas.
- Agrupamentos semanais e mensais.
- Virada de domingo para segunda-feira.
- Virada de mês e anos bissextos.
- Conversão do horário de Brasília para UTC.
- Inclusão das datas inicial e final no intervalo solicitado.
- Contagem de sessões sem duplicidade.
- Consulta da maior carga executada.
- Exclusão de séries não executadas.
- Carga zero como registro válido.
- Períodos sem registros.
- Ordenação dos registros.
- Isolamento dos dados por usuária.
- Autenticação e códigos de resposta HTTP.

Para executar somente os testes do histórico:

```bash
dotnet test -c Release --filter "FullyQualifiedName~Historico"
```

## Testar pelo Swagger

### Autenticação

1. `POST /api/auth/cadastro` com nome, e-mail e senha (mínimo de 8 caracteres): deve responder 201. E-mail já cadastrado responde 409.
2. `POST /api/auth/login` com o mesmo e-mail e senha: deve responder 200. Copie o `token` da resposta; credenciais inválidas respondem 401.
3. Clique em **Authorize** (cadeado no topo), cole o token e confirme.
4. `GET /api/auth/eu` retorna o ID da usuária autenticada. Sem token ou com token inválido, as rotas protegidas respondem 401.

### Exercícios (`/api/exercicios`)

Para cadastrar um exercício:

```json
{
  "nome": "Supino reto",
  "descricao": "Exercício para musculatura peitoral",
  "grupoMuscular": "Peito"
}
```

1. `POST /api/exercicios` cria o exercício e deve responder 201 com o header `Location`.
2. `POST` com `"nome": "S"` ou `"grupoMuscular": "Gluteos"` deve responder 400, apontando o campo em `errors`. Grupos aceitos: Peito, Costas, Pernas, Ombros, Braços, Abdômen ou Outro.
3. `GET /api/exercicios` lista somente os exercícios da usuária logada.
4. `GET`, `PUT` e `DELETE` em `/api/exercicios/{id}` devem responder 200, 200 e 204, respectivamente, quando a operação for válida.
5. Isolamento: cadastre uma segunda usuária, faça login com ela, clique em **Authorize** com o novo token e tente acessar o exercício da primeira. Deve responder 404, como se ele não existisse.
6. Associe um exercício a um treino por `POST /api/treinos` e tente excluí-lo: o `DELETE` responde 409. Depois de removê-lo do treino por `PUT`, a exclusão pode ser feita, desde que não existam outros vínculos que impeçam a operação.

### Treinos (`/api/treinos`)

Todas as rotas de treinos exigem autenticação. Para criar um treino, envie ao menos uma série:

```json
{
  "nome": "Treino A",
  "observacoes": "Descanso de 60 segundos",
  "series": [
    {
      "exercicioId": 1,
      "ordem": 1,
      "repeticoesAlvo": 10,
      "cargaSugeridaKg": 40
    },
    {
      "exercicioId": 2,
      "ordem": 2,
      "repeticoesAlvo": 12,
      "cargaSugeridaKg": 30
    }
  ]
}
```

1. `POST /api/treinos` cria o treino e responde 201 com o header `Location`.
2. Treino sem séries, ordem menor que 1 ou duplicada, carga sugerida abaixo de 0 ou acima de 1000 kg, ou repetições fora de 1 a 100 respondem 400, apontando o campo.
3. `GET /api/treinos` lista os treinos da usuária; `GET /api/treinos/{id}` detalha um treino. Ambos respondem 200 e apresentam as séries em ordem.
4. `PUT /api/treinos/{id}` atualiza o treino e substitui a lista de séries (200), sem alterar sessões já registradas.
5. Treino inexistente ou de outra usuária, ou série que referencia exercício de outra usuária, responde 404.
6. `DELETE /api/treinos/{id}` responde 204. Sessões e registros feitos a partir do treino são mantidos.

### Sessões (`/api/sessoes`)

Todas as rotas de sessões exigem autenticação.

| Método | Rota | Descrição | Sucesso |
|---|---|---|---|
| GET | `/api/sessoes` | Lista as sessões da usuária autenticada | 200 |
| GET | `/api/sessoes/{id}` | Consulta uma sessão e suas séries executadas | 200 |
| POST | `/api/sessoes` | Cria uma sessão a partir de um treino | 201 |
| POST | `/api/sessoes/{id}/series` | Acrescenta séries executadas a uma sessão existente | 200 |

#### Criar uma sessão

```http
POST /api/sessoes
```

```json
{
  "treinoId": 1,
  "series": [
    {
      "treinoItemId": 1,
      "cargaKg": 40,
      "repeticoesRealizadas": 10
    }
  ]
}
```

A sessão é criada com as séries efetivamente executadas.

O identificador `treinoItemId` corresponde ao ID da série do planejamento retornado na consulta do treino.

Os identificadores utilizados nos exemplos devem ser substituídos pelos IDs retornados pela API.

#### Iniciar uma sessão sem registros

```http
POST /api/sessoes
```

```json
{
  "treinoId": 1,
  "series": []
}
```

A usuária pode iniciar uma sessão e registrar as séries gradualmente durante o treino.

#### Acrescentar séries executadas

```http
POST /api/sessoes/1/series
```

```json
[
  {
    "treinoItemId": 2,
    "cargaKg": 45,
    "repeticoesRealizadas": 10
  }
]
```

A API retorna a sessão atualizada, preservando as séries registradas anteriormente.

Séries já registradas não podem ser duplicadas.

Caso algum registro da solicitação seja inválido, nenhum novo registro é salvo e o histórico anterior é preservado.

#### Consultar sessões

```http
GET /api/sessoes
```

```http
GET /api/sessoes/1
```

As consultas retornam somente as sessões da usuária autenticada e as séries efetivamente executadas.

Sessões sem registros também são retornadas.

#### Preservação do histórico

Alterações ou exclusões no planejamento não modificam as cargas e repetições anteriormente registradas.

Caso o treino seja alterado após o início de uma sessão, o registro de novas séries nessa sessão será recusado com HTTP 400. A usuária deverá iniciar uma nova sessão para seguir o planejamento atualizado.

Caso o treino seja excluído, as sessões anteriores permanecem disponíveis para consulta, com `treinoId` nulo.

Não será possível acrescentar novas séries a uma sessão cujo treino foi excluído.

Sessões antigas sem identificação do planejamento original permanecem disponíveis para consulta, mas não permitem novos registros.

#### Códigos de resposta

| Código | Descrição |
|---|---|
| 200 | Consulta realizada ou séries acrescentadas com sucesso |
| 201 | Sessão criada |
| 400 | Dados inválidos, séries duplicadas, séries de outro treino, planejamento alterado ou sem identificação original |
| 401 | Token ausente ou inválido |
| 404 | Sessão ou treino inexistente, de outra usuária ou treino excluído ao tentar acrescentar séries |

### Maior carga por exercício

Todas as consultas exigem autenticação.

| Método | Rota | Descrição |
|---|---|---|
| GET | `/api/exercicios/{id}/maior-carga` | Consulta a maior carga executada em um exercício |

#### Consultar a maior carga

```http
GET /api/exercicios/1/maior-carga
```

A consulta considera somente os registros efetivamente executados pela usuária autenticada.

Por exemplo, se a usuária registrou cargas de 40 kg, 45 kg e 42,5 kg para um exercício, a API retorna 45 kg e a data em que essa carga foi executada.

As cargas sugeridas no planejamento não são consideradas.

#### Exemplo de resposta com histórico

```json
{
  "exercicioId": 1,
  "nomeExercicio": "Supino",
  "possuiRegistro": true,
  "cargaKg": 45,
  "dataHora": "2026-11-26T12:00:00Z",
  "mensagem": null
}
```

#### Exercício sem histórico

Quando não existem registros executados para o exercício, a API retorna HTTP 200, com `possuiRegistro` igual a `false`, `cargaKg` e `dataHora` nulos e uma mensagem informativa.

Isso evita confundir a ausência de registros com uma carga de 0 kg, que é válida quando efetivamente executada.

#### Códigos de resposta

| Código | Descrição |
|---|---|
| 200 | Consulta realizada, com ou sem histórico |
| 401 | Token ausente ou inválido |
| 404 | Exercício inexistente ou pertencente a outra usuária |

### Histórico (`/api/historico`)

Todas as rotas de histórico exigem autenticação.

| Método | Rota | Descrição |
|---|---|---|
| GET | `/api/historico` | Lista os registros executados em um intervalo de datas |
| GET | `/api/historico/agrupado` | Agrupa o histórico por semana ou mês |

#### Consulta detalhada

```http
GET /api/historico?inicio=2026-11-01&fim=2026-11-30
```

Retorna os registros executados pela usuária autenticada, do mais recente para o mais antigo, incluindo exercício, número da série, carga, repetições realizadas e data da sessão.

Exemplo de resposta:

```json
[
  {
    "dataHora": "2026-11-26T12:00:00Z",
    "exercicioId": 1,
    "exercicio": "Supino",
    "numeroSerie": 2,
    "cargaKg": 45,
    "repeticoesRealizadas": 10
  },
  {
    "dataHora": "2026-11-25T12:00:00Z",
    "exercicioId": 1,
    "exercicio": "Supino",
    "numeroSerie": 1,
    "cargaKg": 40,
    "repeticoesRealizadas": 10
  }
]
```

Caso não existam registros no intervalo, retorna uma lista vazia.

#### Histórico semanal

```http
GET /api/historico/agrupado?inicio=2026-11-23&fim=2026-11-29&agrupamento=semana
```

O agrupamento semanal considera a segunda-feira como início da semana e o domingo como último dia.

#### Histórico mensal

```http
GET /api/historico/agrupado?inicio=2026-10-01&fim=2026-11-30&agrupamento=mes
```

O agrupamento mensal considera o primeiro e o último dia de cada mês, incluindo anos bissextos.

Cada período apresenta a quantidade de sessões com séries executadas e a maior carga registrada, incluindo o nome do exercício e a data da sessão.

O primeiro e o último período respeitam os limites das datas solicitadas.

#### Exemplo de resposta agrupada

```json
{
  "agrupamento": "semana",
  "inicio": "2026-11-23",
  "fim": "2026-11-29",
  "periodos": [
    {
      "inicio": "2026-11-23",
      "fim": "2026-11-29",
      "quantidadeSessoes": 2,
      "maiorCarga": {
        "cargaKg": 45,
        "exercicio": "Supino",
        "dataHora": "2026-11-26T12:00:00Z"
      }
    }
  ]
}
```

#### Períodos sem registros

Quando não existem séries executadas em determinado período, a API retorna a quantidade de sessões igual a zero e a maior carga nula.

```json
{
  "agrupamento": "semana",
  "inicio": "2026-11-23",
  "fim": "2026-11-29",
  "periodos": [
    {
      "inicio": "2026-11-23",
      "fim": "2026-11-29",
      "quantidadeSessoes": 0,
      "maiorCarga": null
    }
  ]
}
```

#### Validações

- As datas inicial e final são obrigatórias.
- A data final deve ser igual ou posterior à data inicial.
- As datas devem ser informadas no formato `AAAA-MM-DD`.
- O agrupamento deve ser `semana` ou `mes`.
- As datas são consideradas no horário de Brasília (UTC-3).
- A data final `9999-12-31` não é aceita, pois ultrapassa o limite utilizado no cálculo do intervalo da consulta.
- Somente os registros da usuária autenticada são retornados.

#### Códigos de resposta

| Código | Descrição |
|---|---|
| 200 | Consulta realizada com sucesso |
| 400 | Datas ausentes, inválidas, invertidas, fora do limite permitido ou agrupamento inválido |
| 401 | Token ausente ou inválido |

## Diagrama das entidades

> Espaço reservado. O diagrama será adicionado na issue 3.

## Documentação da API

- Swagger local: http://localhost:5049/swagger (perfil `http`).
- Swagger publicado: _link será adicionado após o deploy_
- Tabela de rotas: _será adicionada junto com a documentação do Swagger_