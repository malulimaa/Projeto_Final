Ci-Cd: https://github.com/malulimaa/Projeto_Final/blob/main/.github/workflows/ci-cd.yml
API publicada: https://controle-treino-api-v4i0.onrender.com

Controle de Treinos API

API REST em .NET 10 para mulheres que treinam sozinhas na academia registrarem cargas e repetições e consultarem a própria evolução. Não há front-end: o cliente da API é o Swagger.

Na main já estão a autenticação, os exercícios, os treinos e a consulta da maior carga. O registro de sessões está pronto no Pull Request #27 (branch feat/sessoes-treino), ainda em revisão. O histórico por período e os outros extras ainda não foram começados.
Sumário

    Visão do produto
    Escopo: é, não é, faz, não faz
    Problema e público
    Jornada da usuária
    Funcionalidades
    MVP Canvas
    MVP e situação atual
    Regras de negócio
    Extras
    Tecnologias
    Estrutura do repositório
    Diagrama das entidades
    Rotas da API
    Como executar localmente
    Testes automatizados
    Testar pelo Swagger
    Publicação e CI/CD
    Como contribuir

Visão do produto

Para mulheres que frequentam a academia e precisam de acompanhamento prático para não estagnar nos resultados, a Controle de Treinos API ajuda a manter um registro rápido dos treinos e a visualizar a evolução das cargas. Diferente de fichas de papel ou de aplicativos genéricos e confusos, ela é focada na agilidade durante o treino: a usuária monta o plano uma vez e, a cada sessão, só informa o que realmente executou.
Escopo: é, não é, faz, não faz
É	Uma API REST em .NET 10 com autenticação por token, isolamento de dados por usuária e arquitetura em camadas, voltada a mulheres que treinam sozinhas. Separa plano e execução e é demonstrada pelo Swagger, com testes automatizados e documentação no GitHub.
Não é	Uma aplicação com front-end nesta etapa, uma rede social nem um sistema de gestão de academia ou de personal trainers.
Faz	Gerencia contas e acesso, exercícios, treinos (planos) e sessões executadas, consulta a maior carga e valida as entradas (400 apontando o campo, 401 sem token).
Não faz	Não usa a carga planejada no recorde, não altera sessões passadas quando o plano muda, não conta séries vazias, não exclui exercício em uso e não expõe dados de outras usuárias.
Problema e público
Em três frases

Mulheres que treinam sozinhas na academia, em geral iniciantes ou intermediárias, não têm um registro organizado das cargas e das repetições, e por isso não sabem de onde partir no próximo treino nem se estão evoluindo. Isso importa porque, sem uma referência objetiva de evolução, a motivação cai e os resultados estagnam. O objetivo do projeto é registrar o que foi realmente executado em cada sessão e permitir consultar a evolução.
Quem é a usuária

Mulheres que frequentam academia e treinam sem acompanhamento profissional. Trabalhamos com duas personas:
Persona	Perfil	O que precisa	Principais dores
Camila, 24 anos	Iniciante, treina sozinha há 3 meses	Saber qual carga usar, ter um treino fácil de seguir e ver a evolução	Esquece a carga da semana anterior e perde a motivação sem resultado visível
Fernanda, 31 anos	Intermediária/avançada, treina há 5 anos, 5 vezes por semana	Consultar a maior carga, ver a evolução por semana e por mês e ajustar o treino sem perder o histórico	Dados espalhados e muito tempo digitando as mesmas informações

Hoje, as duas usam fichas de papel ou aplicativos genéricos e confusos, sem uma visão organizada da evolução.
Respostas às perguntas do enunciado

Quem é a usuária? Há quanto tempo treina e o que usa hoje para anotar o treino? Camila treina há cerca de 3 meses e Fernanda há 5 anos. Ambas anotam em fichas de papel ou em aplicativos genéricos, e os dados ficam espalhados.

Em que momento do treino ela sente mais falta de uma informação? Na hora de escolher a carga de um exercício, quando ela não lembra o que levantou na semana anterior.

