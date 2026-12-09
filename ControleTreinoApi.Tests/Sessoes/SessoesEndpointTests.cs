using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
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

    private static async Task AssertErroAsync(
        HttpResponseMessage resposta,
        string campo,
        string? mensagem = null)
    {
        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);

        using var json = JsonDocument.Parse(
            await resposta.Content.ReadAsStringAsync());

        var erros = json.RootElement.GetProperty("errors");

        var erro = Assert.Single(
            erros.EnumerateObject(),
            e => string.Equals(
                e.Name,
                campo,
                StringComparison.OrdinalIgnoreCase));

        Assert.NotEmpty(erro.Value.EnumerateArray());

        if (mensagem is not null)
        {
            Assert.Contains(
                erro.Value.EnumerateArray(),
                e => e.GetString() == mensagem);
        }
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

        await AssertErroAsync(
            resposta,
            "Series[1].TreinoItemId",
            "A série informada não pertence ao treino.");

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

        await AssertErroAsync(
            resposta,
            "Series[0].CargaKg");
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

        await AssertErroAsync(
            resposta,
            "Series[0].RepeticoesRealizadas");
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

        if (carga is null)
        {
            await AssertErroAsync(
                resposta,
                "Series[0].CargaKg",
                "Informe a carga realizada.");
        }
        else
        {
            await AssertErroAsync(
                resposta,
                "Series[0].RepeticoesRealizadas",
                "Informe as repetições realizadas.");
        }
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

        await AssertErroAsync(
            resposta,
            "Series[1].TreinoItemId",
            "A série 1 já foi registrada nesta sessão.");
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

        await AssertErroAsync(
            resposta,
            "Series[0].TreinoItemId",
            "A série 1 já foi registrada nesta sessão.");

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

        await AssertErroAsync(resposta, "Series");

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

        await AssertErroAsync(
            resposta,
            "Series[1]",
            "A série informada não pode ser nula.");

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

        using var json = JsonDocument.Parse(
            await resposta.Content.ReadAsStringAsync());

        var erros = json.RootElement.GetProperty("errors");

        Assert.Contains(
            erros.EnumerateObject(),
            e =>
                (string.Equals(
                    e.Name,
                    "series",
                    StringComparison.OrdinalIgnoreCase)
                    || e.Name == "")
                && e.Value.GetArrayLength() > 0);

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

        await AssertErroAsync(
            resposta,
            "Series[1]",
            "A série informada não pode ser nula.");

        var original = await client.GetFromJsonAsync<SessaoResponse>(
            $"{Rota}/{sessao.Id}");

        Assert.NotNull(original);

        var registro = Assert.Single(original.Series);

        Assert.Equal(sessao.Series[0], registro);
    }

    // ---------- Registro após exclusão do treino ----------

    [Fact]
    public async Task Registrar_series_apos_excluir_treino_responde_404()
    {
        var client = await factory.CriarClienteAutenticadoAsync();
        var treino = await CriarTreinoAsync(client);

        var sessao = await CriarSessaoAsync(
            client,
            NovaSessao(
                treino.Id,
                Serie(treino.Series[0].Id, 40, 10)));

        var exclusao = await client.DeleteAsync(
            $"{RotaTreinos}/{treino.Id}");

        Assert.Equal(
            HttpStatusCode.NoContent,
            exclusao.StatusCode);

        var resposta = await client.PostAsJsonAsync(
            $"{Rota}/{sessao.Id}/series",
            new[]
            {
                Serie(treino.Series[1].Id, 45, 8)
            });

        Assert.Equal(
            HttpStatusCode.NotFound,
            resposta.StatusCode);

        using var json = JsonDocument.Parse(
            await resposta.Content.ReadAsStringAsync());

        Assert.Equal(
            "O treino desta sessão não está mais disponível.",
            json.RootElement.GetProperty("title").GetString());

        var historico = await client.GetFromJsonAsync<SessaoResponse>(
            $"{Rota}/{sessao.Id}");

        Assert.NotNull(historico);
        Assert.Null(historico.TreinoId);

        Assert.Equal(
            sessao.Series[0],
            Assert.Single(historico.Series));
    }

    // ---------- Proteção contra duplicidade no banco ----------

    [Fact]
    public async Task Banco_impede_registro_duplicado_na_mesma_sessao()
    {
        var client = await factory.CriarClienteAutenticadoAsync();
        var treino = await CriarTreinoAsync(client);

        var sessao = await CriarSessaoAsync(
            client,
            NovaSessao(
                treino.Id,
                Serie(treino.Series[0].Id, 40, 10)));

        using var scope = factory.Services.CreateScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var duplicado = new ControleTreinoApi.Models.RegistroSerieExecutada
        {
            SessaoId = sessao.Id,
            ExercicioId = treino.Series[0].ExercicioId,
            NumeroSerie = treino.Series[0].Ordem,
            CargaKg = 50,
            RepeticoesRealizadas = 8
        };

        db.RegistrosSerieExecutadas.Add(duplicado);

        await Assert.ThrowsAsync<
            Microsoft.EntityFrameworkCore.DbUpdateException>(
            () => db.SaveChangesAsync());

        db.ChangeTracker.Clear();

        var registros = db.RegistrosSerieExecutadas
            .Where(r => r.SessaoId == sessao.Id)
            .ToList();

        var original = Assert.Single(registros);

        Assert.Equal(40, original.CargaKg);
        Assert.Equal(10, original.RepeticoesRealizadas);
    }

    // ---------- Limite máximo de carga ----------

    [Theory]
    [InlineData(LimitesDeCarga.MaximoKg - 0.01)]
    [InlineData(LimitesDeCarga.MaximoKg)]
    public async Task Post_com_carga_dentro_do_limite_responde_201(
        double carga)
    {
        var client = await factory.CriarClienteAutenticadoAsync();
        var treino = await CriarTreinoAsync(client);

        var resposta = await client.PostAsJsonAsync(
            Rota,
            NovaSessao(
                treino.Id,
                Serie(treino.Series[0].Id, carga, 10)));

        Assert.Equal(
            HttpStatusCode.Created,
            resposta.StatusCode);

        var sessao = await resposta.Content
            .ReadFromJsonAsync<SessaoResponse>();

        Assert.NotNull(sessao);

        var registro = Assert.Single(sessao.Series);

        Assert.Equal(carga, registro.CargaKg);
        Assert.Equal(10, registro.RepeticoesRealizadas);
    }

    [Theory]
    [InlineData(LimitesDeCarga.MaximoKg + 0.01)]
    [InlineData(4000000.0)]
    public async Task Post_com_carga_acima_do_limite_responde_400(
        double carga)
    {
        var client = await factory.CriarClienteAutenticadoAsync();
        var treino = await CriarTreinoAsync(client);

        var resposta = await client.PostAsJsonAsync(
            Rota,
            NovaSessao(
                treino.Id,
                Serie(treino.Series[0].Id, 40, 10),
                Serie(treino.Series[1].Id, carga, 8)));

        await AssertErroAsync(
            resposta,
            "Series[1].CargaKg");

        var sessoes = await client
            .GetFromJsonAsync<List<SessaoResponse>>(Rota);

        Assert.NotNull(sessoes);
        Assert.Empty(sessoes);
    }

    [Fact]
    public async Task Registrar_carga_no_limite_maximo_responde_200()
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
                Serie(
                    treino.Series[1].Id,
                    LimitesDeCarga.MaximoKg,
                    8)
            });

        Assert.Equal(
            HttpStatusCode.OK,
            resposta.StatusCode);

        var atualizada = await resposta.Content
            .ReadFromJsonAsync<SessaoResponse>();

        Assert.NotNull(atualizada);
        Assert.Equal(2, atualizada.Series.Count);

        Assert.Equal(
            sessao.Series[0],
            atualizada.Series[0]);

        Assert.Equal(
            LimitesDeCarga.MaximoKg,
            atualizada.Series[1].CargaKg);

        Assert.Equal(
            8,
            atualizada.Series[1].RepeticoesRealizadas);
    }

    [Theory]
    [InlineData(LimitesDeCarga.MaximoKg + 0.01)]
    [InlineData(4000000.0)]
    public async Task Registrar_carga_acima_do_limite_responde_400_e_preserva_historico(
        double carga)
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
                Serie(treino.Series[1].Id, carga, 8)
            });

        Assert.Equal(
            HttpStatusCode.BadRequest,
            resposta.StatusCode);

        using var json = JsonDocument.Parse(
            await resposta.Content.ReadAsStringAsync());

        var erros = json.RootElement.GetProperty("errors");

        Assert.Contains(
            erros.EnumerateObject(),
            e =>
                (string.Equals(
                    e.Name,
                    "Series[0].CargaKg",
                    StringComparison.OrdinalIgnoreCase)
                || string.Equals(
                    e.Name,
                    "[0].CargaKg",
                    StringComparison.OrdinalIgnoreCase))
                && e.Value.GetArrayLength() > 0);

        var historico = await client
            .GetFromJsonAsync<SessaoResponse>(
                $"{Rota}/{sessao.Id}");

        Assert.NotNull(historico);

        var registro = Assert.Single(historico.Series);

        Assert.Equal(sessao.Series[0], registro);
        Assert.Equal(40, registro.CargaKg);
        Assert.Equal(10, registro.RepeticoesRealizadas);
    }
        // ---------- Alteração do planejamento ----------

    private static async Task<TreinoResponse> AlterarPlanejamentoAsync(
        HttpClient client,
        TreinoResponse treino)
    {
        var resposta = await client.PutAsJsonAsync(
            $"{RotaTreinos}/{treino.Id}",
            NovoTreino(
                treino.Series[0].ExercicioId,
                carga: 60));

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);

        var atualizado = await resposta.Content
            .ReadFromJsonAsync<TreinoResponse>();

        Assert.NotNull(atualizado);

        Assert.Equal(treino.Id, atualizado.Id);
        Assert.Equal(60, atualizado.Series[0].CargaSugeridaKg);

        Assert.NotEqual(
            treino.Series[0].Id,
            atualizado.Series[0].Id);

        Assert.NotEqual(
            treino.Series[1].Id,
            atualizado.Series[1].Id);

        return atualizado;
    }

    [Fact]
    public async Task Banco_persiste_identificacao_do_plano_original()
    {
        var client = await factory.CriarClienteAutenticadoAsync();
        var treino = await CriarTreinoAsync(client);

        var sessao = await CriarSessaoAsync(
            client,
            NovaSessao(treino.Id));

        using var scope = factory.Services.CreateScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var sessaoSalva = db.Sessoes.Single(
            s => s.Id == sessao.Id);

        var identificacaoEsperada = string.Join(",",
            treino.Series
                .Select(s => s.Id)
                .OrderBy(id => id));

        Assert.Equal(
            identificacaoEsperada,
            sessaoSalva.IdentificacaoPlanoOriginal);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Registrar_apos_alterar_treino_responde_400(
        bool utilizarItemOriginal)
    {
        var client = await factory.CriarClienteAutenticadoAsync();
        var treino = await CriarTreinoAsync(client);

        var sessao = await CriarSessaoAsync(
            client,
            NovaSessao(
                treino.Id,
                Serie(treino.Series[0].Id, 40, 10)));

        var atualizado = await AlterarPlanejamentoAsync(
            client, treino);

        var itemId = utilizarItemOriginal
            ? treino.Series[1].Id
            : atualizado.Series[1].Id;

        var resposta = await client.PostAsJsonAsync(
            $"{Rota}/{sessao.Id}/series",
            new[]
            {
                Serie(itemId, 60, 12)
            });

        await AssertErroAsync(
            resposta,
            "Series",
            "O treino foi alterado após o início desta sessão. Inicie uma nova sessão para registrar novas séries.");

        var historico = await client
            .GetFromJsonAsync<SessaoResponse>(
                $"{Rota}/{sessao.Id}");

        Assert.NotNull(historico);

        var registro = Assert.Single(historico.Series);

        Assert.Equal(sessao.Series[0], registro);
        Assert.Equal(40, registro.CargaKg);
        Assert.Equal(10, registro.RepeticoesRealizadas);
        Assert.Equal(sessao.DataHora, historico.DataHora);

        using var scope = factory.Services.CreateScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var registros = db.RegistrosSerieExecutadas
            .Where(r => r.SessaoId == sessao.Id)
            .ToList();

        var registroSalvo = Assert.Single(registros);

        Assert.Equal(40, registroSalvo.CargaKg);
        Assert.Equal(10, registroSalvo.RepeticoesRealizadas);
    }

    [Fact]
    public async Task Registrar_em_sessao_vazia_apos_alterar_treino_responde_400()
    {
        var client = await factory.CriarClienteAutenticadoAsync();
        var treino = await CriarTreinoAsync(client);

        var sessao = await CriarSessaoAsync(
            client,
            NovaSessao(treino.Id));

        var atualizado = await AlterarPlanejamentoAsync(
            client, treino);

        var resposta = await client.PostAsJsonAsync(
            $"{Rota}/{sessao.Id}/series",
            new[]
            {
                Serie(atualizado.Series[0].Id, 60, 12)
            });

        await AssertErroAsync(
            resposta,
            "Series",
            "O treino foi alterado após o início desta sessão. Inicie uma nova sessão para registrar novas séries.");

        var historico = await client
            .GetFromJsonAsync<SessaoResponse>(
                $"{Rota}/{sessao.Id}");

        Assert.NotNull(historico);
        Assert.Empty(historico.Series);

        using var scope = factory.Services.CreateScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        Assert.False(db.RegistrosSerieExecutadas
            .Any(r => r.SessaoId == sessao.Id));
    }

    [Fact]
    public async Task Nova_sessao_apos_alterar_treino_permite_registrar_series()
    {
        var client = await factory.CriarClienteAutenticadoAsync();
        var treino = await CriarTreinoAsync(client);

        var sessaoAnterior = await CriarSessaoAsync(
            client,
            NovaSessao(
                treino.Id,
                Serie(treino.Series[0].Id, 40, 10)));

        var atualizado = await AlterarPlanejamentoAsync(
            client, treino);

        var criacao = await client.PostAsJsonAsync(
            Rota,
            NovaSessao(
                atualizado.Id,
                Serie(atualizado.Series[0].Id, 60, 12)));

        Assert.Equal(
            HttpStatusCode.Created,
            criacao.StatusCode);

        var novaSessao = await criacao.Content
            .ReadFromJsonAsync<SessaoResponse>();

        Assert.NotNull(novaSessao);

        Assert.NotEqual(
            sessaoAnterior.Id,
            novaSessao.Id);

        var resposta = await client.PostAsJsonAsync(
            $"{Rota}/{novaSessao.Id}/series",
            new[]
            {
                Serie(atualizado.Series[1].Id, 65, 8)
            });

        Assert.Equal(
            HttpStatusCode.OK,
            resposta.StatusCode);

        var sessaoAtualizada = await resposta.Content
            .ReadFromJsonAsync<SessaoResponse>();

        Assert.NotNull(sessaoAtualizada);
        Assert.Equal(2, sessaoAtualizada.Series.Count);

        Assert.Equal(60, sessaoAtualizada.Series[0].CargaKg);
        Assert.Equal(12, sessaoAtualizada.Series[0].RepeticoesRealizadas);

        Assert.Equal(65, sessaoAtualizada.Series[1].CargaKg);
        Assert.Equal(8, sessaoAtualizada.Series[1].RepeticoesRealizadas);

        var historicoAnterior = await client
            .GetFromJsonAsync<SessaoResponse>(
                $"{Rota}/{sessaoAnterior.Id}");

        Assert.NotNull(historicoAnterior);

        Assert.Equal(
            sessaoAnterior.Series[0],
            Assert.Single(historicoAnterior.Series));

        var sessoes = await client
            .GetFromJsonAsync<List<SessaoResponse>>(Rota);

        Assert.NotNull(sessoes);
        Assert.Equal(2, sessoes.Count);
    }

    [Fact]
    public async Task Registrar_em_sessao_sem_identificacao_responde_400()
    {
        var client = await factory.CriarClienteAutenticadoAsync();
        var treino = await CriarTreinoAsync(client);

        var sessao = await CriarSessaoAsync(
            client,
            NovaSessao(
                treino.Id,
                Serie(treino.Series[0].Id, 40, 10)));

        // Simula uma sessão criada antes da nova migration.
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            var sessaoSalva = db.Sessoes.Single(
                s => s.Id == sessao.Id);

            sessaoSalva.IdentificacaoPlanoOriginal = null;

            await db.SaveChangesAsync();
        }

        var resposta = await client.PostAsJsonAsync(
            $"{Rota}/{sessao.Id}/series",
            new[]
            {
                Serie(treino.Series[1].Id, 45, 8)
            });

        await AssertErroAsync(
            resposta,
            "Series",
            "Não foi possível identificar o planejamento original desta sessão. Inicie uma nova sessão para registrar novas séries.");

        var historico = await client
            .GetFromJsonAsync<SessaoResponse>(
                $"{Rota}/{sessao.Id}");

        Assert.NotNull(historico);

        Assert.Equal(
            sessao.Series[0],
            Assert.Single(historico.Series));
    }
}