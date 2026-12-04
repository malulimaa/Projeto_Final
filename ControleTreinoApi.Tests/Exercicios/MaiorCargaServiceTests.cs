using ControleTreinoApi.Exceptions;
using ControleTreinoApi.Models;
using ControleTreinoApi.Services;
using ControleTreinoApi.Tests.Fakes;
using Xunit;

namespace ControleTreinoApi.Tests.Exercicios;

[Trait("Category", "Unit")]
public class MaiorCargaServiceTests
{
    private readonly FakeExercicioRepository _repository = new();
    private readonly ExercicioService _service;

    public MaiorCargaServiceTests()
    {
        _service = new ExercicioService(_repository);
    }

    [Fact]
    public async Task ObterMaiorCarga_DeveRetornarMaiorCargaRegistrada()
    {
        var exercicio = _repository.Semear("Supino reto", "Peito", 1);

        RegistrarCarga(exercicio.Id, 1, 40, new DateTime(2026, 11, 24));
        RegistrarCarga(exercicio.Id, 1, 45, new DateTime(2026, 11, 26));
        RegistrarCarga(exercicio.Id, 1, 42.5, new DateTime(2026, 11, 28));

        var resultado = await _service.ObterMaiorCargaAsync(exercicio.Id, 1);

        Assert.True(resultado.PossuiRegistro);
        Assert.Equal(45d, resultado.CargaKg);
        Assert.Equal(new DateTime(2026, 11, 26), resultado.DataHora);
        Assert.Null(resultado.Mensagem);
    }

    [Fact]
    public async Task ObterMaiorCarga_SemRegistro_DeveRetornarMensagem()
    {
        var exercicio = _repository.Semear("Agachamento", "Pernas", 1);

        var resultado = await _service.ObterMaiorCargaAsync(exercicio.Id, 1);

        Assert.False(resultado.PossuiRegistro);
        Assert.Null(resultado.CargaKg);
        Assert.Null(resultado.DataHora);
        Assert.Equal(
            "Ainda não há registro de carga para este exercício.",
            resultado.Mensagem);
    }

    [Fact]
    public async Task ObterMaiorCarga_EmCasoDeEmpate_DeveRetornarDataMaisRecente()
    {
        var exercicio = _repository.Semear("Supino reto", "Peito", 1);

        RegistrarCarga(exercicio.Id, 1, 45, new DateTime(2026, 11, 24));
        RegistrarCarga(exercicio.Id, 1, 45, new DateTime(2026, 11, 28));

        var resultado = await _service.ObterMaiorCargaAsync(exercicio.Id, 1);

        Assert.True(resultado.PossuiRegistro);
        Assert.Equal(45d, resultado.CargaKg);
        Assert.Equal(new DateTime(2026, 11, 28), resultado.DataHora);
    }

    [Fact]
    public async Task ObterMaiorCarga_ComCargaZero_DeveConsiderarRegistroValido()
    {
        var exercicio = _repository.Semear("Agachamento", "Pernas", 1);

        RegistrarCarga(exercicio.Id, 1, 0, new DateTime(2026, 11, 28));

        var resultado = await _service.ObterMaiorCargaAsync(exercicio.Id, 1);

        Assert.True(resultado.PossuiRegistro);
        Assert.Equal(0d, resultado.CargaKg);
        Assert.NotNull(resultado.DataHora);
        Assert.Null(resultado.Mensagem);
    }

    [Fact]
    public async Task ObterMaiorCarga_DeOutraUsuaria_DeveLancarExcecao()
    {
        var exercicio = _repository.Semear("Supino reto", "Peito", 2);

        RegistrarCarga(exercicio.Id, 2, 60, new DateTime(2026, 11, 28));

        await Assert.ThrowsAsync<NaoEncontradoException>(
            () => _service.ObterMaiorCargaAsync(exercicio.Id, 1));
    }

    [Fact]
    public async Task ObterMaiorCarga_ExercicioInexistente_DeveLancarExcecao()
    {
        await Assert.ThrowsAsync<NaoEncontradoException>(
            () => _service.ObterMaiorCargaAsync(999, 1));
    }

    [Fact]
    public async Task ObterMaiorCarga_DeveIgnorarRegistrosDeOutrosExercicios()
    {
        var supino = _repository.Semear("Supino reto", "Peito", 1);
        var agachamento = _repository.Semear("Agachamento", "Pernas", 1);

        RegistrarCarga(supino.Id, 1, 45, new DateTime(2026, 11, 24));
        RegistrarCarga(agachamento.Id, 1, 100, new DateTime(2026, 11, 28));

        var resultado = await _service.ObterMaiorCargaAsync(supino.Id, 1);

        Assert.Equal(45d, resultado.CargaKg);
    }

    [Fact]
    public async Task ObterMaiorCarga_DeveRetornarCargaExecutadaEmTreinoPlanejado()
    {
        var exercicio = _repository.Semear("Supino reto", "Peito", 1);

        var treino = new Treino
        {
            Id = 1,
            Nome = "Treino A",
            UsuarioId = 1
        };

        var seriePlanejada = new TreinoItem
        {
            TreinoId = treino.Id,
            Treino = treino,
            ExercicioId = exercicio.Id,
            Exercicio = exercicio,
            Ordem = 1,
            RepeticoesAlvo = 10,
            CargaSugeridaKg = 60
        };

        var dataExecucao = new DateTime(2026, 11, 28);

        var sessao = new Sessao
        {
            Id = 1,
            UsuarioId = 1,
            TreinoId = seriePlanejada.TreinoId,
            Treino = treino,
            DataHora = dataExecucao
        };

        var registro = new RegistroSerieExecutada
        {
            SessaoId = sessao.Id,
            Sessao = sessao,
            ExercicioId = seriePlanejada.ExercicioId,
            Exercicio = exercicio,
            NumeroSerie = 1,
            CargaKg = 40,
            RepeticoesRealizadas = 10
        };

        _repository.SemearRegistro(registro);

        var resultado = await _service.ObterMaiorCargaAsync(exercicio.Id, 1);

        Assert.True(resultado.PossuiRegistro);
        Assert.Equal(40d, resultado.CargaKg);
        Assert.NotEqual(seriePlanejada.CargaSugeridaKg, resultado.CargaKg);
        Assert.Equal(dataExecucao, resultado.DataHora);
        Assert.Null(resultado.Mensagem);
    }

    private void RegistrarCarga(
        int exercicioId,
        int usuarioId,
        double cargaKg,
        DateTime dataHora)
    {
        var sessao = new Sessao
        {
            UsuarioId = usuarioId,
            DataHora = dataHora
        };

        var registro = new RegistroSerieExecutada
        {
            SessaoId = sessao.Id,
            Sessao = sessao,
            ExercicioId = exercicioId,
            NumeroSerie = 1,
            CargaKg = cargaKg,
            RepeticoesRealizadas = 10
        };

        _repository.SemearRegistro(registro);
    }
}
