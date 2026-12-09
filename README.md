# Controle de Treinos API

API REST em .NET 10 para mulheres que treinam sozinhas na academia organizarem exercícios, planejarem treinos, registrarem sessões e acompanharem sua evolução por meio das cargas realmente executadas.

Não há front-end: o cliente da API é o Swagger.

- [API publicada no Render](https://controle-treino-api-v4i0.onrender.com)
- [Swagger publicado](https://controle-treino-api-v4i0.onrender.com/swagger)
- [CI/CD - GitHub Actions](https://github.com/malulimaa/Projeto_Final/actions)

## Sumário

- [Visão do produto](#visão-do-produto)
- [Escopo](#escopo)
- [Problema e público](#problema-e-público)
- [Jornada da usuária](#jornada-da-usuária)
- [Funcionalidades](#funcionalidades)
- [MVP Canvas](#mvp-canvas)
- [MVP e situação atual](#mvp-e-situação-atual)
- [Regras de negócio](#regras-de-negócio)
- [Extras](#extras)
- [Tecnologias](#tecnologias)
- [Estrutura do repositório](#estrutura-do-repositório)
- [Diagrama das entidades](#diagrama-das-entidades)
- [Documentação da API](#documentação-da-api)
- [Como executar localmente](#como-executar-localmente)
- [Testes automatizados](#testes-automatizados)
- [Testar pelo Swagger](#testar-pelo-swagger)
- [Publicação e CI/CD](#publicação-e-cicd)
- [Como contribuir](#como-contribuir)

## Visão do produto

Para mulheres que frequentam a academia e precisam de acompanhamento prático para não estagnar nos resultados, a Controle de Treinos API ajuda a manter um registro rápido dos treinos e a visualizar a evolução das cargas.

Diferente de fichas de papel ou de aplicativos genéricos e confusos, ela é focada na agilidade durante o treino: a usuária monta o plano uma vez e, a cada sessão, só informa o que realmente executou.

## Escopo

| Categoria | Descrição |
|---|---|
| **É** | Uma API REST em .NET 10 com autenticação por token, isolamento de dados por usuária e arquitetura em camadas, voltada a mulheres que treinam sozinhas. |
| **Não é** | Uma aplicação com front-end nesta etapa, uma rede social ou um sistema de gestão de academias e personal trainers. |
| **Faz** | Gerencia cadastro e acesso, exercícios, treinos, sessões executadas, maior carga e histórico por período. |
| **Não faz** | Não utiliza cargas planejadas no cálculo da maior carga, não altera registros anteriores quando o plano muda, não contabiliza séries vazias, não permite excluir exercícios vinculados a treinos ou com histórico de execução e não expõe dados de outras usuárias. |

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

A maior carga de cada exercício. Depois dela, vêm o histórico e a evolução por semana e por mês.

**Quais dados ela não quer digitar toda vez?**

Os exercícios e a estrutura do treino (exercícios, ordem, repetições e carga sugerida). Por isso a usuária monta o treino uma vez e, a cada sessão, só informa a carga e as repetições que realmente executou.

A possibilidade de oferecer uma lista inicial de exercícios comuns ao criar a conta ficou fora do MVP.

## Jornada da usuária

1. Descobre o produto e realiza o cadastro (`POST /api/auth/cadastro`).
2. Faz login e recebe o token (`POST /api/auth/login`).
3. Cadastra e consulta seus exercícios (`/api/exercicios`).
4. Monta o treino, escolhendo exercícios, ordem, repetições e carga sugerida (`/api/treinos`).
5. Na academia, inicia uma sessão a partir do treino (`POST /api/sessoes`).
6. Registra as cargas e repetições realmente executadas (`POST /api/sessoes/{id}/series`).
7. Antes do próximo treino, consulta a maior carga de cada exercício (`GET /api/exercicios/{id}/maior-carga`).
8. Acompanha seu histórico de execução por semana ou mês (`GET /api/historico/agrupado`).

## Funcionalidades

| Área | Funcionalidade | Situação |
|---|---|---|
| Usuária | Cadastrar conta | Implementado |
| Usuária | Fazer login com JWT | Implementado |
| Usuária | Editar a própria conta | Não implementado |
| Usuária | Excluir a própria conta | Não implementado |
| Exercícios | Cadastrar, listar, editar e excluir | Implementado |
| Exercícios | Validar nome e grupo muscular | Implementado |
| Exercícios | Bloquear exclusão quando associado a um treino ou com histórico de execução | Implementado |
| Treinos | Cadastrar, listar, editar e excluir treinos com séries | Implementado |
| Treinos | Preservar registros anteriores após alterações no planejamento | Implementado |
| Sessões | Registrar sessões a partir de um treino | Implementado |
| Sessões | Registrar séries gradualmente | Implementado |
| Sessões | Listar e consultar sessões | Implementado |
| Sessões | Ignorar séries não preenchidas | Implementado |
| Sessões | Recusar séries de outro treino | Implementado |
| Sessões | Validar carga e repetições | Implementado |
| Carga | Consultar maior carga executada por exercício | Implementado |
| Histórico | Consultar registros por intervalo de datas | Implementado |
| Histórico | Agrupar registros por semana ou mês | Implementado |

## MVP Canvas

| Categoria | Descrição |
|---|---|
| **Hipótese** | Se oferecermos a usuárias que treinam sozinhas uma API segura para cadastrar exercícios, montar treinos, registrar cargas reais e consultar a maior carga, elas terão uma referência objetiva de evolução. |
| **Métricas de sucesso** | Fluxo principal funcionando, testes automatizados aprovados, API publicada acessível pelo Swagger e isolamento dos dados entre contas. |
| **Riscos** | Vazamento de dados entre usuárias, confusão entre planejamento e execução, falhas no ambiente publicado, exposição de segredos e crescimento excessivo do escopo. |
| **Custos** | Utilização dos recursos gratuitos disponíveis no Render e GitHub. O principal custo é o tempo de engenharia. |

## MVP e situação atual

O MVP reúne as funcionalidades necessárias para resolver o problema de ponta a ponta, desde o cadastro da usuária até a consulta da maior carga registrada em cada exercício.

| Funcionalidade | Issue | Situação | Justificativa |
|---|---|---|---|
| Cadastro e login com token | [#11](https://github.com/malulimaa/Projeto_Final/issues/11) | Implementado | Permite autenticação e isolamento dos dados de cada usuária |
| Cadastro de exercícios | [#12](https://github.com/malulimaa/Projeto_Final/issues/12) | Implementado | Permite organizar os exercícios utilizados nos treinos |
| Treino com séries | [#13](https://github.com/malulimaa/Projeto_Final/issues/13) | Implementado | Define o planejamento que a usuária seguirá durante o treino |
| Registro de sessão | [#14](https://github.com/malulimaa/Projeto_Final/issues/14) | Implementado | Registra as cargas e repetições realmente executadas |
| Consulta da maior carga | [#15](https://github.com/malulimaa/Projeto_Final/issues/15) | Implementado | Permite saber de onde partir no próximo treino |
| Publicação na nuvem | [#16](https://github.com/malulimaa/Projeto_Final/issues/16) | Implementado | Permite demonstrar e utilizar a API pelo Swagger publicado |

### O que já está implementado

- Cadastro e login com JWT; e-mail único e senha com pelo menos 8 caracteres, armazenada como hash.
- CRUD de exercícios autenticado, com dados isolados por usuária.
- Validação do nome do exercício e do grupo muscular.
- Bloqueio da exclusão de exercícios associados a itens de treino ou com histórico de execução.
- CRUD de treinos autenticado, com nome, observações e séries ordenadas.
- Criação de sessões a partir de um treino existente.
- Registro de séries executadas de uma só vez ou gradualmente.
- Listagem e consulta individual das sessões.
- Preservação do histórico após alterações ou exclusão de um treino.
- Consulta da maior carga efetivamente executada por exercício, incluindo a data da sessão.
- Histórico detalhado e agrupado por semana ou mês.
- Isolamento dos dados por usuária autenticada.
- Banco PostgreSQL com migrations aplicadas automaticamente ao iniciar a API.
- Dockerfile e workflow de CI/CD para publicação no Render.

## Regras de negócio

### Autenticação e segurança

- O e-mail deve ser único por conta.
- A senha deve possuir pelo menos 8 caracteres.
- As senhas são armazenadas como hash.
- Todas as rotas exigem autenticação, exceto cadastro e login.
- Token ausente ou inválido retorna HTTP 401.
- Credenciais inválidas retornam HTTP 401, sem indicar se o erro está no e-mail ou na senha.
- Exercícios, treinos e sessões de outra usuária são tratados como inexistentes, retornando HTTP 404.
- Entradas inválidas retornam HTTP 400, apontando o campo em `errors`.

### Exercícios e treinos

- O nome do exercício deve possuir entre 2 e 60 caracteres.
- Grupos musculares aceitos: Peito, Costas, Pernas, Ombros, Braços, Abdômen ou Outro.
- Um exercício associado a um item de treino ou com histórico de execução não pode ser excluído (HTTP 409).
- Mesmo após a exclusão do treino, um exercício com registros de execução permanece protegido contra exclusão, preservando o histórico e a maior carga registrada.
- Cada treino deve possuir pelo menos uma série.
- A ordem das séries deve ser positiva e única dentro do treino.
- As repetições alvo devem estar entre 1 e 100.
- A carga sugerida deve estar entre 0 e 1000 kg.
- Os exercícios utilizados no planejamento devem pertencer à usuária autenticada.
- Alterar ou excluir um treino não modifica os registros anteriormente executados.

### Sessões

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

### Maior carga

- A maior carga considera somente séries efetivamente executadas.
- Cargas sugeridas no planejamento não entram no cálculo.
- Séries não executadas não entram no cálculo.
- Em caso de empate, considera-se o registro mais recente.
- Quando não existe histórico, a API informa que não há registros, sem retornar uma carga fictícia de 0 kg.
- A consulta retorna somente informações da usuária autenticada.
- Exercícios inexistentes ou pertencentes a outra usuária retornam HTTP 404.

## Extras

### Histórico por período (implementado)

Implementado na [issue #18](https://github.com/malulimaa/Projeto_Final/issues/18).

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
- Edição e exclusão da própria conta, previstas no board, mas sem implementação nesta entrega.

## Tecnologias

- .NET 10 e ASP.NET Core Web API (Controllers).
- Arquitetura em camadas: Controller, Service e Repository.
- Entity Framework Core 10 com migrations.
- PostgreSQL (Npgsql) na API.
- SQLite em memória nos testes de integração.
- Autenticação por token JWT.
- Swagger (Swashbuckle) para documentação e demonstração.
- xUnit e WebApplicationFactory para testes automatizados.
- Docker e Render para publicação.
- GitHub Actions para CI/CD.
- Git e GitHub (branches, Conventional Commits, Pull Requests e GitHub Projects).

## Estrutura do repositório

```text
Projeto_Final/
├── ControleTreino.slnx
├── ControleTreinoApi/
│   ├── Controllers/
│   ├── Services/
│   ├── Repositories/
│   ├── Models/
│   ├── Dtos/
│   ├── Exceptions/
│   ├── Data/
│   │   └── AppDbContext.cs
│   ├── Migrations/
│   ├── Dockerfile
│   └── Program.cs
├── ControleTreinoApi.Tests/
├── docs/
│   └── rotas.md
├── .github/
│   └── workflows/
│       └── ci-cd.yml
├── AGENTS.md
└── README.md
```

### Arquitetura

```mermaid
flowchart LR
    A[Swagger / Cliente] --> B[Controller]
    B --> C[Service]
    C --> D[Repository]
    D --> E[Entity Framework Core]
    E --> F[(PostgreSQL)]
```

| Camada | Responsabilidade |
|---|---|
| Controller | Receber requisições HTTP e retornar respostas |
| Service | Aplicar as regras de negócio |
| Repository | Realizar o acesso aos dados |
| Models | Representar as entidades do domínio |
| DTOs | Definir os formatos de entrada e saída da API |
| Data | Configurar o contexto e os relacionamentos do Entity Framework |
| Migrations | Controlar a evolução da estrutura do banco |
| Tests | Validar regras de negócio, integração e comportamento dos endpoints |

## Diagrama das entidades

```mermaid
erDiagram
    USUARIO ||--o{ EXERCICIO : cadastra
    USUARIO ||--o{ TREINO : planeja
    USUARIO ||--o{ SESSAO : registra
    TREINO ||--|{ TREINO_ITEM : possui
    EXERCICIO ||--o{ TREINO_ITEM : compoe
    TREINO o|--o{ SESSAO : origina
    SESSAO ||--o{ REGISTRO_SERIE_EXECUTADA : possui
    EXERCICIO ||--o{ REGISTRO_SERIE_EXECUTADA : referencia
```

### Relacionamentos

| Relacionamento | Cardinalidade | Como funciona |
|---|---|---|
| Usuario → Exercicio | 1:N | Cada usuária cadastra os próprios exercícios |
| Usuario → Treino | 1:N | Cada usuária monta os próprios treinos |
| Usuario → Sessao | 1:N | Cada usuária registra as próprias sessões |
| Treino → TreinoItem | 1:N | Um treino possui uma ou mais séries planejadas |
| Exercicio → TreinoItem | 1:N | Um exercício pode aparecer em várias séries de vários treinos |
| Treino ↔ Exercicio | N:N | Resolvido pela entidade intermediária TreinoItem |
| Treino → Sessao | 0..1:N | Uma sessão nasce de um treino, mas permanece disponível se o treino for excluído |
| Sessao → RegistroSerieExecutada | 1:N | Uma sessão pode possuir zero ou mais séries executadas |
| Exercicio → RegistroSerieExecutada | 1:N | Cada registro aponta para o exercício executado |

### Decisões do modelo

- Plano e execução são separados. `RegistroSerieExecutada` guarda o exercício, a carga e as repetições realmente executadas.
- Excluir um treino remove as séries planejadas, mas preserva as sessões e os registros executados.
- Quando um treino é excluído, `Sessao.TreinoId` passa a ser nulo.
- No modelo do banco, excluir uma sessão remove seus registros associados. Não há rota de exclusão de sessão nesta entrega.
- O banco restringe a exclusão de exercícios associados a itens de treino ou registros executados.
- A API verifica esses vínculos antes da exclusão e retorna HTTP 409 quando o exercício está em uso ou possui histórico de execução.
- A carga utiliza o tipo `double`, permitindo valores decimais, como 42,5 kg.
- Cada `TreinoItem` representa uma série planejada, com ordem, repetições alvo e carga sugerida.
- A entidade `Treino` possui um campo de observações.
- A entidade `RegistroSerieExecutada` representa uma série realmente executada, com carga e repetições realizadas.
- A sessão guarda a identificação do planejamento original para impedir novos registros quando o treino é alterado.
- O banco possui uma restrição de unicidade para impedir números de série duplicados dentro da mesma sessão.

## Documentação da API

A relação completa das rotas implementadas, incluindo métodos HTTP, autenticação, códigos de resposta e regras de negócio, está disponível em [Rotas da API](docs/rotas.md).

- Swagger local: http://localhost:5049/swagger
- Swagger publicado: https://controle-treino-api-v4i0.onrender.com/swagger

### Rotas da API

Todas as rotas exigem token, exceto cadastro e login.

Sem token ou com token inválido, as rotas protegidas retornam HTTP 401.

| Método | Rota | Descrição | Respostas |
|---|---|---|---|
| POST | `/api/auth/cadastro` | Cria uma conta | 201, 400, 409 |
| POST | `/api/auth/login` | Autentica e retorna o token | 200, 400, 401 |
| GET | `/api/auth/eu` | Consulta a usuária autenticada | 200, 401 |
| GET | `/api/exercicios` | Lista os exercícios | 200 |
| GET | `/api/exercicios/{id}` | Consulta um exercício | 200, 404 |
| POST | `/api/exercicios` | Cadastra um exercício | 201, 400 |
| PUT | `/api/exercicios/{id}` | Atualiza um exercício | 200, 400, 404 |
| DELETE | `/api/exercicios/{id}` | Exclui um exercício sem vínculos ou histórico de execução | 204, 404, 409 |
| GET | `/api/exercicios/{id}/maior-carga` | Consulta a maior carga executada | 200, 404 |
| GET | `/api/treinos` | Lista os treinos | 200 |
| GET | `/api/treinos/{id}` | Consulta um treino com suas séries | 200, 404 |
| POST | `/api/treinos` | Cria um treino com séries | 201, 400, 404 |
| PUT | `/api/treinos/{id}` | Atualiza um treino e substitui suas séries | 200, 400, 404 |
| DELETE | `/api/treinos/{id}` | Exclui um treino, preservando as sessões | 204, 404 |
| GET | `/api/sessoes` | Lista as sessões | 200 |
| GET | `/api/sessoes/{id}` | Consulta uma sessão e seus registros | 200, 404 |
| POST | `/api/sessoes` | Cria uma sessão | 201, 400, 404 |
| POST | `/api/sessoes/{id}/series` | Acrescenta séries executadas | 200, 400, 404 |
| GET | `/api/historico` | Consulta registros por intervalo de datas | 200, 400 |
| GET | `/api/historico/agrupado` | Agrupa registros por semana ou mês | 200, 400 |

## Como executar localmente

### Pré-requisitos

- [.NET SDK 10](https://dotnet.microsoft.com/download).
- Git.
- PostgreSQL acessível localmente ou em um container Docker.
- Opcional: ferramenta do Entity Framework Core para gerenciamento de migrations.

```bash
dotnet tool install --global dotnet-ef
```

### 1. Clonar o repositório

```bash
git clone https://github.com/malulimaa/Projeto_Final.git
cd Projeto_Final
```

### 2. Configurar o PostgreSQL

Caso não tenha PostgreSQL instalado, é possível utilizar um container Docker.

```bash
docker run -d --name controle-treino-db -e POSTGRES_PASSWORD=SUA_SENHA -e POSTGRES_DB=controle_treino -p 5432:5432 postgres:17
```

Substitua `SUA_SENHA` por uma senha de sua escolha.

### 3. Configurar os segredos

Nenhum segredo deve ser armazenado no repositório. No ambiente local, utilize `user-secrets`.

```bash
cd ControleTreinoApi
```

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=controle_treino;Username=postgres;Password=SUA_SENHA"
```

```bash
dotnet user-secrets set "Jwt:Key" "SUBSTITUA_POR_UMA_CHAVE_ALEATORIA_DE_32_CARACTERES_OU_MAIS"
```

O projeto já possui `UserSecretsId`, portanto não é necessário executar `dotnet user-secrets init`.

A chave JWT deve possuir pelo menos 32 caracteres.

Opcionalmente, `Jwt:ExpiraEmHoras` define a validade do token, entre 1 e 24 horas, com padrão de 2 horas.

### 4. Restaurar, compilar e testar

Volte para a raiz do repositório:

```bash
cd ..
dotnet restore
dotnet build -c Release
dotnet test -c Release
```

### 5. Executar a API

```bash
dotnet run --project ControleTreinoApi --launch-profile http
```

As migrations pendentes são aplicadas automaticamente ao iniciar a API.

### 6. Acessar o Swagger

Abra:

http://localhost:5049/swagger

A raiz da aplicação também redireciona para o Swagger.

## Testes automatizados

Os testes não dependem do banco publicado, de PostgreSQL ou de `user-secrets`.

Os testes de endpoint utilizam `WebApplicationFactory`, SQLite em memória e uma chave JWT própria do ambiente de testes.

Na raiz do repositório, execute:

```bash
dotnet test -c Release
```

### Testes por categoria

```bash
dotnet test -c Release --filter "Category=Unit"
```

Para executar os testes que não estão classificados como unitários:

```bash
dotnet test -c Release --filter "Category!=Unit"
```

- Testes unitários: regras dos serviços de exercícios, treinos, sessões, maior carga e histórico, utilizando repositórios fake, além das validações de entrada.
- Testes de integração: endpoints de autenticação, exercícios, treinos, sessões, maior carga e histórico, incluindo persistência, isolamento por usuária, validações e códigos de resposta.

### Testes de exercícios

Os testes automatizados de exercícios contemplam:

- Cadastro, listagem, consulta, atualização e exclusão de exercícios.
- Validação de nome e grupo muscular.
- Isolamento dos dados por usuária.
- Bloqueio da exclusão de exercícios vinculados a treinos.
- Bloqueio da exclusão de exercícios com histórico de execução.
- Preservação das sessões e da maior carga após a exclusão de um treino.
- Autenticação e códigos de resposta HTTP.

O teste de preservação do histórico utiliza os endpoints da API para cadastrar um exercício, criar um treino, registrar uma sessão e excluir o planejamento.

Ao tentar excluir o exercício que possui registros de execução, a API retorna HTTP 409. O teste também confirma que o exercício, a sessão, as repetições realizadas e a maior carga permanecem disponíveis para consulta.

Para executar os testes de exercícios:

```bash
dotnet test -c Release --filter "FullyQualifiedName~Exercicios"
```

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

Os identificadores utilizados nos exemplos devem ser substituídos pelos IDs retornados pela API.

### Autenticação

#### Cadastro

```http
POST /api/auth/cadastro
```

```json
{
  "nome": "Camila",
  "email": "camila@example.com",
  "senha": "SenhaTeste123"
}
```

Retorna HTTP 201.

Caso o e-mail já esteja cadastrado, retorna HTTP 409.

#### Login

```http
POST /api/auth/login
```

```json
{
  "email": "camila@example.com",
  "senha": "SenhaTeste123"
}
```

Retorna HTTP 200 com o token de autenticação.

Credenciais inválidas retornam HTTP 401.

#### Autorizar

1. Copie o token retornado pelo login.
2. Clique em **Authorize**, no topo do Swagger.
3. Cole o token e confirme.
4. Execute a rota abaixo para conferir a autenticação.

```http
GET /api/auth/eu
```

### Exercícios (`/api/exercicios`)

Para cadastrar um exercício:

```http
POST /api/exercicios
```

```json
{
  "nome": "Supino reto",
  "descricao": "Exercício para musculatura peitoral",
  "grupoMuscular": "Peito"
}
```

1. `POST /api/exercicios` cria o exercício e responde HTTP 201 com o header `Location`.
2. Nome inválido ou grupo muscular não permitido retorna HTTP 400, apontando o campo em `errors`.
3. `GET /api/exercicios` lista somente os exercícios da usuária autenticada.
4. `GET`, `PUT` e `DELETE` em `/api/exercicios/{id}` retornam HTTP 200, 200 e 204, respectivamente, quando a operação é válida.
5. Exercício inexistente ou pertencente a outra usuária retorna HTTP 404.
6. Exercício associado a um treino ou com histórico de execução não pode ser excluído e retorna HTTP 409, preservando os registros anteriores.

#### Exclusão de exercício com histórico

Mesmo que o treino associado tenha sido excluído, um exercício com registros de execução não pode ser removido.

```http
DELETE /api/exercicios/1
```

Exemplo de resposta HTTP 409:

```json
{
  "title": "Este exercício está vinculado a um ou mais treinos ou possui histórico de execução. Não é possível excluí-lo enquanto estiver em uso.",
  "status": 409
}
```

A sessão e a maior carga registrada continuam disponíveis para consulta.

### Treinos (`/api/treinos`)

Todas as rotas de treinos exigem autenticação.

Para criar um treino, envie ao menos uma série:

```http
POST /api/treinos
```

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

1. `POST /api/treinos` cria o treino e retorna HTTP 201 com o header `Location`.
2. Anote os IDs das séries retornados na resposta, pois serão utilizados no registro das sessões.
3. Treino sem séries, ordem menor que 1 ou duplicada, carga sugerida fora de 0 a 1000 kg ou repetições fora de 1 a 100 retorna HTTP 400.
4. `GET /api/treinos` lista os treinos da usuária.
5. `GET /api/treinos/{id}` detalha um treino com suas séries em ordem.
6. `PUT /api/treinos/{id}` atualiza o treino e substitui a lista de séries, sem alterar sessões já registradas.
7. Treino inexistente ou pertencente a outra usuária, ou série que referencia exercício de outra usuária, retorna HTTP 404.
8. `DELETE /api/treinos/{id}` retorna HTTP 204. Sessões e registros feitos a partir do treino são mantidos.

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

Exercícios que possuem registros de execução permanecem protegidos contra exclusão, mesmo quando o treino original não existe mais.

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

#### Consultar a maior carga

```http
GET /api/exercicios/1/maior-carga
```

A consulta considera somente os registros efetivamente executados pela usuária autenticada.

Por exemplo, se a usuária registrou cargas de 40 kg, 45 kg e 42,5 kg para um exercício, a API retorna 45 kg e a data em que essa carga foi executada.

As cargas sugeridas no planejamento não são consideradas.

Em caso de empate, considera-se o registro mais recente.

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
- O agrupamento aceita maiúsculas e a forma `mês`.
- As datas são consideradas no horário de Brasília (UTC-3).
- A data final `9999-12-31` não é aceita, pois ultrapassa o limite utilizado no cálculo do intervalo da consulta.
- Somente os registros da usuária autenticada são retornados.

#### Códigos de resposta

| Código | Descrição |
|---|---|
| 200 | Consulta realizada com sucesso |
| 400 | Datas ausentes, inválidas, invertidas, fora do limite permitido ou agrupamento inválido |
| 401 | Token ausente ou inválido |

## Publicação e CI/CD

A API está publicada no Render, utilizando PostgreSQL como banco de dados.

### Ambiente publicado

- API: https://controle-treino-api-v4i0.onrender.com
- Swagger: https://controle-treino-api-v4i0.onrender.com/swagger
- [Workflow de CI/CD](https://github.com/malulimaa/Projeto_Final/blob/main/.github/workflows/ci-cd.yml)
- [Execuções do GitHub Actions](https://github.com/malulimaa/Projeto_Final/actions)

### Integração contínua (CI)

O GitHub Actions é responsável pela validação automatizada do projeto.

O workflow contempla:

- Restauração das dependências.
- Compilação da solução.
- Execução dos testes unitários.
- Execução dos testes automatizados com cobertura.
- Disponibilização dos resultados como artefatos.

### Entrega contínua (CD)

Após alterações na branch `main` e aprovação do CI, o workflow prepara o pacote da API e aciona o Deploy Hook do Render, quando configurado.

O endereço do Deploy Hook é armazenado no secret `RENDER_DEPLOY_HOOK_URL`.

### Configuração do Render

A API utiliza o container definido em `ControleTreinoApi/Dockerfile`, na porta 8080.

As configurações sensíveis são fornecidas por variáveis de ambiente:

| Variável | Finalidade |
|---|---|
| `ConnectionStrings__DefaultConnection` | Conexão com o banco PostgreSQL |
| `Jwt__Key` | Chave utilizada na autenticação JWT |

O HTTPS é gerenciado pela plataforma.

As migrations do PostgreSQL são aplicadas automaticamente ao iniciar a API.

Nenhuma credencial real deve ser adicionada ao código ou ao README.

## Como contribuir

As regras completas do projeto estão disponíveis no arquivo [AGENTS.md](AGENTS.md).

- Criar uma branch por funcionalidade.
- Não realizar commits diretamente na `main`.
- Utilizar commits no padrão Conventional Commits.
- Abrir um Pull Request por funcionalidade, vinculado à issue correspondente.
- Utilizar `Closes #numero` na descrição do Pull Request.
- Respeitar a separação entre Controller, Service e Repository.
- Incluir testes automatizados para regras de negócio e endpoints.
- Criar migrations com nomes descritivos quando houver alterações nos modelos.
- Manter os dados isolados por usuária.
- Não armazenar segredos no repositório.
- Solicitar revisão de outra integrante antes do merge.

Antes de abrir um Pull Request, execute:

```bash
dotnet restore
dotnet build -c Release
dotnet test -c Release
```

### Padrão de commits

| Prefixo | Finalidade |
|---|---|
| `feat:` | Nova funcionalidade |
| `fix:` | Correção de comportamento |
| `test:` | Inclusão ou alteração de testes |
| `docs:` | Alteração de documentação |
| `refactor:` | Refatoração de código |
| `chore:` | Configuração e manutenção do projeto |