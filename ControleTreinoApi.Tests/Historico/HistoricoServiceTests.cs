using ControleTreinoApi.Dtos;
using ControleTreinoApi.Exceptions;
using ControleTreinoApi.Models;
using ControleTreinoApi.Services;
using ControleTreinoApi.Tests.Fakes;
using Xunit;

namespace ControleTreinoApi.Tests.Historico;

[Trait("Category", "Unit")]
public class HistoricoServiceTests
{
    private const int Ana = 1;
    private const int Bia = 2;

    private readonly FakeHistoricoRepository _repository = new();
    private readonly HistoricoService _service;

    public HistoricoServiceTests()
    {
        _service = new HistoricoService(_repository);
    }

    private static HistoricoAgrupadoRequest CriarRequest(
        DateOnly inicio,
        DateOnly fim,
        string agrupamento = "semana")
    {
        return new HistoricoAgrupadoRequest
        {
            Inicio = inicio,
            Fim = fim,
            Agrupamento = agrupamento
        };
    }

    private void AdicionarRegistro(
        int sessaoId,
        DateTime dataHora,
        double carga,
        int numeroSerie = 1,
        int usuarioId = Ana,
        int repeticoes = 10)
    {
        var sessao = new Sessao
        {
            Id = sessaoId,
            UsuarioId = usuarioId,
            DataHora = dataHora
        };

        var exercicio = new Exercicio
        {
            Id = usuarioId,
            UsuarioId = usuarioId,
            Nome = "Supino",
            Descricao = "Exercício para musculatura peitoral",
            GrupoMuscular = "Peito"
        };

        _repository.Registros.Add(new RegistroSerieExecutada
        {
            Id = _repository.Registros.Count + 1,
            SessaoId = sessaoId,
            Sessao = sessao,
            ExercicioId = exercicio.Id,
            Exercicio = exercicio,
            NumeroSerie = numeroSerie,
            CargaKg = carga,
            RepeticoesRealizadas = repeticoes
        });
    }

    [Fact]
    public async Task Listar_sem_data_inicial_lanca_validacao()
    {
        var request = new HistoricoRequest
        {
            Fim = new DateOnly(2026, 11, 30)
        };

        var erro = await Assert.ThrowsAsync<ValidacaoException>(
            () => _service.ListarRegistrosAsync(request, Ana));

        Assert.Equal("Inicio", erro.Campo);
        Assert.False(_repository.ListarFoiChamado);
    }

    [Fact]
    public async Task Listar_sem_data_final_lanca_validacao()
    {
        var request = new HistoricoRequest
        {
            Inicio = new DateOnly(2026, 11, 1)
        };

        var erro = await Assert.ThrowsAsync<ValidacaoException>(
            () => _service.ListarRegistrosAsync(request, Ana));

        Assert.Equal("Fim", erro.Campo);
        Assert.False(_repository.ListarFoiChamado);
    }

    [Fact]
    public async Task Listar_com_data_final_anterior_lanca_validacao()
    {
        var request = new HistoricoRequest
        {
            Inicio = new DateOnly(2026, 11, 30),
            Fim = new DateOnly(2026, 11, 1)
        };

        var erro = await Assert.ThrowsAsync<ValidacaoException>(
            () => _service.ListarRegistrosAsync(request, Ana));

        Assert.Equal("Fim", erro.Campo);
        Assert.False(_repository.ListarFoiChamado);
    }

    [Fact]
    public async Task Listar_com_data_final_maxima_lanca_validacao()
    {
        var request = new HistoricoRequest
        {
            Inicio = new DateOnly(9999, 12, 30),
            Fim = DateOnly.MaxValue
        };

        var erro = await Assert.ThrowsAsync<ValidacaoException>(
            () => _service.ListarRegistrosAsync(request, Ana));

        Assert.Equal("Fim", erro.Campo);
        Assert.Equal(
            "A data final informada excede o limite permitido.",
            erro.Message);

        Assert.False(_repository.ListarFoiChamado);
    }

    [Theory]
    [InlineData("semana")]
    [InlineData("mes")]
    public async Task Agrupar_com_data_final_maxima_lanca_validacao(
        string agrupamento)
    {
        var request = CriarRequest(
            new DateOnly(9999, 12, 30),
            DateOnly.MaxValue,
            agrupamento);

        var erro = await Assert.ThrowsAsync<ValidacaoException>(
            () => _service.ListarHistoricoAsync(request, Ana));

        Assert.Equal("Fim", erro.Campo);
        Assert.False(_repository.ListarFoiChamado);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("dia")]
    [InlineData("ano")]
    public async Task Agrupamento_invalido_lanca_validacao(
        string? agrupamento)
    {
        var request = new HistoricoAgrupadoRequest
        {
            Inicio = new DateOnly(2026, 11, 1),
            Fim = new DateOnly(2026, 11, 30),
            Agrupamento = agrupamento
        };

        var erro = await Assert.ThrowsAsync<ValidacaoException>(
            () => _service.ListarHistoricoAsync(request, Ana));

        Assert.Equal("Agrupamento", erro.Campo);
        Assert.False(_repository.ListarFoiChamado);
    }

