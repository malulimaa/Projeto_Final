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
    public async Task ObterMaiorCarga_ComRegistro_DeveRetornarCargaEData()
    {
        var exercicio = _repository.Semear("Supino reto", "Peito", 1);
        var dataExecucao = new DateTime(2026, 11, 26);

        RegistrarCarga(exercicio.Id, 1, 45, dataExecucao);

        var resultado = await _service.ObterMaiorCargaAsync(exercicio.Id, 1);

        Assert.Equal(exercicio.Id, resultado.ExercicioId);
        Assert.Equal(exercicio.Nome, resultado.NomeExercicio);
        Assert.True(resultado.PossuiRegistro);
        Assert.Equal(45d, resultado.CargaKg);
        Assert.Equal(dataExecucao, resultado.DataHora);
        Assert.Null(resultado.Mensagem);
    }

    [Fact]
    public async Task ObterMaiorCarga_SemRegistro_DeveRetornarMensagem()
    {
        var exercicio = _repository.Semear("Agachamento", "Pernas", 1);

        var resultado = await _service.ObterMaiorCargaAsync(exercicio.Id, 1);

        Assert.Equal(exercicio.Id, resultado.ExercicioId);
        Assert.Equal(exercicio.Nome, resultado.NomeExercicio);
        Assert.False(resultado.PossuiRegistro);
        Assert.Null(resultado.CargaKg);
        Assert.Null(resultado.DataHora);
        Assert.Equal(
            "Ainda não há registro de carga para este exercício.",
            resultado.Mensagem);
    }

    [Fact]
    public async Task ObterMaiorCarga_ComCargaZero_DeveConsiderarRegistroValido()
    {
        var exercicio = _repository.Semear("Agachamento", "Pernas", 1);
        var dataExecucao = new DateTime(2026, 11, 28);

        RegistrarCarga(exercicio.Id, 1, 0, dataExecucao);

        var resultado = await _service.ObterMaiorCargaAsync(exercicio.Id, 1);

        Assert.True(resultado.PossuiRegistro);
        Assert.Equal(0d, resultado.CargaKg);
        Assert.Equal(dataExecucao, resultado.DataHora);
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