Qual informação ela quer ver primeiro? A maior carga de cada exercício. Depois dela, vêm o histórico e a evolução por semana e por mês, que ficam como extras.

Quais dados ela não quer digitar toda vez? Os exercícios e a estrutura do treino (exercícios, ordem, repetições e carga sugerida). Por isso a usuária monta o treino uma vez e, a cada sessão, só informa a carga e as repetições que realmente executou.
Jornada da usuária

    Descobre o produto e faz o cadastro (POST /api/auth/cadastro).
    Faz login e recebe o token (POST /api/auth/login).
    Cadastra e consulta os exercícios (/api/exercicios).
    Monta o treino, escolhendo os exercícios, a ordem, as repetições e a carga sugerida (/api/treinos).
    Na academia, inicia a sessão a partir do treino (POST /api/sessoes).
    A cada exercício concluído, registra a carga e as repetições de cada série (POST /api/sessoes/{id}/series).
    Finaliza o treino e, antes do próximo, consulta a maior carga de cada exercício (GET /api/exercicios/{id}/maior-carga).

Os passos 5 e 6 dependem do PR #27.
Funcionalidades

Funcionalidades definidas no board e a situação de cada uma:
Área	Funcionalidade	Situação
Usuária	Cadastrar conta	✅ Na main
Usuária	Fazer login (token)	✅ Na main
Usuária	Editar a própria conta	❌ Sem issue nem rota
Usuária	Excluir a própria conta	❌ Sem issue nem rota
Exercícios	Cadastrar, listar, editar e excluir	✅ Na main
Exercícios	Validar o nome (2 a 60 caracteres)	✅ Na main
Exercícios	Bloquear a exclusão se estiver em algum treino	✅ Na main (409)
Treinos	Cadastrar, editar e excluir, sem alterar registros de sessões	✅ Na main
Sessão	Registrar a partir de um treino, com carga e repetições por série	🔄 PR #27
Sessão	Permitir séries vazias	🔄 PR #27 (a série vazia é aceita e não é gravada)
Sessão	Recusar séries de outro treino	🔄 PR #27 (400)
Sessão	Carga maior ou igual a 0 e repetições de 1 a 100	🔄 PR #27
Carga	Consultar a maior carga	✅ Na main
MVP Canvas
Hipótese	Se oferecermos a usuárias que treinam sozinhas uma API segura para cadastrar exercícios, montar treinos, registrar cargas reais e consultar a maior carga, elas terão uma referência objetiva de evolução.
Métricas de sucesso	100% dos cenários do fluxo principal funcionando; 100% dos testes passando localmente, com a API publicada acessível pelo Swagger; zero vazamento de dados entre contas; fluxo concluído em poucos passos.
Riscos	Vazamento de dados entre usuárias; confusão entre plano e execução; falha no ambiente publicado ou exposição de segredos; escopo do MVP crescer demais.
Custos	Baixo ou zero, usando os planos gratuitos (Render e GitHub). O principal custo é o tempo de engenharia.
MVP e situação atual

O MVP é o menor conjunto de funcionalidades que resolve o problema de ponta a ponta, do cadastro até a consulta da maior carga.
Funcionalidade	Issue	Situação	Por que faz parte do MVP
Cadastro e login com token	#11	✅ Na main	Sem conta e sem autenticação, não há como isolar os dados de cada usuária
Cadastro de exercícios	#12	✅ Na main	O registro de carga precisa de exercícios para se referir
Treino com séries	#13	✅ Na main	É o plano que a usuária segue e a base para registrar a sessão
Consulta da maior carga	#15	✅ Na main	É a informação que a usuária mais quer ver
Registro de sessão	#14	🔄 PR #27 aberto (feat/sessoes-treino)	Sem registrar o que foi executado, não existe histórico nem maior carga
Publicação na nuvem	#16	✅ Na main	A demonstração é feita pelo Swagger publicado

