using System.Net;
using System.Net.Http.Json;
using ControleTreinoApi.Data;
using ControleTreinoApi.Dtos;
using ControleTreinoApi.Models;
using ControleTreinoApi.Tests.Infra;
using Microsoft.Extensions.DependencyInjection;

namespace ControleTreinoApi.Tests.Exercicios;

[Trait("Category", "Integration")]
public class MaiorCargaEndpointTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Rota = "/api/exercicios";

    private static async Task<ExercicioResponse> CriarExercicioAsync(
        HttpClient client, string nome = "Supino reto")
    {
        var resposta = await client.PostAsJsonAsync(Rota,
            new ExercicioRequest
            {
                Nome = nome,
                Descricao = "Barra",
                GrupoMuscular = "Peito"
            });

        resposta.EnsureSuccessStatusCode();

        return (await resposta.Content
            .ReadFromJsonAsync<ExercicioResponse>())!;
    }

    // Cria um treino planejado diretamente no banco de testes.
    private int CriarTreinoPlanejado(int exercicioId, double cargaPlanejada)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var exercicio = db.Exercicios.Find(exercicioId)!;

        var treino = new Treino
        {
            Nome = "Treino A",
            UsuarioId = exercicio.UsuarioId
        };

        db.Treinos.Add(treino);
        db.SaveChanges();

        db.TreinoItems.Add(new TreinoItem
        {
            TreinoId = treino.Id,
            ExercicioId = exercicioId,
            Ordem = 1,
            RepeticoesAlvo = 10,
            CargaSugeridaKg = cargaPlanejada
        });

        db.SaveChanges();

        return treino.Id;
    }

    // Registra uma carga efetivamente executada no banco de testes.
    private void RegistrarCarga(
        int exercicioId,
        double cargaKg,
        DateTime dataHora,
        int? treinoId = null,
        int? usuarioSessaoId = null)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var exercicio = db.Exercicios.Find(exercicioId)!;

        var sessao = new Sessao
        {
            UsuarioId = usuarioSessaoId ?? exercicio.UsuarioId,
            TreinoId = treinoId,
            DataHora = dataHora
        };

        db.Sessoes.Add(sessao);
        db.SaveChanges();

        db.RegistrosSerieExecutadas.Add(new RegistroSerieExecutada
        {
            SessaoId = sessao.Id,
            ExercicioId = exercicioId,
            NumeroSerie = 1,
            CargaKg = cargaKg,
            RepeticoesRealizadas = 10
        });

        db.SaveChanges();
    }

    [Fact]
    public async Task Sem_token_responde_401()
    {
        var client = factory.CreateClient();

        var resposta = await client.GetAsync($"{Rota}/1/maior-carga");

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    [Fact]
    public async Task Get_retorna_maior_carga_executada_e_data()
    {
        var client = await factory.CriarClienteAutenticadoAsync();
        var exercicio = await CriarExercicioAsync(client);

        RegistrarCarga(exercicio.Id, 40, new DateTime(2026, 11, 24));
        RegistrarCarga(exercicio.Id, 45, new DateTime(2026, 11, 26));
        RegistrarCarga(exercicio.Id, 42.5, new DateTime(2026, 11, 28));

        var resposta = await client.GetAsync(
            $"{Rota}/{exercicio.Id}/maior-carga");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);

        var resultado = await resposta.Content
            .ReadFromJsonAsync<MaiorCargaResponse>();

        Assert.NotNull(resultado);
        Assert.Equal(exercicio.Id, resultado.ExercicioId);
        Assert.Equal(exercicio.Nome, resultado.NomeExercicio);
        Assert.True(resultado.PossuiRegistro);
        Assert.Equal(45d, resultado.CargaKg);
        Assert.Equal(new DateTime(2026, 11, 26), resultado.DataHora);
        Assert.Null(resultado.Mensagem);
    }

    [Fact]
    public async Task Carga_planejada_maior_nao_deve_ser_considerada()
    {
        var client = await factory.CriarClienteAutenticadoAsync();
        var exercicio = await CriarExercicioAsync(client);

        var treinoId = CriarTreinoPlanejado(exercicio.Id, 60);

        RegistrarCarga(
            exercicio.Id, 40,
            new DateTime(2026, 11, 28), treinoId);

        var resposta = await client.GetAsync(
            $"{Rota}/{exercicio.Id}/maior-carga");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);

        var resultado = await resposta.Content
            .ReadFromJsonAsync<MaiorCargaResponse>();

        Assert.NotNull(resultado);
        Assert.True(resultado.PossuiRegistro);
        Assert.Equal(40d, resultado.CargaKg);
    }

    [Fact]
    public async Task Serie_planejada_sem_execucao_nao_deve_gerar_registro()
    {
        var client = await factory.CriarClienteAutenticadoAsync();
        var exercicio = await CriarExercicioAsync(client);

        CriarTreinoPlanejado(exercicio.Id, 60);

        var resposta = await client.GetAsync(
            $"{Rota}/{exercicio.Id}/maior-carga");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);

        var resultado = await resposta.Content
            .ReadFromJsonAsync<MaiorCargaResponse>();

        Assert.NotNull(resultado);
        Assert.False(resultado.PossuiRegistro);
        Assert.Null(resultado.CargaKg);
        Assert.Null(resultado.DataHora);
        Assert.Equal(
            "Ainda não há registro de carga para este exercício.",
            resultado.Mensagem);
    }

    [Fact]
    public async Task Exercicio_sem_historico_retorna_mensagem()
    {
        var client = await factory.CriarClienteAutenticadoAsync();
        var exercicio = await CriarExercicioAsync(client);

        var resposta = await client.GetAsync(
            $"{Rota}/{exercicio.Id}/maior-carga");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);

        var resultado = await resposta.Content
            .ReadFromJsonAsync<MaiorCargaResponse>();

        Assert.NotNull(resultado);
        Assert.False(resultado.PossuiRegistro);
        Assert.Null(resultado.CargaKg);
        Assert.Null(resultado.DataHora);
        Assert.NotNull(resultado.Mensagem);
    }

    [Fact]
    public async Task Exercicio_de_outra_usuaria_responde_404()
    {
        var ana = await factory.CriarClienteAutenticadoAsync();
        var bia = await factory.CriarClienteAutenticadoAsync();

        var exercicio = await CriarExercicioAsync(ana);

        RegistrarCarga(exercicio.Id, 45, new DateTime(2026, 11, 28));

        var resposta = await bia.GetAsync(
            $"{Rota}/{exercicio.Id}/maior-carga");

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
    }

    [Fact]
    public async Task Exercicio_inexistente_responde_404()
    {
        var client = await factory.CriarClienteAutenticadoAsync();

        var resposta = await client.GetAsync(
            $"{Rota}/999999/maior-carga");

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
    }

    [Fact]
    public async Task Empate_de_carga_retorna_data_mais_recente()
    {
        var client = await factory.CriarClienteAutenticadoAsync();
        var exercicio = await CriarExercicioAsync(client);

        RegistrarCarga(exercicio.Id, 45, new DateTime(2026, 11, 24));
        RegistrarCarga(exercicio.Id, 45, new DateTime(2026, 11, 28));

        var resposta = await client.GetAsync(
            $"{Rota}/{exercicio.Id}/maior-carga");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);

        var resultado = await resposta.Content
            .ReadFromJsonAsync<MaiorCargaResponse>();

        Assert.NotNull(resultado);
        Assert.True(resultado.PossuiRegistro);
        Assert.Equal(45d, resultado.CargaKg);
        Assert.Equal(new DateTime(2026, 11, 28), resultado.DataHora);
    }

    [Fact]
    public async Task Carga_zero_executada_deve_ser_considerada_valida()
    {
        var client = await factory.CriarClienteAutenticadoAsync();
        var exercicio = await CriarExercicioAsync(client);

        RegistrarCarga(exercicio.Id, 0, new DateTime(2026, 11, 28));

        var resposta = await client.GetAsync(
            $"{Rota}/{exercicio.Id}/maior-carga");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);

        var resultado = await resposta.Content
            .ReadFromJsonAsync<MaiorCargaResponse>();

        Assert.NotNull(resultado);
        Assert.True(resultado.PossuiRegistro);
        Assert.Equal(0d, resultado.CargaKg);
        Assert.NotNull(resultado.DataHora);
        Assert.Null(resultado.Mensagem);
    }

    [Fact]
    public async Task Registros_de_outros_exercicios_nao_devem_ser_considerados()
    {
        var client = await factory.CriarClienteAutenticadoAsync();

        var supino = await CriarExercicioAsync(client, "Supino reto");
        var outroExercicio = await CriarExercicioAsync(client, "Supino inclinado");

        RegistrarCarga(supino.Id, 45, new DateTime(2026, 11, 24));
        RegistrarCarga(outroExercicio.Id, 100, new DateTime(2026, 11, 28));

        var resposta = await client.GetAsync(
            $"{Rota}/{supino.Id}/maior-carga");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);

        var resultado = await resposta.Content
            .ReadFromJsonAsync<MaiorCargaResponse>();

        Assert.NotNull(resultado);
        Assert.Equal(supino.Id, resultado.ExercicioId);
        Assert.True(resultado.PossuiRegistro);
        Assert.Equal(45d, resultado.CargaKg);
        Assert.Equal(new DateTime(2026, 11, 24), resultado.DataHora);
    }

    [Fact]
    public async Task Registro_de_sessao_de_outra_usuaria_nao_deve_ser_considerado()
    {
        var ana = await factory.CriarClienteAutenticadoAsync();
        var bia = await factory.CriarClienteAutenticadoAsync();

        var exercicioAna = await CriarExercicioAsync(ana);
        var exercicioBia = await CriarExercicioAsync(bia);

        int usuarioBiaId;

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var exercicio = db.Exercicios.Find(exercicioBia.Id)!;
            usuarioBiaId = exercicio.UsuarioId;
        }

        // Registro válido da Ana.
        RegistrarCarga(
            exercicioAna.Id,
            40,
            new DateTime(2026, 11, 24));

        // Simula um registro inconsistente associado à sessão da Bia.
        RegistrarCarga(
            exercicioAna.Id,
            100,
            new DateTime(2026, 11, 28),
            usuarioSessaoId: usuarioBiaId);

        var resposta = await ana.GetAsync(
            $"{Rota}/{exercicioAna.Id}/maior-carga");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);

        var resultado = await resposta.Content
            .ReadFromJsonAsync<MaiorCargaResponse>();

        Assert.NotNull(resultado);
        Assert.Equal(exercicioAna.Id, resultado.ExercicioId);
        Assert.True(resultado.PossuiRegistro);
        Assert.Equal(40d, resultado.CargaKg);
        Assert.Equal(new DateTime(2026, 11, 24), resultado.DataHora);
        Assert.Null(resultado.Mensagem);
    }
}
