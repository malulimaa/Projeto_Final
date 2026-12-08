using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ControleTreinoApi.Data;
using ControleTreinoApi.Dtos;
using ControleTreinoApi.Models;
using ControleTreinoApi.Tests.Infra;
using Microsoft.Extensions.DependencyInjection;

namespace ControleTreinoApi.Tests.Treinos;

[Trait("Category", "Integration")]
public class TreinosEndpointTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Rota = "/api/treinos";
    private const string RotaExercicios = "/api/exercicios";

    private static TreinoItemRequest Serie(int exercicioId, int ordem, int repeticoes = 10, double carga = 40) =>
        new() { ExercicioId = exercicioId, Ordem = ordem, RepeticoesAlvo = repeticoes, CargaSugeridaKg = carga };

    private static TreinoRequest NovoTreino(string nome, params TreinoItemRequest[] series) =>
        new() { Nome = nome, Observacoes = "Descanso de 60s", Series = [.. series] };

    private static async Task<ExercicioResponse> CriarExercicioAsync(HttpClient client, string nome = "Supino")
    {
        var resposta = await client.PostAsJsonAsync(RotaExercicios,
            new ExercicioRequest { Nome = nome, GrupoMuscular = "Peito" });
        resposta.EnsureSuccessStatusCode();
        return (await resposta.Content.ReadFromJsonAsync<ExercicioResponse>())!;
    }

    private static async Task<TreinoResponse> CriarTreinoAsync(HttpClient client, TreinoRequest request)
    {
        var resposta = await client.PostAsJsonAsync(Rota, request);
        resposta.EnsureSuccessStatusCode();
        return (await resposta.Content.ReadFromJsonAsync<TreinoResponse>())!;
    }

    private static async Task<JsonElement> ErrosDeValidacaoAsync(HttpResponseMessage resposta)
    {
        var json = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        return json.GetProperty("errors");
    }

    private static bool TemErroNoCampo(JsonElement erros, string campo) =>
        erros.EnumerateObject().Any(p => p.Name.Contains(campo));

    // Ainda não há endpoint de sessões: grava uma sessão com um registro direto pelo banco.
    private (int SessaoId, int RegistroId) SemearSessaoComRegistro(int treinoId, int exercicioId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var usuarioId = db.Exercicios.Find(exercicioId)!.UsuarioId;
        var sessao = new Sessao { UsuarioId = usuarioId, TreinoId = treinoId, DataHora = DateTime.UtcNow };
        db.Sessoes.Add(sessao);
        db.SaveChanges();

        var registro = new RegistroSerieExecutada
        {
            SessaoId = sessao.Id,
            ExercicioId = exercicioId,
            NumeroSerie = 1,
            CargaKg = 40,
            RepeticoesRealizadas = 10
        };
        db.RegistrosSerieExecutadas.Add(registro);
        db.SaveChanges();

        return (sessao.Id, registro.Id);
    }

    // ---------- Autenticação ----------

    [Theory]
    [InlineData("GET", Rota)]
    [InlineData("GET", Rota + "/1")]
    [InlineData("POST", Rota)]
    [InlineData("PUT", Rota + "/1")]
    [InlineData("DELETE", Rota + "/1")]
    public async Task Sem_token_responde_401(string metodo, string url)
    {
        var client = factory.CreateClient();

        var resposta = await client.SendAsync(new HttpRequestMessage(new HttpMethod(metodo), url));

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    // ---------- Criar ----------

    [Fact]
    public async Task Post_treino_do_enunciado_responde_201_com_location_e_sete_series()
    {
        var client = await factory.CriarClienteAutenticadoAsync();
        var supino = await CriarExercicioAsync(client, "Supino");
        var remada = await CriarExercicioAsync(client, "Remada");
        var request = NovoTreino("Treino A",
            Serie(supino.Id, 1, 10, 40), Serie(supino.Id, 2, 10, 40),
            Serie(supino.Id, 3, 10, 40), Serie(supino.Id, 4, 10, 40),
            Serie(remada.Id, 5, 12, 30), Serie(remada.Id, 6, 12, 30), Serie(remada.Id, 7, 12, 30));

        var resposta = await client.PostAsJsonAsync(Rota, request);

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        var criado = await resposta.Content.ReadFromJsonAsync<TreinoResponse>();
        Assert.NotNull(criado);
        Assert.True(criado.Id > 0);
        Assert.Equal("Treino A", criado.Nome);
        Assert.Equal("Descanso de 60s", criado.Observacoes);
        Assert.Equal(7, criado.Series.Count);
        Assert.Equal(new[] { 1, 2, 3, 4, 5, 6, 7 }, criado.Series.Select(s => s.Ordem));
        Assert.Equal("Remada", criado.Series[4].ExercicioNome);
        Assert.Equal(12, criado.Series[4].RepeticoesAlvo);
        Assert.Equal(30, criado.Series[4].CargaSugeridaKg);
        Assert.EndsWith($"{Rota}/{criado.Id}", resposta.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Post_sem_series_responde_400_apontando_o_campo()
    {
        var client = await factory.CriarClienteAutenticadoAsync();

        var resposta = await client.PostAsJsonAsync(Rota, NovoTreino("Treino A"));

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.True(TemErroNoCampo(await ErrosDeValidacaoAsync(resposta), "Series"));
    }

    [Fact]
    public async Task Post_sem_nome_responde_400_apontando_o_campo()
    {
        var client = await factory.CriarClienteAutenticadoAsync();
        var supino = await CriarExercicioAsync(client);

        var resposta = await client.PostAsJsonAsync(Rota, NovoTreino("", Serie(supino.Id, 1)));

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.True(TemErroNoCampo(await ErrosDeValidacaoAsync(resposta), "Nome"));
    }

    [Fact]
    public async Task Post_com_ordem_repetida_responde_400_apontando_o_campo()
    {
        var client = await factory.CriarClienteAutenticadoAsync();
        var supino = await CriarExercicioAsync(client);

        var resposta = await client.PostAsJsonAsync(Rota,
            NovoTreino("Treino A", Serie(supino.Id, 1), Serie(supino.Id, 1)));

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.True(TemErroNoCampo(await ErrosDeValidacaoAsync(resposta), "Series"));
    }

    [Fact]
    public async Task Post_com_carga_negativa_responde_400_apontando_o_campo()
    {
        var client = await factory.CriarClienteAutenticadoAsync();
        var supino = await CriarExercicioAsync(client);

        var resposta = await client.PostAsJsonAsync(Rota,
            NovoTreino("Treino A", Serie(supino.Id, 1, carga: -5)));

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.True(TemErroNoCampo(await ErrosDeValidacaoAsync(resposta), "CargaSugeridaKg"));
    }

    [Fact]
    public async Task Post_com_carga_zero_responde_201()
    {
        var client = await factory.CriarClienteAutenticadoAsync();
        var flexao = await CriarExercicioAsync(client, "Flexão");

        var resposta = await client.PostAsJsonAsync(Rota,
            NovoTreino("Treino A", Serie(flexao.Id, 1, carga: 0)));

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public async Task Post_com_repeticoes_fora_de_1_a_100_responde_400_apontando_o_campo(int repeticoes)
    {
        var client = await factory.CriarClienteAutenticadoAsync();
        var supino = await CriarExercicioAsync(client);

        var resposta = await client.PostAsJsonAsync(Rota,
            NovoTreino("Treino A", Serie(supino.Id, 1, repeticoes: repeticoes)));

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.True(TemErroNoCampo(await ErrosDeValidacaoAsync(resposta), "RepeticoesAlvo"));
    }

    [Fact]
    public async Task Post_com_exercicio_de_outra_usuaria_responde_404_e_nao_cria()
    {
        var ana = await factory.CriarClienteAutenticadoAsync();
        var bia = await factory.CriarClienteAutenticadoAsync();
        var exercicioDaBia = await CriarExercicioAsync(bia, "Agachamento");

        var resposta = await ana.PostAsJsonAsync(Rota, NovoTreino("Treino A", Serie(exercicioDaBia.Id, 1)));

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
        var lista = await ana.GetFromJsonAsync<List<TreinoResponse>>(Rota);
        Assert.Empty(lista!);
    }

    // ---------- Listar e detalhar ----------

    [Fact]
    public async Task Get_lista_apenas_treinos_da_usuaria()
    {
        var ana = await factory.CriarClienteAutenticadoAsync();
        var bia = await factory.CriarClienteAutenticadoAsync();
        var supinoAna = await CriarExercicioAsync(ana, "Supino");
        var agachaBia = await CriarExercicioAsync(bia, "Agachamento");
        await CriarTreinoAsync(ana, NovoTreino("Treino A", Serie(supinoAna.Id, 1)));
        await CriarTreinoAsync(ana, NovoTreino("Treino B", Serie(supinoAna.Id, 1)));
        await CriarTreinoAsync(bia, NovoTreino("Treino da Bia", Serie(agachaBia.Id, 1)));

        var resposta = await ana.GetAsync(Rota);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var lista = await resposta.Content.ReadFromJsonAsync<List<TreinoResponse>>();
        Assert.NotNull(lista);
        Assert.Equal(2, lista.Count);
        Assert.DoesNotContain(lista, t => t.Nome == "Treino da Bia");
        Assert.All(lista, t => Assert.Single(t.Series));
    }

    [Fact]
    public async Task Get_por_id_responde_200_com_series()
    {
        var client = await factory.CriarClienteAutenticadoAsync();
        var supino = await CriarExercicioAsync(client);
        var criado = await CriarTreinoAsync(client, NovoTreino("Treino A", Serie(supino.Id, 1), Serie(supino.Id, 2)));

        var resposta = await client.GetAsync($"{Rota}/{criado.Id}");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var treino = await resposta.Content.ReadFromJsonAsync<TreinoResponse>();
        Assert.Equal("Treino A", treino!.Nome);
        Assert.Equal(2, treino.Series.Count);
        Assert.All(treino.Series, s => Assert.Equal("Supino", s.ExercicioNome));
    }

    [Fact]
    public async Task Get_por_id_inexistente_responde_404()
    {
        var client = await factory.CriarClienteAutenticadoAsync();

        var resposta = await client.GetAsync($"{Rota}/999999");

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
    }

    // ---------- Isolamento ----------

    [Fact]
    public async Task Treino_de_outra_usuaria_responde_404_em_get_put_e_delete()
    {
        var ana = await factory.CriarClienteAutenticadoAsync();
        var bia = await factory.CriarClienteAutenticadoAsync();
        var supino = await CriarExercicioAsync(ana);
        var daAna = await CriarTreinoAsync(ana, NovoTreino("Treino A", Serie(supino.Id, 1)));
        var url = $"{Rota}/{daAna.Id}";

        var get = await bia.GetAsync(url);
        var put = await bia.PutAsJsonAsync(url, NovoTreino("Hackeado", Serie(supino.Id, 1)));
        var delete = await bia.DeleteAsync(url);

        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, put.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, delete.StatusCode);

        // O treino da Ana continua intacto.
        var original = await ana.GetFromJsonAsync<TreinoResponse>(url);
        Assert.Equal("Treino A", original!.Nome);
    }

    // ---------- Atualizar ----------

    [Fact]
    public async Task Put_valido_responde_200_e_substitui_as_series()
    {
        var client = await factory.CriarClienteAutenticadoAsync();
        var supino = await CriarExercicioAsync(client, "Supino");
        var remada = await CriarExercicioAsync(client, "Remada");
        var criado = await CriarTreinoAsync(client,
            NovoTreino("Treino A", Serie(supino.Id, 1), Serie(supino.Id, 2), Serie(supino.Id, 3)));

        var resposta = await client.PutAsJsonAsync($"{Rota}/{criado.Id}",
            NovoTreino("Treino B", Serie(remada.Id, 1, 12, 30), Serie(supino.Id, 2, 8, 50)));

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var atualizado = await resposta.Content.ReadFromJsonAsync<TreinoResponse>();
        Assert.Equal("Treino B", atualizado!.Nome);
        Assert.Equal(2, atualizado.Series.Count);
        Assert.Equal("Remada", atualizado.Series[0].ExercicioNome);
        Assert.Equal(50, atualizado.Series[1].CargaSugeridaKg);

        var buscado = await client.GetFromJsonAsync<TreinoResponse>($"{Rota}/{criado.Id}");
        Assert.Equal(2, buscado!.Series.Count);
    }

    [Fact]
    public async Task Put_com_ordem_repetida_responde_400_e_nao_altera()
    {
        var client = await factory.CriarClienteAutenticadoAsync();
        var supino = await CriarExercicioAsync(client);
        var criado = await CriarTreinoAsync(client, NovoTreino("Treino A", Serie(supino.Id, 1)));

        var resposta = await client.PutAsJsonAsync($"{Rota}/{criado.Id}",
            NovoTreino("Alterado", Serie(supino.Id, 1), Serie(supino.Id, 1)));

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.True(TemErroNoCampo(await ErrosDeValidacaoAsync(resposta), "Series"));
        var depois = await client.GetFromJsonAsync<TreinoResponse>($"{Rota}/{criado.Id}");
        Assert.Equal("Treino A", depois!.Nome);
        Assert.Single(depois.Series);
    }

    // ---------- Excluir ----------

    [Fact]
    public async Task Delete_responde_204_e_treino_some()
    {
        var client = await factory.CriarClienteAutenticadoAsync();
        var supino = await CriarExercicioAsync(client);
        var criado = await CriarTreinoAsync(client, NovoTreino("Treino A", Serie(supino.Id, 1)));

        var resposta = await client.DeleteAsync($"{Rota}/{criado.Id}");

        Assert.Equal(HttpStatusCode.NoContent, resposta.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"{Rota}/{criado.Id}")).StatusCode);
    }

    [Fact]
    public async Task Delete_mantem_as_sessoes_e_os_registros_ja_feitos()
    {
        var client = await factory.CriarClienteAutenticadoAsync();
        var supino = await CriarExercicioAsync(client);
        var treino = await CriarTreinoAsync(client, NovoTreino("Treino A", Serie(supino.Id, 1)));
        var (sessaoId, registroId) = SemearSessaoComRegistro(treino.Id, supino.Id);

        var resposta = await client.DeleteAsync($"{Rota}/{treino.Id}");

        Assert.Equal(HttpStatusCode.NoContent, resposta.StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var sessao = db.Sessoes.Find(sessaoId);
        Assert.NotNull(sessao);
        Assert.Null(sessao.TreinoId); // a sessão perde só o vínculo com o treino

        var registro = db.RegistrosSerieExecutadas.Find(registroId);
        Assert.NotNull(registro);
        Assert.Equal(40, registro.CargaKg);
        Assert.Equal(10, registro.RepeticoesRealizadas);
    }

    // ---------- Integração com exercícios (regra 7) ----------

    [Fact]
    public async Task Exercicio_em_treino_nao_pode_ser_excluido_ate_sair_do_treino()
    {
        var client = await factory.CriarClienteAutenticadoAsync();
        var supino = await CriarExercicioAsync(client);
        var treino = await CriarTreinoAsync(client, NovoTreino("Treino A", Serie(supino.Id, 1)));

        var comTreino = await client.DeleteAsync($"{RotaExercicios}/{supino.Id}");
        await client.DeleteAsync($"{Rota}/{treino.Id}");
        var semTreino = await client.DeleteAsync($"{RotaExercicios}/{supino.Id}");

        Assert.Equal(HttpStatusCode.Conflict, comTreino.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, semTreino.StatusCode);
    }
}
