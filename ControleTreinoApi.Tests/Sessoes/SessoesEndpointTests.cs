using System.Net;
using System.Net.Http.Json;
using ControleTreinoApi.Data;
using ControleTreinoApi.Dtos;
using ControleTreinoApi.Tests.Infra;
using Microsoft.Extensions.DependencyInjection;

namespace ControleTreinoApi.Tests.Sessoes;

[Trait("Category", "Integration")]
public class SessoesEndpointTests(ApiFactory factory)
    : IClassFixture<ApiFactory>
{
    private const string Rota = "/api/sessoes";
    private const string RotaTreinos = "/api/treinos";
    private const string RotaExercicios = "/api/exercicios";

    private static RegistroSerieRequest Serie(
        int treinoItemId,
        double? carga = 40,
        int? repeticoes = 10) =>
        new()
        {
            TreinoItemId = treinoItemId,
            CargaKg = carga,
            RepeticoesRealizadas = repeticoes
        };

    private static SessaoRequest NovaSessao(
        int treinoId,
        params RegistroSerieRequest[] series) =>
        new()
        {
            TreinoId = treinoId,
            Series = [.. series]
        };

    private static TreinoRequest NovoTreino(
        int exercicioId,
        double carga = 40) =>
        new()
        {
            Nome = "Treino A",
            Observacoes = "Descanso de 60s",
            Series =
            [
                new TreinoItemRequest
                {
                    ExercicioId = exercicioId,
                    Ordem = 1,
                    RepeticoesAlvo = 10,
                    CargaSugeridaKg = carga
                },
                new TreinoItemRequest
                {
                    ExercicioId = exercicioId,
                    Ordem = 2,
                    RepeticoesAlvo = 10,
                    CargaSugeridaKg = carga
                }
            ]
        };

    private static async Task<ExercicioResponse> CriarExercicioAsync(
        HttpClient client,
        string nome = "Supino")
    {
        var resposta = await client.PostAsJsonAsync(
            RotaExercicios,
            new ExercicioRequest
            {
                Nome = nome,
                GrupoMuscular = "Peito"
            });

        resposta.EnsureSuccessStatusCode();

        return (await resposta.Content
            .ReadFromJsonAsync<ExercicioResponse>())!;
    }

    private static async Task<TreinoResponse> CriarTreinoAsync(
        HttpClient client)
    {
        var exercicio = await CriarExercicioAsync(client);

        var resposta = await client.PostAsJsonAsync(
            RotaTreinos,
            NovoTreino(exercicio.Id));

        resposta.EnsureSuccessStatusCode();

        return (await resposta.Content
            .ReadFromJsonAsync<TreinoResponse>())!;
    }

    private static async Task<SessaoResponse> CriarSessaoAsync(
        HttpClient client,
        SessaoRequest request)
    {
        var resposta = await client.PostAsJsonAsync(Rota, request);

        resposta.EnsureSuccessStatusCode();

        return (await resposta.Content
            .ReadFromJsonAsync<SessaoResponse>())!;
    }

    // ---------- Autenticação ----------

    [Theory]
    [InlineData("GET", Rota)]
    [InlineData("GET", Rota + "/1")]
    [InlineData("POST", Rota)]
    [InlineData("POST", Rota + "/1/series")]
    public async Task Sem_token_responde_401(
        string metodo,
        string url)
    {
        var client = factory.CreateClient();

        var resposta = await client.SendAsync(
            new HttpRequestMessage(new HttpMethod(metodo), url));

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            resposta.StatusCode);
    }

    // ---------- Criar sessão ----------

    [Fact]
    public async Task Post_sessao_sem_series_responde_201()
    {
        var client = await factory.CriarClienteAutenticadoAsync();
        var treino = await CriarTreinoAsync(client);

        var resposta = await client.PostAsJsonAsync(
            Rota,
            NovaSessao(treino.Id));

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);

        var sessao = await resposta.Content
            .ReadFromJsonAsync<SessaoResponse>();

        Assert.NotNull(sessao);
        Assert.True(sessao.Id > 0);
        Assert.Equal(treino.Id, sessao.TreinoId);
        Assert.Empty(sessao.Series);

        Assert.EndsWith(
            $"{Rota}/{sessao.Id}",
            resposta.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Post_registra_todas_as_series_executadas()
    {
        var client = await factory.CriarClienteAutenticadoAsync();
        var treino = await CriarTreinoAsync(client);

        var resposta = await client.PostAsJsonAsync(
            Rota,
            NovaSessao(
                treino.Id,
                Serie(treino.Series[0].Id, 45, 8),
                Serie(treino.Series[1].Id, 50, 6)));

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);

        var sessao = await resposta.Content
            .ReadFromJsonAsync<SessaoResponse>();

        Assert.NotNull(sessao);
        Assert.Equal(2, sessao.Series.Count);

        Assert.Equal(45, sessao.Series[0].CargaKg);
        Assert.Equal(8, sessao.Series[0].RepeticoesRealizadas);

        Assert.Equal(50, sessao.Series[1].CargaKg);
        Assert.Equal(6, sessao.Series[1].RepeticoesRealizadas);

        Assert.All(
            sessao.Series,
            s => Assert.Equal("Supino", s.NomeExercicio));
    }

    [Fact]
    public async Task Post_ignora_series_sem_preenchimento()
    {
        var client = await factory.CriarClienteAutenticadoAsync();
        var treino = await CriarTreinoAsync(client);

        var sessao = await CriarSessaoAsync(
            client,
            NovaSessao(
                treino.Id,
                Serie(treino.Series[0].Id, 45, 10),
                Serie(treino.Series[1].Id, null, null)));

        Assert.Single(sessao.Series);
        Assert.Equal(45, sessao.Series[0].CargaKg);

        using var scope = factory.Services.CreateScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var registros = db.RegistrosSerieExecutadas
            .Where(r => r.SessaoId == sessao.Id)
            .ToList();

        Assert.Single(registros);
        Assert.Equal(45, registros[0].CargaKg);
    }

    [Fact]
    public async Task Post_aceita_carga_zero_quando_executada()
    {
        var client = await factory.CriarClienteAutenticadoAsync();
        var treino = await CriarTreinoAsync(client);

        var sessao = await CriarSessaoAsync(
            client,
            NovaSessao(
                treino.Id,
                Serie(treino.Series[0].Id, 0, 10)));

        var registro = Assert.Single(sessao.Series);

        Assert.Equal(0, registro.CargaKg);
        Assert.Equal(10, registro.RepeticoesRealizadas);
    }

    // ---------- Validações ----------

    [Fact]
    public async Task Post_com_serie_de_outro_treino_responde_400()
    {
        var client = await factory.CriarClienteAutenticadoAsync();

        var treinoA = await CriarTreinoAsync(client);

        var remada = await CriarExercicioAsync(client, "Remada");

        var respostaTreino = await client.PostAsJsonAsync(
            RotaTreinos,
            NovoTreino(remada.Id));

        respostaTreino.EnsureSuccessStatusCode();

        var treinoB = (await respostaTreino.Content
            .ReadFromJsonAsync<TreinoResponse>())!;

        var resposta = await client.PostAsJsonAsync(
            Rota,
            NovaSessao(
                treinoA.Id,
                Serie(treinoA.Series[0].Id),
                Serie(treinoB.Series[0].Id)));

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);

        var sessoes = await client
            .GetFromJsonAsync<List<SessaoResponse>>(Rota);

        Assert.Empty(sessoes!);
    }

    [Fact]
    public async Task Post_com_carga_negativa_responde_400()
    {
        var client = await factory.CriarClienteAutenticadoAsync();
        var treino = await CriarTreinoAsync(client);

        var resposta = await client.PostAsJsonAsync(
            Rota,
            NovaSessao(
                treino.Id,
                Serie(treino.Series[0].Id, -5, 10)));

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(101)]
    public async Task Post_com_repeticoes_invalidas_responde_400(
        int repeticoes)
    {
        var client = await factory.CriarClienteAutenticadoAsync();
        var treino = await CriarTreinoAsync(client);

        var resposta = await client.PostAsJsonAsync(
            Rota,
            NovaSessao(
                treino.Id,
                Serie(treino.Series[0].Id, 40, repeticoes)));

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Theory]
    [InlineData(40.0, null)]
    [InlineData(null, 10)]
    public async Task Post_com_serie_parcial_responde_400(
        double? carga,
        int? repeticoes)
    {
        var client = await factory.CriarClienteAutenticadoAsync();
        var treino = await CriarTreinoAsync(client);

        var resposta = await client.PostAsJsonAsync(
            Rota,
            NovaSessao(
                treino.Id,
                Serie(treino.Series[0].Id, carga, repeticoes)));

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Fact]
    public async Task Post_com_serie_duplicada_responde_400()
    {
        var client = await factory.CriarClienteAutenticadoAsync();
        var treino = await CriarTreinoAsync(client);

        var resposta = await client.PostAsJsonAsync(
            Rota,
            NovaSessao(
                treino.Id,
                Serie(treino.Series[0].Id, 40, 10),
                Serie(treino.Series[0].Id, 45, 8)));

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Fact]
    public async Task Post_com_treino_inexistente_responde_404()
    {
        var client = await factory.CriarClienteAutenticadoAsync();

        var resposta = await client.PostAsJsonAsync(
            Rota,
            NovaSessao(999999));

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
    }

    // ---------- Registrar aos poucos ----------

    [Fact]
    public async Task Registrar_series_aos_poucos_preserva_registros()
    {
        var client = await factory.CriarClienteAutenticadoAsync();
        var treino = await CriarTreinoAsync(client);

        var sessao = await CriarSessaoAsync(
            client,
            NovaSessao(
                treino.Id,
                Serie(treino.Series[0].Id, 40, 10)));

        var resposta = await client.PostAsJsonAsync(
            $"{Rota}/{sessao.Id}/series",
            new[]
            {
                Serie(treino.Series[1].Id, 45, 8)
            });

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);

        var atualizada = await resposta.Content
            .ReadFromJsonAsync<SessaoResponse>();

        Assert.NotNull(atualizada);
        Assert.Equal(2, atualizada.Series.Count);
        Assert.Equal(40, atualizada.Series[0].CargaKg);
        Assert.Equal(45, atualizada.Series[1].CargaKg);

        var buscada = await client.GetFromJsonAsync<SessaoResponse>(
            $"{Rota}/{sessao.Id}");

        Assert.NotNull(buscada);
        Assert.Equal(2, buscada.Series.Count);
    }

    [Fact]
    public async Task Registrar_serie_ja_executada_responde_400()
    {
        var client = await factory.CriarClienteAutenticadoAsync();
        var treino = await CriarTreinoAsync(client);

        var sessao = await CriarSessaoAsync(
            client,
            NovaSessao(
                treino.Id,
                Serie(treino.Series[0].Id, 40, 10)));

        var resposta = await client.PostAsJsonAsync(
            $"{Rota}/{sessao.Id}/series",
            new[]
            {
                Serie(treino.Series[0].Id, 60, 8)
            });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);

        var original = await client.GetFromJsonAsync<SessaoResponse>(
            $"{Rota}/{sessao.Id}");

        Assert.NotNull(original);

        var registro = Assert.Single(original.Series);

        Assert.Equal(40, registro.CargaKg);
    }

    // ---------- Listar e detalhar ----------

    [Fact]
    public async Task Get_por_id_responde_200_com_series()
    {
        var client = await factory.CriarClienteAutenticadoAsync();
        var treino = await CriarTreinoAsync(client);

        var criada = await CriarSessaoAsync(
            client,
            NovaSessao(
                treino.Id,
                Serie(treino.Series[0].Id)));

        var resposta = await client.GetAsync(
            $"{Rota}/{criada.Id}");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);

        var sessao = await resposta.Content
            .ReadFromJsonAsync<SessaoResponse>();

        Assert.NotNull(sessao);
        Assert.Equal(criada.Id, sessao.Id);
        Assert.Single(sessao.Series);
    }

    [Fact]
    public async Task Get_por_id_inexistente_responde_404()
    {
        var client = await factory.CriarClienteAutenticadoAsync();

        var resposta = await client.GetAsync($"{Rota}/999999");

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
    }

    [Fact]
    public async Task Get_lista_apenas_sessoes_da_usuaria()
    {
        var ana = await factory.CriarClienteAutenticadoAsync();
        var bia = await factory.CriarClienteAutenticadoAsync();

        var treinoAna = await CriarTreinoAsync(ana);
        var treinoBia = await CriarTreinoAsync(bia);

        var sessaoAna = await CriarSessaoAsync(
            ana,
            NovaSessao(treinoAna.Id));

        await CriarSessaoAsync(
            ana,
            NovaSessao(treinoAna.Id));

        var sessaoBia = await CriarSessaoAsync(
            bia,
            NovaSessao(treinoBia.Id));

        var resposta = await ana.GetAsync(Rota);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);

        var lista = await resposta.Content
            .ReadFromJsonAsync<List<SessaoResponse>>();

        Assert.NotNull(lista);
        Assert.Equal(2, lista.Count);

        Assert.Contains(lista, s => s.Id == sessaoAna.Id);
        Assert.DoesNotContain(lista, s => s.Id == sessaoBia.Id);
    }

    // ---------- Isolamento ----------

    [Fact]
    public async Task Post_com_treino_de_outra_usuaria_responde_404()
    {
        var ana = await factory.CriarClienteAutenticadoAsync();
        var bia = await factory.CriarClienteAutenticadoAsync();

        var treinoAna = await CriarTreinoAsync(ana);

        var resposta = await bia.PostAsJsonAsync(
            Rota,
            NovaSessao(treinoAna.Id));

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);

        var lista = await bia
            .GetFromJsonAsync<List<SessaoResponse>>(Rota);

        Assert.Empty(lista!);
    }

    [Fact]
    public async Task Sessao_de_outra_usuaria_responde_404()
    {
        var ana = await factory.CriarClienteAutenticadoAsync();
        var bia = await factory.CriarClienteAutenticadoAsync();

        var treinoAna = await CriarTreinoAsync(ana);

        var sessaoAna = await CriarSessaoAsync(
            ana,
            NovaSessao(treinoAna.Id));

        var get = await bia.GetAsync(
            $"{Rota}/{sessaoAna.Id}");

        var post = await bia.PostAsJsonAsync(
            $"{Rota}/{sessaoAna.Id}/series",
            new[]
            {
                Serie(treinoAna.Series[0].Id, 50, 10)
            });

        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, post.StatusCode);

        var original = await ana.GetFromJsonAsync<SessaoResponse>(
            $"{Rota}/{sessaoAna.Id}");

        Assert.NotNull(original);
        Assert.Empty(original.Series);
    }

    // ---------- Preservação do histórico ----------

    [Fact]
    public async Task Alterar_treino_nao_altera_sessao_anterior()
    {
        var client = await factory.CriarClienteAutenticadoAsync();
        var treino = await CriarTreinoAsync(client);

        var sessao = await CriarSessaoAsync(
            client,
            NovaSessao(
                treino.Id,
                Serie(treino.Series[0].Id, 40, 10)));

        var exercicioId = treino.Series[0].ExercicioId;

        var resposta = await client.PutAsJsonAsync(
            $"{RotaTreinos}/{treino.Id}",
            NovoTreino(exercicioId, carga: 50));

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);

        var treinoAtualizado = await resposta.Content
            .ReadFromJsonAsync<TreinoResponse>();

        Assert.NotNull(treinoAtualizado);
        Assert.Equal(50, treinoAtualizado.Series[0].CargaSugeridaKg);

        var historico = await client.GetFromJsonAsync<SessaoResponse>(
            $"{Rota}/{sessao.Id}");

        Assert.NotNull(historico);

        var registro = Assert.Single(historico.Series);

        Assert.Equal(40, registro.CargaKg);
        Assert.Equal(10, registro.RepeticoesRealizadas);
        Assert.Equal(sessao.Series[0].Id, registro.Id);
        Assert.Equal(sessao.DataHora, historico.DataHora);
    }

    [Fact]
    public async Task Excluir_treino_preserva_sessao_e_registros()
    {
        var client = await factory.CriarClienteAutenticadoAsync();
        var treino = await CriarTreinoAsync(client);

        var sessao = await CriarSessaoAsync(
            client,
            NovaSessao(
                treino.Id,
                Serie(treino.Series[0].Id, 40, 10)));

        var resposta = await client.DeleteAsync(
            $"{RotaTreinos}/{treino.Id}");

        Assert.Equal(HttpStatusCode.NoContent, resposta.StatusCode);

        var historico = await client.GetFromJsonAsync<SessaoResponse>(
            $"{Rota}/{sessao.Id}");

        Assert.NotNull(historico);
        Assert.Null(historico.TreinoId);

        var registro = Assert.Single(historico.Series);

        Assert.Equal(40, registro.CargaKg);
        Assert.Equal(10, registro.RepeticoesRealizadas);
        Assert.Equal(sessao.Series[0].Id, registro.Id);
    }

    // ---------- Validação de séries nulas ----------

    [Fact]
    public async Task Post_com_lista_de_series_nula_responde_400()
    {
        var client = await factory.CriarClienteAutenticadoAsync();
        var treino = await CriarTreinoAsync(client);

        var resposta = await client.PostAsJsonAsync(
            Rota,
            new SessaoRequest
            {
                TreinoId = treino.Id,
                Series = null!
            });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);

        var sessoes = await client
            .GetFromJsonAsync<List<SessaoResponse>>(Rota);

        Assert.NotNull(sessoes);
        Assert.Empty(sessoes);
    }

    [Fact]
    public async Task Post_com_elemento_nulo_responde_400()
    {
        var client = await factory.CriarClienteAutenticadoAsync();
        var treino = await CriarTreinoAsync(client);

        var resposta = await client.PostAsJsonAsync(
            Rota,
            NovaSessao(
                treino.Id,
                Serie(treino.Series[0].Id),
                null!));

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);

        var sessoes = await client
            .GetFromJsonAsync<List<SessaoResponse>>(Rota);

        Assert.NotNull(sessoes);
        Assert.Empty(sessoes);
    }

    [Fact]
    public async Task Registrar_com_lista_nula_responde_400()
    {
        var client = await factory.CriarClienteAutenticadoAsync();
        var treino = await CriarTreinoAsync(client);

        var sessao = await CriarSessaoAsync(
            client,
            NovaSessao(
                treino.Id,
                Serie(treino.Series[0].Id, 40, 10)));

        var resposta = await client.PostAsJsonAsync<List<RegistroSerieRequest>?>(
            $"{Rota}/{sessao.Id}/series", null);

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);

        var original = await client.GetFromJsonAsync<SessaoResponse>(
            $"{Rota}/{sessao.Id}");

        Assert.NotNull(original);

        var registro = Assert.Single(original.Series);

        Assert.Equal(sessao.Series[0], registro);
    }

    [Fact]
    public async Task Registrar_com_elemento_nulo_responde_400()
    {
        var client = await factory.CriarClienteAutenticadoAsync();
        var treino = await CriarTreinoAsync(client);

        var sessao = await CriarSessaoAsync(
            client,
            NovaSessao(
                treino.Id,
                Serie(treino.Series[0].Id, 40, 10)));

        var resposta = await client.PostAsJsonAsync(
            $"{Rota}/{sessao.Id}/series",
            new RegistroSerieRequest?[]
            {
                Serie(treino.Series[1].Id, 45, 8),
                null
            });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);

        var original = await client.GetFromJsonAsync<SessaoResponse>(
            $"{Rota}/{sessao.Id}");

        Assert.NotNull(original);

        var registro = Assert.Single(original.Series);

        Assert.Equal(sessao.Series[0], registro);
    }
}