using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ControleTreinoApi.Data;
using ControleTreinoApi.Dtos;
using ControleTreinoApi.Models;
using ControleTreinoApi.Tests.Infra;
using Microsoft.Extensions.DependencyInjection;

namespace ControleTreinoApi.Tests.Exercicios;

[Trait("Category", "Integration")]
public class ExerciciosEndpointTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Rota = "/api/exercicios";

    private static async Task<ExercicioResponse> CriarExercicioAsync(HttpClient client, string nome = "Supino")
    {
        var resposta = await client.PostAsJsonAsync(Rota,
            new ExercicioRequest { Nome = nome, Descricao = "Barra", GrupoMuscular = "Peito" });
        resposta.EnsureSuccessStatusCode();
        return (await resposta.Content.ReadFromJsonAsync<ExercicioResponse>())!;
    }

    // Prepara um treino vinculado ao exercício para testar a restrição de exclusão.
    private void ColocarEmTreino(int exercicioId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var exercicio = db.Exercicios.Find(exercicioId)!;
        var treino = new Treino { Nome = "Treino A", UsuarioId = exercicio.UsuarioId };
        db.Treinos.Add(treino);
        db.SaveChanges();

        db.TreinoItems.Add(new TreinoItem
        {
            TreinoId = treino.Id,
            ExercicioId = exercicioId,
            Ordem = 1,
            RepeticoesAlvo = 10,
            CargaSugeridaKg = 20
        });
        db.SaveChanges();
    }

    private static async Task<JsonElement> ErrosDeValidacaoAsync(HttpResponseMessage resposta)
    {
        var json = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        return json.GetProperty("errors");
    }

    // ---------- Autenticação ----------

    [Theory]
    [InlineData("GET", Rota)]
    [InlineData("GET", Rota + "/1")]
    [InlineData("DELETE", Rota + "/1")]
    public async Task Sem_token_responde_401(string metodo, string url)
    {
        var client = factory.CreateClient();

        var resposta = await client.SendAsync(new HttpRequestMessage(new HttpMethod(metodo), url));

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    // ---------- Criar ----------

    [Fact]
    public async Task Post_valido_responde_201_com_location_e_dados()
    {
        var client = await factory.CriarClienteAutenticadoAsync();

        var resposta = await client.PostAsJsonAsync(Rota,
            new ExercicioRequest { Nome = "Supino reto", Descricao = "Barra", GrupoMuscular = "Peito" });

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        var criado = await resposta.Content.ReadFromJsonAsync<ExercicioResponse>();
        Assert.NotNull(criado);
        Assert.True(criado.Id > 0);
        Assert.Equal("Supino reto", criado.Nome);
        Assert.Equal("Barra", criado.Descricao);
        Assert.Equal("Peito", criado.GrupoMuscular);
        Assert.EndsWith($"{Rota}/{criado.Id}", resposta.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Post_com_nome_invalido_responde_400_apontando_o_campo()
    {
        var client = await factory.CriarClienteAutenticadoAsync();

        var resposta = await client.PostAsJsonAsync(Rota,
            new ExercicioRequest { Nome = "S", GrupoMuscular = "Peito" });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        var erros = await ErrosDeValidacaoAsync(resposta);
        Assert.True(erros.TryGetProperty("Nome", out _));
    }

    [Fact]
    public async Task Post_com_grupo_invalido_responde_400_apontando_o_campo()
    {
        var client = await factory.CriarClienteAutenticadoAsync();

        var resposta = await client.PostAsJsonAsync(Rota,
            new ExercicioRequest { Nome = "Elevação", GrupoMuscular = "Gluteos" });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        var erros = await ErrosDeValidacaoAsync(resposta);
        Assert.True(erros.TryGetProperty("GrupoMuscular", out _));
    }

    // ---------- Listar e obter ----------

    [Fact]
    public async Task Get_lista_apenas_exercicios_da_usuaria()
    {
        var ana = await factory.CriarClienteAutenticadoAsync();
        var bia = await factory.CriarClienteAutenticadoAsync();
        await CriarExercicioAsync(ana, "Supino");
        await CriarExercicioAsync(ana, "Crucifixo");
        await CriarExercicioAsync(bia, "Agachamento");

        var resposta = await ana.GetAsync(Rota);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var lista = await resposta.Content.ReadFromJsonAsync<List<ExercicioResponse>>();
        Assert.NotNull(lista);
        Assert.Equal(2, lista.Count);
        Assert.DoesNotContain(lista, e => e.Nome == "Agachamento");
    }

    [Fact]
    public async Task Get_por_id_responde_200_com_dados()
    {
        var client = await factory.CriarClienteAutenticadoAsync();
        var criado = await CriarExercicioAsync(client);

        var resposta = await client.GetAsync($"{Rota}/{criado.Id}");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Equal(criado, await resposta.Content.ReadFromJsonAsync<ExercicioResponse>());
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
    public async Task Exercicio_de_outra_usuaria_responde_404_em_get_put_e_delete()
    {
        var ana = await factory.CriarClienteAutenticadoAsync();
        var bia = await factory.CriarClienteAutenticadoAsync();
        var daAna = await CriarExercicioAsync(ana);
        var url = $"{Rota}/{daAna.Id}";

        var get = await bia.GetAsync(url);
        var put = await bia.PutAsJsonAsync(url, new ExercicioRequest { Nome = "Hackeado", GrupoMuscular = "Outro" });
        var delete = await bia.DeleteAsync(url);

        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, put.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, delete.StatusCode);

        // O exercício da Ana continua intacto.
        var original = await ana.GetFromJsonAsync<ExercicioResponse>(url);
        Assert.Equal(daAna, original);
    }

    // ---------- Atualizar ----------

    [Fact]
    public async Task Put_valido_responde_200_com_dados_alterados()
    {
        var client = await factory.CriarClienteAutenticadoAsync();
        var criado = await CriarExercicioAsync(client);

        var resposta = await client.PutAsJsonAsync($"{Rota}/{criado.Id}",
            new ExercicioRequest { Nome = "Supino inclinado", Descricao = "30 graus", GrupoMuscular = "Peito" });

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var atualizado = await resposta.Content.ReadFromJsonAsync<ExercicioResponse>();
        Assert.Equal(new ExercicioResponse(criado.Id, "Supino inclinado", "30 graus", "Peito"), atualizado);
    }

    // ---------- Excluir ----------

    [Fact]
    public async Task Delete_sem_uso_responde_204_e_exercicio_some()
    {
        var client = await factory.CriarClienteAutenticadoAsync();
        var criado = await CriarExercicioAsync(client);

        var resposta = await client.DeleteAsync($"{Rota}/{criado.Id}");

        Assert.Equal(HttpStatusCode.NoContent, resposta.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"{Rota}/{criado.Id}")).StatusCode);
    }

    [Fact]
    public async Task Delete_em_uso_responde_409_com_mensagem_e_nao_exclui()
    {
        var client = await factory.CriarClienteAutenticadoAsync();
        var criado = await CriarExercicioAsync(client);
        ColocarEmTreino(criado.Id);

        var resposta = await client.DeleteAsync($"{Rota}/{criado.Id}");

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);

        var problema = await resposta.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Contains("Não é possível excluí-lo enquanto estiver em uso",
            problema.GetProperty("title").GetString());

        Assert.Equal(HttpStatusCode.OK,
            (await client.GetAsync($"{Rota}/{criado.Id}")).StatusCode);
    }

    [Fact]
    public async Task Delete_com_historico_responde_409_e_preserva_registros()
    {
        var client = await factory.CriarClienteAutenticadoAsync();
        var exercicio = await CriarExercicioAsync(client);

        // Cria um treino com o exercício.
        var respostaTreino = await client.PostAsJsonAsync("/api/treinos", new
        {
            nome = "Treino A",
            observacoes = "Teste de preservação do histórico",
            series = new[]
            {
                new
                {
                    exercicioId = exercicio.Id,
                    ordem = 1,
                    repeticoesAlvo = 10,
                    cargaSugeridaKg = 40
                }
            }
        });

        Assert.Equal(HttpStatusCode.Created, respostaTreino.StatusCode);

        var treino = await respostaTreino.Content
            .ReadFromJsonAsync<JsonElement>();

        var treinoId = treino.GetProperty("id").GetInt32();

        var treinoItemId = treino.GetProperty("series")[0]
            .GetProperty("id").GetInt32();

        // Registra uma sessão executada.
        var respostaSessao = await client.PostAsJsonAsync("/api/sessoes", new
        {
            treinoId,
            series = new[]
            {
                new
                {
                    treinoItemId,
                    cargaKg = 45,
                    repeticoesRealizadas = 10
                }
            }
        });

        Assert.Equal(HttpStatusCode.Created, respostaSessao.StatusCode);

        var sessao = await respostaSessao.Content
            .ReadFromJsonAsync<SessaoResponse>();

        Assert.NotNull(sessao);

        // Exclui o planejamento, preservando a sessão.
        var exclusaoTreino = await client.DeleteAsync(
            $"/api/treinos/{treinoId}");

        Assert.Equal(HttpStatusCode.NoContent, exclusaoTreino.StatusCode);

        // O exercício ainda possui histórico e não pode ser excluído.
        var exclusaoExercicio = await client.DeleteAsync(
            $"{Rota}/{exercicio.Id}");

        Assert.Equal(HttpStatusCode.Conflict, exclusaoExercicio.StatusCode);

        var problema = await exclusaoExercicio.Content
            .ReadFromJsonAsync<JsonElement>();

        Assert.Contains("histórico de execução",
            problema.GetProperty("title").GetString());

        // Confirma que o exercício continua disponível.
        var respostaExercicio = await client.GetAsync(
            $"{Rota}/{exercicio.Id}");

        Assert.Equal(HttpStatusCode.OK, respostaExercicio.StatusCode);

        // Confirma que a sessão e seus registros foram preservados.
        var sessaoPreservada = await client.GetFromJsonAsync<SessaoResponse>(
            $"/api/sessoes/{sessao.Id}");

        Assert.NotNull(sessaoPreservada);
        Assert.Null(sessaoPreservada.TreinoId);

        var registro = Assert.Single(sessaoPreservada.Series);

        Assert.Equal(exercicio.Id, registro.ExercicioId);
        Assert.Equal(45d, registro.CargaKg);
        Assert.Equal(10, registro.RepeticoesRealizadas);

        // Confirma que a maior carga continua disponível.
        var maiorCarga = await client.GetFromJsonAsync<MaiorCargaResponse>(
            $"{Rota}/{exercicio.Id}/maior-carga");

        Assert.NotNull(maiorCarga);
        Assert.True(maiorCarga.PossuiRegistro);
        Assert.Equal(45d, maiorCarga.CargaKg);
    }
}