    [Theory]
    [InlineData("SEMANA", "semana")]
    [InlineData(" semana ", "semana")]
    [InlineData("MÊS", "mes")]
    [InlineData(" mês ", "mes")]
    public async Task Agrupamento_aceita_maiusculas_e_acentos(
        string entrada,
        string esperado)
    {
        var request = CriarRequest(
            new DateOnly(2026, 11, 1),
            new DateOnly(2026, 11, 30),
            entrada);

        var resposta = await _service.ListarHistoricoAsync(
            request, Ana);

        Assert.Equal(esperado, resposta.Agrupamento);
    }

    [Fact]
    public async Task Agrupar_por_semana_separa_domingo_e_segunda()
    {
        // Domingo, 01/11, às 23h59 em Brasília.
        AdicionarRegistro(
            1,
            new DateTime(2026, 11, 2, 2, 59, 0, DateTimeKind.Utc),
            40);

        // Segunda-feira, 02/11, à meia-noite em Brasília.
        AdicionarRegistro(
            2,
            new DateTime(2026, 11, 2, 3, 0, 0, DateTimeKind.Utc),
            50);

        var request = CriarRequest(
            new DateOnly(2026, 11, 1),
            new DateOnly(2026, 11, 8));

        var resposta = await _service.ListarHistoricoAsync(
            request, Ana);

        Assert.Collection(
            resposta.Periodos,
            semanaAtual =>
            {
                Assert.Equal(
                    new DateOnly(2026, 11, 2),
                    semanaAtual.Inicio);

                Assert.Equal(
                    new DateOnly(2026, 11, 8),
                    semanaAtual.Fim);

                Assert.Equal(1, semanaAtual.QuantidadeSessoes);
                Assert.NotNull(semanaAtual.MaiorCarga);
                Assert.Equal(50d, semanaAtual.MaiorCarga!.CargaKg);
            },
            semanaAnterior =>
            {
                Assert.Equal(
                    new DateOnly(2026, 11, 1),
                    semanaAnterior.Inicio);

                Assert.Equal(
                    new DateOnly(2026, 11, 1),
                    semanaAnterior.Fim);

                Assert.Equal(1, semanaAnterior.QuantidadeSessoes);
                Assert.NotNull(semanaAnterior.MaiorCarga);
                Assert.Equal(40d, semanaAnterior.MaiorCarga!.CargaKg);
            });
    }