Enquanto o PR #27 não for mergeado, a main não tem como gravar registros de execução. Por isso, a consulta da maior carga sempre responde que ainda não há registro.
O que já está na main

    Cadastro e login com JWT. E-mail único, senha com pelo menos 8 caracteres, guardada só como hash.
    CRUD de exercícios, com nome de 2 a 60 caracteres, descrição opcional e grupo muscular.
    CRUD de treinos com séries: cada série tem exercício, ordem, repetições alvo e carga sugerida.
    Consulta da maior carga de um exercício, calculada só sobre o que foi executado.
    Dados isolados por usuária em todas as rotas.
    Banco PostgreSQL, com as migrations aplicadas automaticamente ao iniciar a API.
    Dockerfile e workflow de CI/CD que dispara o deploy no Render.

O que está no PR #27 (sessões)

    Criação de uma sessão a partir de um treino, já com as séries executadas ou vazia.
    Registro das séries aos poucos, durante o treino.
    Listagem e consulta das sessões da usuária.
    Validação de carga e repetições, do vínculo da série com o treino, de séries duplicadas e de listas ou itens nulos.
    Séries não preenchidas (sem carga e sem repetições) não são gravadas.

O PR não cria migration nova: usa as tabelas Sessoes e RegistrosSerieExecutadas, que já existem.
Regras de negócio

    Carga maior ou igual a 0 (zero vale para exercícios sem peso). Repetições de 1 a 100. A carga sugerida do plano vai até 1000 kg.
    A maior carga vem só do que foi registrado. O plano nunca entra na conta: plano de 60 kg com registro de 40 kg dá 40 kg.
    Uma sessão só aceita séries do próprio treino.
    Editar o plano não altera o histórico já registrado. Excluir um treino mantém as sessões e os registros: a sessão só perde a ligação com o treino.
    Agrupamento por semana começa na segunda-feira. Por mês, vai do dia 1 ao último dia (extra, ainda não implementado).
    Série sem carga registrada fica fora da maior carga e do histórico.
    Exercício que está em algum treino não pode ser excluído (409).
    Exercícios, treinos e sessões de outra usuária não aparecem: a resposta é 404, como se não existissem.
    E-mail único por conta (409 no cadastro repetido) e senha com no mínimo 8 caracteres.
    Exercício que nunca foi registrado: a API informa que não há registro e nunca responde 0 kg.

Outras validações: grupo muscular entre Peito, Costas, Pernas, Ombros, Braços, Abdômen ou Outro; ordem das séries única e maior que zero dentro do treino; treino precisa de pelo menos uma série. Entrada inválida responde 400, apontando o campo em errors. Login negado responde 401 sem dizer se o erro foi no e-mail ou na senha.
Extras

