using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ControleTreinoApi.Data;
using ControleTreinoApi.Dtos;
using ControleTreinoApi.Tests.Infra;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ControleTreinoApi.Tests.Historico;

public class HistoricoEndpointTests(ApiFactory factory)
    : IClassFixture<ApiFactory>
{
    private const string Rota = "/api/historico";
    private const string RotaAgrupada = "/api/historico/agrupado";

    private static async Task<TreinoResponse> CriarTreinoAsync(
        HttpClient client)
    {
        var respostaExercicio = await client.PostAsJsonAsync(
            "/api/exercicios",
            new
            {
                nome = "Supino",
                descricao = "Exercício para musculatura peitoral",
                grupoMuscular = "Peito"
            });

        Assert.Equal(
            HttpStatusCode.Created,
            respostaExercicio.StatusCode);

        var exercicio = await respostaExercicio.Content
            .ReadFromJsonAsync<ExercicioResponse>();

        Assert.NotNull(exercicio);

        var respostaTreino = await client.PostAsJsonAsync(
            "/api/treinos",
            new
            {
                nome = "Treino de peito",
                observacoes = "Treino de teste",
                series = new[]
                {
                    new
                    {
                        exercicioId = exercicio.Id,
                        ordem = 1,
                        repeticoesAlvo = 10,
                        cargaSugeridaKg = 100d
                    },
                    new
                    {
                        exercicioId = exercicio.Id,
                        ordem = 2,
                        repeticoesAlvo = 10,
                        cargaSugeridaKg = 120d
                    }
                }
            });

        Assert.Equal(
            HttpStatusCode.Created,
            respostaTreino.StatusCode);

        var treino = await respostaTreino.Content
            .ReadFromJsonAsync<TreinoResponse>();

        Assert.NotNull(treino);

        return treino!;
    }

    private async Task<SessaoResponse> CriarSessaoAsync(
        HttpClient client,
        int treinoId,
        DateTime dataHora,
        params RegistroSerieRequest[] series)
    {
        var resposta = await client.PostAsJsonAsync(
            "/api/sessoes",
            new SessaoRequest
            {
                TreinoId = treinoId,
                Series = series.ToList()
            });

        Assert.Equal(
            HttpStatusCode.Created,
            resposta.StatusCode);

        var sessao = await resposta.Content
            .ReadFromJsonAsync<SessaoResponse>();

        Assert.NotNull(sessao);

        using var scope = factory.Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var sessaoBanco = await context.Sessoes
            .SingleAsync(s => s.Id == sessao!.Id);

        sessaoBanco.DataHora = dataHora;

        await context.SaveChangesAsync();

        return sessao!;
    }

    private static RegistroSerieRequest Serie(
        int treinoItemId,
        double? carga = 40,
        int? repeticoes = 10)
    {
        return new RegistroSerieRequest
        {
            TreinoItemId = treinoItemId,
            CargaKg = carga,
            RepeticoesRealizadas = repeticoes
        };
    }

    private static async Task AssertErroAsync(
        HttpResponseMessage resposta,
        string campo,
        string? mensagem = null)
    {
        Assert.Equal(
            HttpStatusCode.BadRequest,
            resposta.StatusCode);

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

    [Theory]
    [InlineData("/api/historico?inicio=2026-11-01&fim=2026-11-30")]
    [InlineData("/api/historico/agrupado?inicio=2026-11-01&fim=2026-11-30&agrupamento=mes")]
    public async Task Consultar_sem_token_responde_401(
        string rota)
    {
        using var client = factory.CreateClient();

        var resposta = await client.GetAsync(rota);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            resposta.StatusCode);
    }

    [Theory]
    [InlineData("fim=2026-11-30", "Inicio")]
    [InlineData("inicio=2026-11-01", "Fim")]
    [InlineData("inicio=invalido&fim=2026-11-30", "Inicio")]
    [InlineData("inicio=2026-11-30&fim=2026-11-01", "Fim")]
    public async Task Listar_com_datas_invalidas_responde_400(
        string consulta,
        string campo)
    {
        using var client =
            await factory.CriarClienteAutenticadoAsync();

        var resposta = await client.GetAsync(
            $"{Rota}?{consulta}");

        await AssertErroAsync(resposta, campo);
    }

    [Theory]
    [InlineData("")]
    [InlineData("&agrupamento=dia")]
    [InlineData("&agrupamento=ano")]
    public async Task Agrupar_com_tipo_invalido_responde_400(
        string agrupamento)
    {
        using var client =
            await factory.CriarClienteAutenticadoAsync();

        var resposta = await client.GetAsync(
            $"{RotaAgrupada}?inicio=2026-11-01&fim=2026-11-30{agrupamento}");

        await AssertErroAsync(resposta, "Agrupamento");
    }

    [Theory]
    [InlineData("/api/historico?inicio=9999-12-30&fim=9999-12-31")]
    [InlineData("/api/historico/agrupado?inicio=9999-12-30&fim=9999-12-31&agrupamento=semana")]
    [InlineData("/api/historico/agrupado?inicio=9999-12-30&fim=9999-12-31&agrupamento=mes")]
    public async Task Consultar_com_data_final_maxima_responde_400(
        string rota)
    {
        using var client =
            await factory.CriarClienteAutenticadoAsync();

        var resposta = await client.GetAsync(rota);

        await AssertErroAsync(
            resposta,
            "Fim",
            "A data final informada excede o limite permitido.");
    }

    [Fact]
    public async Task Listar_sem_registros_responde_200_com_lista_vazia()
    {
        using var client =
            await factory.CriarClienteAutenticadoAsync();

        var resposta = await client.GetAsync(
            $"{Rota}?inicio=2026-11-01&fim=2026-11-30");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);

        var registros = await resposta.Content
            .ReadFromJsonAsync<List<RegistroHistoricoResponse>>();

        Assert.NotNull(registros);
        Assert.Empty(registros!);
    }

    [Fact]
    public async Task Listar_retorna_apenas_series_executadas()
    {
        using var client =
            await factory.CriarClienteAutenticadoAsync();

        var treino = await CriarTreinoAsync(client);

        await CriarSessaoAsync(
            client,
            treino.Id,
            new DateTime(
                2026, 11, 10, 12, 0, 0,
                DateTimeKind.Utc),
            Serie(treino.Series[0].Id, 40, 8),
            Serie(treino.Series[1].Id, null, null));

        var resposta = await client.GetAsync(
            $"{Rota}?inicio=2026-11-01&fim=2026-11-30");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);

        var registros = await resposta.Content
            .ReadFromJsonAsync<List<RegistroHistoricoResponse>>();

        Assert.NotNull(registros);

        var registro = Assert.Single(registros!);

        Assert.Equal(40d, registro.CargaKg);
        Assert.Equal(8, registro.RepeticoesRealizadas);
        Assert.Equal("Supino", registro.Exercicio);
        Assert.Equal(1, registro.NumeroSerie);
    }

    [Fact]
    public async Task Listar_respeita_inicio_e_fim_no_horario_de_brasilia()
    {
        using var client =
            await factory.CriarClienteAutenticadoAsync();

        var treino = await CriarTreinoAsync(client);
        var itemId = treino.Series[0].Id;

        // Antes do início do intervalo.
        await CriarSessaoAsync(
            client,
            treino.Id,
            new DateTime(
                2026, 11, 1, 2, 59, 0,
                DateTimeKind.Utc),
            Serie(itemId, 10));

        // Exatamente no início do intervalo.
        await CriarSessaoAsync(
            client,
            treino.Id,
            new DateTime(
                2026, 11, 1, 3, 0, 0,
                DateTimeKind.Utc),
            Serie(itemId, 20));

        // Último minuto do intervalo em Brasília.
        await CriarSessaoAsync(
            client,
            treino.Id,
            new DateTime(
                2026, 12, 1, 2, 59, 0,
                DateTimeKind.Utc),
            Serie(itemId, 30));

        // Exatamente no limite exclusivo.
        await CriarSessaoAsync(
            client,
            treino.Id,
            new DateTime(
                2026, 12, 1, 3, 0, 0,
                DateTimeKind.Utc),
            Serie(itemId, 40));

        var resposta = await client.GetAsync(
            $"{Rota}?inicio=2026-11-01&fim=2026-11-30");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);

        var registros = await resposta.Content
            .ReadFromJsonAsync<List<RegistroHistoricoResponse>>();

        Assert.NotNull(registros);

        Assert.Equal(
            new[] { 30d, 20d },
            registros!.Select(r => r.CargaKg).ToArray());
    }

    [Fact]
    public async Task Listar_nao_retorna_registros_de_outra_usuaria()
    {
        using var ana =
            await factory.CriarClienteAutenticadoAsync();

        using var bia =
            await factory.CriarClienteAutenticadoAsync();

        var treinoAna = await CriarTreinoAsync(ana);
        var treinoBia = await CriarTreinoAsync(bia);

        var data = new DateTime(
            2026, 11, 10, 12, 0, 0,
            DateTimeKind.Utc);

        await CriarSessaoAsync(
            ana,
            treinoAna.Id,
            data,
            Serie(treinoAna.Series[0].Id, 40));

        await CriarSessaoAsync(
            bia,
            treinoBia.Id,
            data,
            Serie(treinoBia.Series[0].Id, 90));

        var resposta = await ana.GetAsync(
            $"{Rota}?inicio=2026-11-01&fim=2026-11-30");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);

        var registros = await resposta.Content
            .ReadFromJsonAsync<List<RegistroHistoricoResponse>>();

        Assert.NotNull(registros);

        var registro = Assert.Single(registros!);

        Assert.Equal(40d, registro.CargaKg);
    }

    [Fact]
    public async Task Agrupar_por_semana_separa_domingo_e_segunda()
    {
        using var client =
            await factory.CriarClienteAutenticadoAsync();

        var treino = await CriarTreinoAsync(client);
        var itemId = treino.Series[0].Id;

        await CriarSessaoAsync(
            client,
            treino.Id,
            new DateTime(
                2026, 11, 2, 2, 59, 0,
                DateTimeKind.Utc),
            Serie(itemId, 40));

        await CriarSessaoAsync(
            client,
            treino.Id,
            new DateTime(
                2026, 11, 2, 3, 0, 0,
                DateTimeKind.Utc),
            Serie(itemId, 50));

        var resposta = await client.GetAsync(
            $"{RotaAgrupada}?inicio=2026-11-01&fim=2026-11-08&agrupamento=semana");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);

        var historico = await resposta.Content
            .ReadFromJsonAsync<HistoricoAgrupadoResponse>();

        Assert.NotNull(historico);

        Assert.Equal("semana", historico!.Agrupamento);

        Assert.Collection(
            historico.Periodos,
            atual =>
            {
                Assert.Equal(
                    new DateOnly(2026, 11, 2),
                    atual.Inicio);

                Assert.Equal(
                    new DateOnly(2026, 11, 8),
                    atual.Fim);

                Assert.Equal(1, atual.QuantidadeSessoes);
                Assert.NotNull(atual.MaiorCarga);
                Assert.Equal(50d, atual.MaiorCarga!.CargaKg);
            },
            anterior =>
            {
                Assert.Equal(
                    new DateOnly(2026, 11, 1),
                    anterior.Inicio);

                Assert.Equal(
                    new DateOnly(2026, 11, 1),
                    anterior.Fim);

                Assert.Equal(1, anterior.QuantidadeSessoes);
                Assert.NotNull(anterior.MaiorCarga);
                Assert.Equal(40d, anterior.MaiorCarga!.CargaKg);
            });
    }

    [Fact]
    public async Task Agrupar_por_mes_separa_virada_de_mes()
    {
        using var client =
            await factory.CriarClienteAutenticadoAsync();

        var treino = await CriarTreinoAsync(client);
        var itemId = treino.Series[0].Id;

        await CriarSessaoAsync(
            client,
            treino.Id,
            new DateTime(
                2026, 12, 1, 2, 59, 0,
                DateTimeKind.Utc),
            Serie(itemId, 40));

        await CriarSessaoAsync(
            client,
            treino.Id,
            new DateTime(
                2026, 12, 1, 3, 0, 0,
                DateTimeKind.Utc),
            Serie(itemId, 60));

        var resposta = await client.GetAsync(
            $"{RotaAgrupada}?inicio=2026-11-01&fim=2026-12-31&agrupamento=mes");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);

        var historico = await resposta.Content
            .ReadFromJsonAsync<HistoricoAgrupadoResponse>();

        Assert.NotNull(historico);

        Assert.Equal("mes", historico!.Agrupamento);

        Assert.Collection(
            historico.Periodos,
            dezembro =>
            {
                Assert.Equal(
                    new DateOnly(2026, 12, 1),
                    dezembro.Inicio);

                Assert.Equal(
                    new DateOnly(2026, 12, 31),
                    dezembro.Fim);

                Assert.Equal(1, dezembro.QuantidadeSessoes);
                Assert.NotNull(dezembro.MaiorCarga);
                Assert.Equal(60d, dezembro.MaiorCarga!.CargaKg);
            },
            novembro =>
            {
                Assert.Equal(
                    new DateOnly(2026, 11, 1),
                    novembro.Inicio);

                Assert.Equal(
                    new DateOnly(2026, 11, 30),
                    novembro.Fim);

                Assert.Equal(1, novembro.QuantidadeSessoes);
                Assert.NotNull(novembro.MaiorCarga);
                Assert.Equal(40d, novembro.MaiorCarga!.CargaKg);
            });
    }

    [Fact]
    public async Task Agrupar_conta_sessoes_sem_duplicar_series()
    {
        using var client =
            await factory.CriarClienteAutenticadoAsync();

        var treino = await CriarTreinoAsync(client);

        var data = new DateTime(
            2026, 11, 3, 12, 0, 0,
            DateTimeKind.Utc);

        await CriarSessaoAsync(
            client,
            treino.Id,
            data,
            Serie(treino.Series[0].Id, 40),
            Serie(treino.Series[1].Id, 45));

        await CriarSessaoAsync(
            client,
            treino.Id,
            data.AddDays(1),
            Serie(treino.Series[0].Id, 50));

        var resposta = await client.GetAsync(
            $"{RotaAgrupada}?inicio=2026-11-02&fim=2026-11-08&agrupamento=semana");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);

        var historico = await resposta.Content
            .ReadFromJsonAsync<HistoricoAgrupadoResponse>();

        Assert.NotNull(historico);

        var periodo = Assert.Single(historico!.Periodos);

        Assert.Equal(2, periodo.QuantidadeSessoes);
        Assert.NotNull(periodo.MaiorCarga);
        Assert.Equal(50d, periodo.MaiorCarga!.CargaKg);
        Assert.Equal("Supino", periodo.MaiorCarga.Exercicio);
    }

    [Fact]
    public async Task Agrupar_ignora_sessao_sem_series_executadas()
    {
        using var client =
            await factory.CriarClienteAutenticadoAsync();

        var treino = await CriarTreinoAsync(client);

        await CriarSessaoAsync(
            client,
            treino.Id,
            new DateTime(
                2026, 11, 3, 12, 0, 0,
                DateTimeKind.Utc));

        var resposta = await client.GetAsync(
            $"{RotaAgrupada}?inicio=2026-11-02&fim=2026-11-08&agrupamento=semana");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);

        var historico = await resposta.Content
            .ReadFromJsonAsync<HistoricoAgrupadoResponse>();

        Assert.NotNull(historico);

        var periodo = Assert.Single(historico!.Periodos);

        Assert.Equal(0, periodo.QuantidadeSessoes);
        Assert.Null(periodo.MaiorCarga);
    }

    [Fact]
    public async Task Agrupar_considera_carga_zero_executada()
    {
        using var client =
            await factory.CriarClienteAutenticadoAsync();

        var treino = await CriarTreinoAsync(client);

        await CriarSessaoAsync(
            client,
            treino.Id,
            new DateTime(
                2026, 11, 3, 12, 0, 0,
                DateTimeKind.Utc),
            Serie(treino.Series[0].Id, 0));

        var resposta = await client.GetAsync(
            $"{RotaAgrupada}?inicio=2026-11-02&fim=2026-11-08&agrupamento=semana");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);

        var historico = await resposta.Content
            .ReadFromJsonAsync<HistoricoAgrupadoResponse>();

        Assert.NotNull(historico);

        var periodo = Assert.Single(historico!.Periodos);

        Assert.Equal(1, periodo.QuantidadeSessoes);
        Assert.NotNull(periodo.MaiorCarga);
        Assert.Equal(0d, periodo.MaiorCarga!.CargaKg);
    }

    [Fact]
    public async Task Agrupar_nao_considera_registros_de_outra_usuaria()
    {
        using var ana =
            await factory.CriarClienteAutenticadoAsync();

        using var bia =
            await factory.CriarClienteAutenticadoAsync();

        var treinoAna = await CriarTreinoAsync(ana);
        var treinoBia = await CriarTreinoAsync(bia);

        var data = new DateTime(
            2026, 11, 3, 12, 0, 0,
            DateTimeKind.Utc);

        await CriarSessaoAsync(
            ana,
            treinoAna.Id,
            data,
            Serie(treinoAna.Series[0].Id, 40));

        await CriarSessaoAsync(
            bia,
            treinoBia.Id,
            data,
            Serie(treinoBia.Series[0].Id, 90));

        var resposta = await ana.GetAsync(
            $"{RotaAgrupada}?inicio=2026-11-02&fim=2026-11-08&agrupamento=semana");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);

        var historico = await resposta.Content
            .ReadFromJsonAsync<HistoricoAgrupadoResponse>();

        Assert.NotNull(historico);

        var periodo = Assert.Single(historico!.Periodos);

        Assert.Equal(1, periodo.QuantidadeSessoes);
        Assert.NotNull(periodo.MaiorCarga);
        Assert.Equal(40d, periodo.MaiorCarga!.CargaKg);
    }

    [Theory]
    [InlineData("semana")]
    [InlineData("mes")]
    public async Task Agrupar_proximo_ao_limite_de_datas_responde_200(
        string agrupamento)
    {
        using var client =
            await factory.CriarClienteAutenticadoAsync();

        var resposta = await client.GetAsync(
            $"{RotaAgrupada}?inicio=9999-12-28&fim=9999-12-30&agrupamento={agrupamento}");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);

        var historico = await resposta.Content
            .ReadFromJsonAsync<HistoricoAgrupadoResponse>();

        Assert.NotNull(historico);

        var periodo = Assert.Single(historico!.Periodos);

        Assert.Equal(
            new DateOnly(9999, 12, 28),
            periodo.Inicio);

        Assert.Equal(
            new DateOnly(9999, 12, 30),
            periodo.Fim);

        Assert.Equal(0, periodo.QuantidadeSessoes);
        Assert.Null(periodo.MaiorCarga);
    }
}