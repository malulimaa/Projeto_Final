# Controle de Treinos API

API REST em .NET 10 em desenvolvimento para mulheres que treinam sozinhas na academia registrarem cargas e repetições e consultarem a própria evolução. Não há front-end: o cliente da API é o Swagger. Atualmente, o código oferece autenticação e gerenciamento de exercícios; treinos, sessões e consultas de evolução ainda estão planejados.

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
Os exercícios e a estrutura do treino (exercícios, ordem, repetições e carga sugerida). Por isso a usuária monta o treino uma vez e, a cada sessão, só informa a carga e as repetições que realmente executou. A API também pode oferecer uma lista inicial de exercícios comuns ao criar a conta.

<!-- REVISAR: respostas 2 e 4 foram deduzidas das personas e do enunciado; confirmar com o grupo. -->

## MVP planejado

O MVP completo é o menor conjunto de funcionalidades que resolve o problema de ponta a ponta, do cadastro até a consulta da maior carga. A tabela diferencia o escopo planejado do que já está disponível no código.

| Funcionalidade | Faz parte do MVP? | Situação no código | Justificativa |
|---|---|---|---|
| Cadastro e login com token | Sim | Implementado | Sem conta e sem autenticação, não há como isolar os dados de cada usuária |
| Cadastro de exercícios | Sim | Implementado | O registro de carga precisa de exercícios para se referir |
| Treino com séries | Sim | Implementado | É o plano que a usuária segue e a base para registrar a sessão |
| Registro de sessão | Sim | Ainda não implementado | Sem registrar o que foi executado, não existe histórico nem maior carga |
| Consulta da maior carga | Sim | Ainda não implementado | É a informação que a usuária mais quer ver e resolve a falta de referência |

### O que já está implementado

- Cadastro e login com JWT; e-mail único e senha com pelo menos 8 caracteres, armazenada como hash.
- CRUD de exercícios autenticado, com dados isolados por usuária.
- Validação do nome do exercício (2 a 60 caracteres) e do grupo muscular.
- Exercício associado a um item de treino não pode ser excluído (resposta 409).
- CRUD de treinos autenticado, com nome, observações e séries ordenadas por exercício, repetições alvo e carga sugerida.
- Validação de pelo menos uma série por treino, ordem única, carga sugerida não negativa e repetições de 1 a 100; exercícios de outra usuária não são aceitos.
- Atualizar um treino substitui suas séries sem alterar sessões existentes; excluir o treino mantém as sessões e os registros associados.

Os modelos e tabelas de sessões também existem, mas ainda não há endpoints para registrar sessões ou consultar cargas.

### Funcionalidades de sessões ainda planejadas

Ainda não há endpoints para registrar a execução dos treinos. Para essa etapa, estão planejadas as seguintes regras:

- A maior carga deve vir somente do que foi registrado, nunca do plano.
- Séries sem carga registrada devem ficar fora do histórico e do cálculo da maior carga.
- Os registros de execução devem aceitar carga maior ou igual a zero e de 1 a 100 repetições.
- Uma sessão só deve aceitar séries pertencentes ao próprio treino.

## Extras

Funcionalidades planejadas para depois do MVP e ainda não disponíveis:

- Histórico por período, agrupado por semana (começando na segunda-feira) ou por mês, com número de sessões e maior carga de cada grupo.
- Evolução da carga ao longo do tempo.
- Volume semanal por grupo muscular.
- Edição e exclusão da própria conta. <!-- REVISAR: o board lista como funcionalidade de usuário; confirmar se fica no MVP ou nos extras. -->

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
   git clone <url-do-repositorio>
   cd <pasta-do-repositorio>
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

Os testes não dependem de banco publicado nem de user-secrets: os testes de endpoint sobem a API em memória com SQLite em memória.

Na raiz do repositório:

```bash
dotnet test -c Release
```

Para rodar só um tipo de teste:

```bash
dotnet test -c Release --filter "Category=Unit"
```

```bash
dotnet test -c Release --filter "Category=Integration"
```

- `Unit`: regras dos serviços de exercícios e treinos, testadas com repositórios fake, e validações de entrada.
- `Integration`: endpoints de autenticação, exercícios e treinos, incluindo isolamento por usuária, validações e códigos de resposta.

## Testar pelo Swagger

### Autenticação

1. `POST /api/auth/cadastro` com nome, e-mail e senha (mínimo de 8 caracteres): deve responder 201. E-mail já cadastrado responde 409.
2. `POST /api/auth/login` com o mesmo e-mail e senha: deve responder 200. Copie o `token` da resposta; credenciais inválidas respondem 401.
3. Clique em **Authorize** (cadeado no topo), cole o token e confirme.
4. `GET /api/auth/eu` retorna o ID da usuária autenticada. Sem token ou com token inválido, as rotas protegidas respondem 401.

### Exercícios (`/api/exercicios`)

1. `POST` com `{"nome": "Supino reto", "grupoMuscular": "Peito"}`: deve responder 201 com o header `Location`.
2. `POST` com `"nome": "S"` ou `"grupoMuscular": "Gluteos"`: deve responder 400, apontando o campo em `errors`. Grupos aceitos: Peito, Costas, Pernas, Ombros, Braços, Abdômen ou Outro.
3. `GET /api/exercicios`: lista só os exercícios da usuária logada.
4. `GET`, `PUT` e `DELETE` em `/api/exercicios/{id}`: devem responder 200, 200 e 204.
5. Isolamento: cadastre uma segunda usuária, faça login com ela, clique em **Authorize** com o novo token e tente acessar o exercício da primeira. Deve responder 404, como se ele não existisse.
6. Associe um exercício a um treino por `POST /api/treinos` e tente excluí-lo: o `DELETE` responde 409. Depois de removê-lo do treino por `PUT`, a exclusão pode ser feita.

### Treinos (`/api/treinos`)

Todas as rotas de treinos exigem autenticação. Para criar um treino, envie ao menos uma série:

```json
{
  "nome": "Treino A",
  "observacoes": "Descanso de 60 segundos",
  "series": [
    { "exercicioId": 1, "ordem": 1, "repeticoesAlvo": 10, "cargaSugeridaKg": 40 },
    { "exercicioId": 2, "ordem": 2, "repeticoesAlvo": 12, "cargaSugeridaKg": 30 }
  ]
}
```

1. `POST /api/treinos` cria o treino e responde 201.
2. Treino sem séries, ordem duplicada, carga negativa ou repetições fora de 1 a 100 respondem 400, apontando o campo.
3. `GET /api/treinos` lista os treinos da usuária; `GET /api/treinos/{id}` detalha um treino. Ambos respondem 200 e apresentam as séries em ordem.
4. `PUT /api/treinos/{id}` atualiza o treino e substitui a lista de séries (200), sem alterar sessões já registradas.
5. Treino ou exercício de outra usuária é tratado como inexistente (404).
6. `DELETE /api/treinos/{id}` responde 204. Sessões e registros feitos a partir do treino são mantidos.

## Diagrama das entidades

> Espaço reservado. O diagrama será adicionado na issue 3.

## Documentação da API

- Swagger local: http://localhost:5049/swagger (perfil `http`).
- Swagger publicado: _link será adicionado após o deploy_
- Tabela de rotas: _será adicionada junto com a documentação do Swagger_