Planejados para depois do MVP (issue #18), ainda não começados:

    Histórico por período, agrupado por semana ou por mês, com número de sessões e maior carga de cada grupo.
    Evolução da carga ao longo do tempo.
    Volume semanal por grupo muscular.
    Edição e exclusão da própria conta (listadas no board, ainda sem issue).

Tecnologias

    .NET 10 e ASP.NET Core Web API (Controllers)
    Arquitetura em camadas: Controller, Service e Repository
    Entity Framework Core 10 com migrations
    PostgreSQL (Npgsql) na API; SQLite em memória nos testes
    Autenticação por token JWT
    Swagger (Swashbuckle) para documentação e demonstração
    xUnit e WebApplicationFactory para testes
    Docker e Render para publicação
    GitHub Actions para CI/CD
    Git e GitHub (branches, Conventional Commits, Pull Requests e GitHub Projects)

Estrutura do repositório

ControleTreino.slnx              Solução
ControleTreinoApi/               API
  Controllers/                   Recebem a requisição e devolvem a resposta
  Services/                      Regras de negócio
  Repositories/                  Acesso a dados
  Models/                        Entidades do banco
  Dtos/                          Formatos de entrada e saída
  Data/AppDbContext.cs           Mapeamento do EF Core
  Migrations/                    Migrations (PostgreSQL)
  Dockerfile                     Imagem usada no Render
ControleTreinoApi.Tests/         Testes (xUnit)
.github/workflows/ci-cd.yml      Build, testes e deploy
AGENTS.md                        Regras do projeto

Diagrama das entidades

Diagrama entidade-relacionamento
Relacionamento	Cardinalidade	Como funciona
Usuario → Exercicio	1:N	Cada usuária cadastra os próprios exercícios
Usuario → Treino	1:N	Cada usuária monta os próprios treinos
Usuario → Sessao	1:N	Cada usuária registra as próprias sessões
Treino → TreinoItem	1:N	Um treino tem uma ou mais séries planejadas
Exercicio → TreinoItem	1:N	Um exercício pode aparecer em várias séries de vários treinos
Treino ↔ Exercicio	N:N	Resolvido pela tabela intermediária TreinoItem, que tem dados próprios: ordem, repetições alvo e carga sugerida
Treino → Sessao	0..1:N	Uma sessão nasce de um treino. Se o treino for excluído, a sessão continua, com TreinoId nulo
Sessao → RegistroSerieExecutada	1:N	Uma sessão guarda as séries executadas
Exercicio → RegistroSerieExecutada	1:N	Cada registro aponta o exercício executado
Decisões do modelo

    Plano e execução separados: RegistroSerieExecutada guarda o exercício e os valores reais por conta própria, por isso editar ou excluir o treino não altera o histórico.
    Exclusões: excluir um treino apaga as séries do plano e deixa Sessao.TreinoId nulo. Excluir uma sessão apaga os registros dela. O banco não deixa excluir um exercício que está em algum treino ou que tem registros.
    Carga em double: aceita casas decimais (42,5 kg) e permite ordenar e calcular o máximo no SQLite dos testes.
    Diferenças em relação ao board: o board previa TreinoItem com SeriesPlanejadas. No código, cada TreinoItem é uma série, com Ordem, RepeticoesAlvo e CargaSugeridaKg. Treino ganhou Observacoes, e a "série realizada" do board virou RegistroSerieExecutada, com CargaKg e RepeticoesRealizadas.

Rotas da API

Todas as rotas exigem token, exceto cadastro e login. Sem token ou com token inválido, a resposta é 401. O planejamento completo, com todos os códigos de resposta, está no PR #23 (docs/planejar-rotas, arquivo docs/rotas.md).
Método	Rota	O que faz	Respostas	Situação
POST	/api/auth/cadastro	Cria a conta	201 · 400 · 409 e-mail já cadastrado	✅
POST	/api/auth/login	Devolve o token	200 · 400 · 401	✅
GET	/api/auth/eu	Rota de teste: devolve o Id da usuária logada	200 · 401	✅
GET	/api/exercicios	Lista os exercícios da usuária	200	✅
GET	/api/exercicios/{id}	Busca um exercício	200 · 404	✅
POST	/api/exercicios	Cadastra um exercício	201 · 400	✅
PUT	/api/exercicios/{id}	Altera um exercício	200 · 400 · 404	✅
DELETE	/api/exercicios/{id}	Exclui um exercício	204 · 404 · 409 está em algum treino	✅
GET	/api/exercicios/{id}/maior-carga	Maior carga registrada e a data	200 · 404	✅
GET	/api/treinos	Lista os treinos da usuária	200	✅
GET	/api/treinos/{id}	Busca um treino com as séries	200 · 404	✅
POST	/api/treinos	Cria um treino com séries	201 · 400 · 404 exercício de outra usuária	✅
PUT	/api/treinos/{id}	Altera o treino e substitui as séries	200 · 400 · 404	✅
DELETE	/api/treinos/{id}	Exclui o treino, mantendo as sessões	204 · 404	✅
GET	/api/sessoes	Lista as sessões da usuária	200	🔄 PR #27
GET	/api/sessoes/{id}	Busca uma sessão com as séries registradas	200 · 404	🔄 PR #27
POST	/api/sessoes	Cria uma sessão a partir de um treino	201 · 400 · 404	🔄 PR #27
POST	/api/sessoes/{id}/series	Registra séries numa sessão já iniciada	200 · 400 · 404	🔄 PR #27
GET	/api/historico?inicio=&fim=&agrupamento=	Histórico por semana ou mês	200 · 400	📝 Extra planejado
Como executar localmente
Pré-requisitos

    .NET SDK 10
    Git
    PostgreSQL acessível: instalado na máquina, em um container Docker ou o banco externo do Render
    Opcional: ferramenta do EF Core, para criar migrations (dotnet tool install --global dotnet-ef)

Passo a passo

    Clone o repositório e entre na pasta:

    git clone https://github.com/malulimaa/Projeto_Final.git

    cd Projeto_Final

    Se não tiver um PostgreSQL, uma opção é subir um com Docker (troque a senha):

    docker run -d --name controle-treino-db -e POSTGRES_PASSWORD=SUA_SENHA -e POSTGRES_DB=controle_treino -p 5432:5432 postgres:17

    Configure os segredos. Nenhum segredo fica no repositório: no ambiente local, use o user-secrets (o projeto já tem UserSecretsId).

    cd ControleTreinoApi

    dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=controle_treino;Username=postgres;Password=SUA_SENHA"

    dotnet user-secrets set "Jwt:Key" "SUBSTITUA_POR_UMA_CHAVE_ALEATORIA_DE_32_CARACTERES_OU_MAIS"

    A API não inicia se Jwt:Key tiver menos de 32 caracteres ou se a connection string não estiver configurada. Opcionalmente, Jwt:ExpiraEmHoras define a validade do token (1 a 24, padrão 2).

    Volte para a raiz, restaure, compile e rode os testes:

    cd ..

    dotnet restore

    dotnet build -c Release

    dotnet test -c Release

    Execute a API pelo perfil HTTP. As migrations pendentes são aplicadas automaticamente ao iniciar:

    dotnet run --project ControleTreinoApi --launch-profile http

    Abra http://localhost:5049. A raiz redireciona para o Swagger (http://localhost:5049/swagger).

Testes automatizados

Os testes não dependem do banco publicado, de PostgreSQL nem de user-secrets: os testes de endpoint sobem a API em memória com SQLite em memória e uma chave de token própria.

dotnet test -c Release

Para rodar só um tipo de teste:

dotnet test -c Release --filter "Category=Unit"

dotnet test -c Release --filter "Category=Integration"

    Unit: regras dos services de exercícios, treinos e maior carga, com repositórios fake, e validações dos DTOs.
    Integration: endpoints de autenticação, exercícios, treinos e maior carga, com códigos de resposta, formato dos dados, validações e isolamento por usuária.

O PR #27 acrescenta testes Unit e Integration para as sessões.
Testar pelo Swagger
Autenticação

    POST /api/auth/cadastro com nome, e-mail e senha (mínimo de 8 caracteres): responde 201. E-mail já cadastrado responde 409.
    POST /api/auth/login com o mesmo e-mail e senha: responde 200. Copie o token. Credenciais inválidas respondem 401.
    Clique em Authorize (cadeado no topo), cole o token e confirme.
    GET /api/auth/eu devolve o Id da usuária logada.

Exercícios (/api/exercicios)

    POST com {"nome": "Supino reto", "grupoMuscular": "Peito"}: responde 201 com o header Location.
    POST com "nome": "S" ou "grupoMuscular": "Gluteos": responde 400, apontando o campo em errors.
    GET /api/exercicios lista só os exercícios da usuária logada.
    GET, PUT e DELETE em /api/exercicios/{id} respondem 200, 200 e 204.
    Isolamento: cadastre uma segunda usuária, faça login, clique em Authorize com o novo token e tente acessar o exercício da primeira. Responde 404.
    Coloque um exercício em um treino e tente excluí-lo: responde 409. Depois de tirá-lo do treino com PUT, a exclusão funciona.

Treinos (/api/treinos)

Para criar um treino, envie ao menos uma série:

{
  "nome": "Treino A",
  "observacoes": "Descanso de 60 segundos",
  "series": [
    { "exercicioId": 1, "ordem": 1, "repeticoesAlvo": 10, "cargaSugeridaKg": 40 },
    { "exercicioId": 2, "ordem": 2, "repeticoesAlvo": 12, "cargaSugeridaKg": 30 }
  ]
}

    POST /api/treinos responde 201 com o header Location. Anote os id das séries na resposta: eles são usados nas sessões.
    Treino sem séries, ordem menor que 1 ou repetida, carga sugerida fora de 0 a 1000 kg ou repetições fora de 1 a 100 respondem 400, apontando o campo.
    GET /api/treinos e GET /api/treinos/{id} respondem 200, com as séries em ordem.
    PUT /api/treinos/{id} substitui a lista de séries (200) sem alterar sessões já registradas.
    Treino de outra usuária, ou série com exercício de outra usuária, responde 404.
    DELETE /api/treinos/{id} responde 204. Sessões e registros feitos a partir do treino são mantidos.

Maior carga (/api/exercicios/{id}/maior-carga)

    Para um exercício sem registro, responde 200 com "possuiRegistro": false, cargaKg e dataHora nulos e uma mensagem. Nunca responde 0 kg.
    Com registros, responde 200 com "possuiRegistro": true, a maior carga executada e a data da sessão. Em empate, vale a data mais recente. A carga sugerida do plano não entra na conta.
    Exercício de outra usuária responde 404.

Sessões (/api/sessoes), disponível com o PR #27

    POST /api/sessoes com o treino e, opcionalmente, as séries já executadas. Responde 201:

    {
      "treinoId": 1,
      "series": [
        { "treinoItemId": 1, "cargaKg": 40, "repeticoesRealizadas": 10 }
      ]
    }

    POST /api/sessoes/{id}/series com uma lista de séries registra o restante aos poucos e responde 200 com a sessão atualizada.

    Série de outro treino, já registrada na sessão, com só carga ou só repetições, carga negativa ou repetições fora de 1 a 100 responde 400. Série sem carga e sem repetições é ignorada.

    GET /api/sessoes e GET /api/sessoes/{id} mostram as séries executadas. Sessão de outra usuária responde 404.

    Depois de registrar, GET /api/exercicios/{id}/maior-carga passa a mostrar a carga executada.

Publicação e CI/CD

    CI: em todo push e Pull Request, o GitHub Actions restaura, compila, roda os testes Unit e depois todos os testes com cobertura. O resultado fica disponível como artefato.
    CD: em push na main, depois do CI, o workflow gera o pacote da API e chama o Deploy Hook do Render (secret RENDER_DEPLOY_HOOK_URL, se estiver cadastrado).
    Render: a API roda no container do ControleTreinoApi/Dockerfile, na porta 8080, com banco PostgreSQL. A connection string e a chave do token ficam em variáveis de ambiente: ConnectionStrings__DefaultConnection e Jwt__Key. O HTTPS é feito pela plataforma.
    Swagger publicado: https://controle-treino-api-v4i0.onrender.com

Como contribuir

As regras completas estão em AGENTS.md. Em resumo:

    Uma branch por funcionalidade, nunca commit direto na main.
    Commits no padrão Conventional Commits (feat:, fix:, test:, docs:, refactor:, chore:).
    Um Pull Request por funcionalidade, ligado a uma issue (Closes #número), seguindo o template em .github/pull_request_template.md.
    dotnet restore, dotnet build -c Release e dotnet test -c Release precisam passar antes do PR.
    Todo PR é revisado por uma pessoa do grupo antes do merge.
    Segredos nunca vão para o repositório: use user-secrets ou variáveis de ambiente.