    [Fact]
    public async Task Agrupar_por_mes_separa_virada_de_mes()
    {
        // 30/11, às 23h59 em Brasília.
        AdicionarRegistro(
            1,
            new DateTime(2026, 12, 1, 2, 59, 0, DateTimeKind.Utc),
            40);

        // 01/12, à meia-noite em Brasília.
        AdicionarRegistro(
            2,
            new DateTime(2026, 12, 1, 3, 0, 0, DateTimeKind.Utc),
            60);

        var request = CriarRequest(
            new DateOnly(2026, 11, 1),
            new DateOnly(2026, 12, 31),
            "mes");

        var resposta = await _service.ListarHistoricoAsync(
            request, Ana);

        Assert.Collection(
            resposta.Periodos,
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

    [Theory]
    [InlineData(2024, 29)]
    [InlineData(2026, 28)]
    public async Task Agrupar_fevereiro_respeita_ultimo_dia_do_mes(
        int ano,
        int ultimoDia)
    {
        var request = CriarRequest(
            new DateOnly(ano, 2, 1),
            new DateOnly(ano, 3, 1),
            "mes");

        var resposta = await _service.ListarHistoricoAsync(
            request, Ana);

        Assert.Equal(2, resposta.Periodos.Count);

        Assert.Equal(
            new DateOnly(ano, 2, ultimoDia),
            resposta.Periodos[1].Fim);
    }

    [Fact]
    public async Task Agrupar_sem_registros_retorna_zero_sessoes_e_carga_nula()
    {
        var request = CriarRequest(
            new DateOnly(2026, 11, 2),
            new DateOnly(2026, 11, 8));

        var resposta = await _service.ListarHistoricoAsync(
            request, Ana);

        var periodo = Assert.Single(resposta.Periodos);

        Assert.Equal(0, periodo.QuantidadeSessoes);
        Assert.Null(periodo.MaiorCarga);
    }

    [Fact]
    public async Task Agrupar_conta_sessoes_sem_duplicar_series()
    {
        var data = new DateTime(
            2026, 11, 3, 12, 0, 0, DateTimeKind.Utc);

        AdicionarRegistro(1, data, 40, numeroSerie: 1);
        AdicionarRegistro(1, data, 45, numeroSerie: 2);
        AdicionarRegistro(2, data.AddDays(1), 50);

        var request = CriarRequest(
            new DateOnly(2026, 11, 2),
            new DateOnly(2026, 11, 8));

        var resposta = await _service.ListarHistoricoAsync(
            request, Ana);

        var periodo = Assert.Single(resposta.Periodos);

        Assert.Equal(2, periodo.QuantidadeSessoes);
        Assert.NotNull(periodo.MaiorCarga);
        Assert.Equal(50d, periodo.MaiorCarga!.CargaKg);
        Assert.Equal("Supino", periodo.MaiorCarga.Exercicio);
        Assert.Equal(data.AddDays(1), periodo.MaiorCarga.DataHora);
    }

    [Fact]
    public async Task Agrupar_considera_carga_zero_quando_executada()
    {
        AdicionarRegistro(
            1,
            new DateTime(2026, 11, 3, 12, 0, 0, DateTimeKind.Utc),
            0);

        var request = CriarRequest(
            new DateOnly(2026, 11, 2),
            new DateOnly(2026, 11, 8));

        var resposta = await _service.ListarHistoricoAsync(
            request, Ana);

        var periodo = Assert.Single(resposta.Periodos);

        Assert.Equal(1, periodo.QuantidadeSessoes);
        Assert.NotNull(periodo.MaiorCarga);
        Assert.Equal(0d, periodo.MaiorCarga!.CargaKg);
    }

    [Fact]
    public async Task Agrupar_respeita_limites_do_intervalo_solicitado()
    {
        var request = CriarRequest(
            new DateOnly(2026, 11, 4),
            new DateOnly(2026, 11, 10));

        var resposta = await _service.ListarHistoricoAsync(
            request, Ana);

        Assert.Collection(
            resposta.Periodos,
            ultimo =>
            {
                Assert.Equal(
                    new DateOnly(2026, 11, 9), ultimo.Inicio);

                Assert.Equal(
                    new DateOnly(2026, 11, 10), ultimo.Fim);
            },
            primeiro =>
            {
                Assert.Equal(
                    new DateOnly(2026, 11, 4), primeiro.Inicio);

                Assert.Equal(
                    new DateOnly(2026, 11, 8), primeiro.Fim);
            });
    }

    [Fact]
    public async Task Listar_converte_intervalo_de_brasilia_para_utc()
    {
        var request = new HistoricoRequest
        {
            Inicio = new DateOnly(2026, 11, 1),
            Fim = new DateOnly(2026, 11, 30)
        };

        await _service.ListarRegistrosAsync(request, Ana);

        Assert.True(_repository.ListarFoiChamado);
        Assert.Equal(Ana, _repository.UsuarioIdConsultado);

        Assert.Equal(
            new DateTime(2026, 11, 1, 3, 0, 0, DateTimeKind.Utc),
            _repository.InicioUtcConsultado);

        Assert.Equal(
            new DateTime(2026, 12, 1, 3, 0, 0, DateTimeKind.Utc),
            _repository.FimExclusivoUtcConsultado);

        Assert.Equal(
            DateTimeKind.Utc,
            _repository.InicioUtcConsultado!.Value.Kind);

        Assert.Equal(
            DateTimeKind.Utc,
            _repository.FimExclusivoUtcConsultado!.Value.Kind);
    }

    [Fact]
    public async Task Listar_retorna_registros_do_mais_recente_para_o_mais_antigo()
    {
        var data = new DateTime(
            2026, 11, 3, 12, 0, 0, DateTimeKind.Utc);

        AdicionarRegistro(1, data, 40);
        AdicionarRegistro(2, data.AddDays(1), 60);
        AdicionarRegistro(3, data.AddDays(2), 50);

        var request = new HistoricoRequest
        {
            Inicio = new DateOnly(2026, 11, 1),
            Fim = new DateOnly(2026, 11, 30)
        };

        var resposta = await _service.ListarRegistrosAsync(
            request, Ana);

        Assert.Equal(
            new[] { 50d, 60d, 40d },
            resposta.Select(r => r.CargaKg).ToArray());
    }

    [Fact]
    public async Task Listar_retorna_apenas_registros_da_usuaria()
    {
        var data = new DateTime(
            2026, 11, 3, 12, 0, 0, DateTimeKind.Utc);

        AdicionarRegistro(1, data, 40, usuarioId: Ana);
        AdicionarRegistro(2, data, 90, usuarioId: Bia);

        var request = new HistoricoRequest
        {
            Inicio = new DateOnly(2026, 11, 1),
            Fim = new DateOnly(2026, 11, 30)
        };

        var resposta = await _service.ListarRegistrosAsync(
            request, Ana);

        var registro = Assert.Single(resposta);

        Assert.Equal(40d, registro.CargaKg);
        Assert.Equal(Ana, _repository.UsuarioIdConsultado);
    }

    [Theory]
    [InlineData("semana")]
    [InlineData("mes")]
    public async Task Agrupar_proximo_ao_limite_de_datas_nao_lanca_excecao(
        string agrupamento)
    {
        var request = CriarRequest(
            new DateOnly(9999, 12, 28),
            new DateOnly(9999, 12, 30),
            agrupamento);

        var resposta = await _service.ListarHistoricoAsync(
            request, Ana);

        var periodo = Assert.Single(resposta.Periodos);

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