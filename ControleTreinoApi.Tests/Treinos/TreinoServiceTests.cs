using ControleTreinoApi.Dtos;
using ControleTreinoApi.Exceptions;
using ControleTreinoApi.Services;
using ControleTreinoApi.Tests.Fakes;

namespace ControleTreinoApi.Tests.Treinos;

[Trait("Category", "Unit")]
public class TreinoServiceTests
{
    private const int Ana = 1;
    private const int Bia = 2;

    private readonly FakeExercicioRepository _exercicios = new();
    private readonly FakeTreinoRepository _treinos = new();
    private readonly TreinoService _service;

    public TreinoServiceTests()
    {
        _service = new TreinoService(_treinos, _exercicios);
    }

    private static TreinoItemRequest Serie(int exercicioId, int ordem, int repeticoes = 10, double carga = 40) =>
        new() { ExercicioId = exercicioId, Ordem = ordem, RepeticoesAlvo = repeticoes, CargaSugeridaKg = carga };

    private static TreinoRequest NovoTreino(string nome, params TreinoItemRequest[] series) =>
        new() { Nome = nome, Observacoes = "obs", Series = [.. series] };

    // ---------- Criar ----------

    [Fact]
    public async Task Criar_treino_do_enunciado_guarda_as_sete_series_em_ordem()
    {
        var supino = _exercicios.Semear("Supino", "Peito", Ana);
        var remada = _exercicios.Semear("Remada", "Costas", Ana);
        var request = NovoTreino("Treino A",
            Serie(supino.Id, 1, 10, 40), Serie(supino.Id, 2, 10, 40),
            Serie(supino.Id, 3, 10, 40), Serie(supino.Id, 4, 10, 40),
            Serie(remada.Id, 5, 12, 30), Serie(remada.Id, 6, 12, 30), Serie(remada.Id, 7, 12, 30));

        var criado = await _service.CriarAsync(request, Ana);

        Assert.True(criado.Id > 0);
        Assert.Equal("Treino A", criado.Nome);
        Assert.Equal(7, criado.Series.Count);
        Assert.Equal(new[] { 1, 2, 3, 4, 5, 6, 7 }, criado.Series.Select(s => s.Ordem));
        Assert.All(criado.Series.Take(4), s => Assert.Equal("Supino", s.ExercicioNome));
        Assert.All(criado.Series.Skip(4), s =>
        {
            Assert.Equal("Remada", s.ExercicioNome);
            Assert.Equal(12, s.RepeticoesAlvo);
            Assert.Equal(30, s.CargaSugeridaKg);
        });
    }

    [Fact]
    public async Task Criar_devolve_as_series_ordenadas_mesmo_enviadas_fora_de_ordem()
    {
        var supino = _exercicios.Semear("Supino", "Peito", Ana);

        var criado = await _service.CriarAsync(
            NovoTreino("Treino A", Serie(supino.Id, 2), Serie(supino.Id, 1)), Ana);

        Assert.Equal(new[] { 1, 2 }, criado.Series.Select(s => s.Ordem));
    }

    [Fact]
    public async Task Criar_com_ordem_repetida_lanca_validacao_apontando_series_e_nao_salva()
    {
        var supino = _exercicios.Semear("Supino", "Peito", Ana);
        var request = NovoTreino("Treino A", Serie(supino.Id, 1), Serie(supino.Id, 1));

        var erro = await Assert.ThrowsAsync<ValidacaoException>(() => _service.CriarAsync(request, Ana));

        Assert.Equal("Series", erro.Campo);
        Assert.Equal(0, _treinos.TotalDeTreinos);
    }

    [Fact]
    public async Task Criar_com_exercicio_de_outra_usuaria_lanca_nao_encontrado_e_nao_salva()
    {
        var daBia = _exercicios.Semear("Agachamento", "Pernas", Bia);
        var request = NovoTreino("Treino A", Serie(daBia.Id, 1));

        await Assert.ThrowsAsync<NaoEncontradoException>(() => _service.CriarAsync(request, Ana));
        Assert.Equal(0, _treinos.TotalDeTreinos);
    }

    [Fact]
    public async Task Criar_com_exercicio_inexistente_lanca_nao_encontrado()
    {
        var request = NovoTreino("Treino A", Serie(999, 1));

        await Assert.ThrowsAsync<NaoEncontradoException>(() => _service.CriarAsync(request, Ana));
    }

    // ---------- Listar e obter ----------

    [Fact]
    public async Task Listar_devolve_apenas_treinos_da_usuaria_com_suas_series()
    {
        var supinoAna = _exercicios.Semear("Supino", "Peito", Ana);
        var agachaBia = _exercicios.Semear("Agachamento", "Pernas", Bia);
        await _service.CriarAsync(NovoTreino("Treino A", Serie(supinoAna.Id, 1), Serie(supinoAna.Id, 2)), Ana);
        await _service.CriarAsync(NovoTreino("Treino da Bia", Serie(agachaBia.Id, 1)), Bia);

        var lista = await _service.ListarAsync(Ana);

        var treino = Assert.Single(lista);
        Assert.Equal("Treino A", treino.Nome);
        Assert.Equal(2, treino.Series.Count);
    }

    [Fact]
    public async Task Obter_devolve_o_treino_com_as_series()
    {
        var supino = _exercicios.Semear("Supino", "Peito", Ana);
        var criado = await _service.CriarAsync(NovoTreino("Treino A", Serie(supino.Id, 1)), Ana);

        var obtido = await _service.ObterAsync(criado.Id, Ana);

        Assert.Equal("Treino A", obtido.Nome);
        Assert.Single(obtido.Series);
    }

    [Fact]
    public async Task Obter_treino_de_outra_usuaria_lanca_nao_encontrado()
    {
        var supino = _exercicios.Semear("Supino", "Peito", Ana);
        var daAna = await _service.CriarAsync(NovoTreino("Treino A", Serie(supino.Id, 1)), Ana);

        await Assert.ThrowsAsync<NaoEncontradoException>(() => _service.ObterAsync(daAna.Id, Bia));
    }

    [Fact]
    public async Task Obter_treino_inexistente_lanca_nao_encontrado()
    {
        await Assert.ThrowsAsync<NaoEncontradoException>(() => _service.ObterAsync(999, Ana));
    }

    // ---------- Atualizar ----------

    [Fact]
    public async Task Atualizar_troca_nome_observacoes_e_series()
    {
        var supino = _exercicios.Semear("Supino", "Peito", Ana);
        var remada = _exercicios.Semear("Remada", "Costas", Ana);
        var criado = await _service.CriarAsync(
            NovoTreino("Treino A", Serie(supino.Id, 1), Serie(supino.Id, 2)), Ana);

        var novo = new TreinoRequest
        {
            Nome = "Treino B",
            Observacoes = "novas observações",
            Series = [Serie(remada.Id, 1, 12, 30)]
        };
        var atualizado = await _service.AtualizarAsync(criado.Id, novo, Ana);

        Assert.Equal("Treino B", atualizado.Nome);
        Assert.Equal("novas observações", atualizado.Observacoes);
        var serie = Assert.Single(atualizado.Series);
        Assert.Equal("Remada", serie.ExercicioNome);
        Assert.Equal(1, _treinos.TotalDeItens);
    }

    [Fact]
    public async Task Atualizar_treino_de_outra_usuaria_lanca_nao_encontrado_e_nao_altera()
    {
        var supino = _exercicios.Semear("Supino", "Peito", Ana);
        var daAna = await _service.CriarAsync(NovoTreino("Treino A", Serie(supino.Id, 1)), Ana);

        await Assert.ThrowsAsync<NaoEncontradoException>(() =>
            _service.AtualizarAsync(daAna.Id, NovoTreino("Hackeado", Serie(supino.Id, 1)), Bia));

        Assert.Equal("Treino A", (await _service.ObterAsync(daAna.Id, Ana)).Nome);
    }

    [Fact]
    public async Task Atualizar_com_ordem_repetida_lanca_validacao_e_nao_altera()
    {
        var supino = _exercicios.Semear("Supino", "Peito", Ana);
        var criado = await _service.CriarAsync(NovoTreino("Treino A", Serie(supino.Id, 1)), Ana);

        await Assert.ThrowsAsync<ValidacaoException>(() =>
            _service.AtualizarAsync(criado.Id, NovoTreino("Alterado", Serie(supino.Id, 1), Serie(supino.Id, 1)), Ana));

        var depois = await _service.ObterAsync(criado.Id, Ana);
        Assert.Equal("Treino A", depois.Nome);
        Assert.Single(depois.Series);
    }

    [Fact]
    public async Task Atualizar_com_exercicio_de_outra_usuaria_lanca_nao_encontrado_e_nao_altera()
    {
        var supino = _exercicios.Semear("Supino", "Peito", Ana);
        var daBia = _exercicios.Semear("Agachamento", "Pernas", Bia);
        var criado = await _service.CriarAsync(NovoTreino("Treino A", Serie(supino.Id, 1)), Ana);

        await Assert.ThrowsAsync<NaoEncontradoException>(() =>
            _service.AtualizarAsync(criado.Id, NovoTreino("Alterado", Serie(daBia.Id, 1)), Ana));

        var depois = await _service.ObterAsync(criado.Id, Ana);
        Assert.Equal("Treino A", depois.Nome);
        Assert.Equal("Supino", Assert.Single(depois.Series).ExercicioNome);
    }

    // ---------- Excluir ----------

    [Fact]
    public async Task Excluir_remove_o_treino_e_suas_series()
    {
        var supino = _exercicios.Semear("Supino", "Peito", Ana);
        var criado = await _service.CriarAsync(
            NovoTreino("Treino A", Serie(supino.Id, 1), Serie(supino.Id, 2)), Ana);

        await _service.ExcluirAsync(criado.Id, Ana);

        Assert.Empty(await _service.ListarAsync(Ana));
        Assert.Equal(0, _treinos.TotalDeItens);
    }

    [Fact]
    public async Task Excluir_treino_de_outra_usuaria_lanca_nao_encontrado_e_nao_remove()
    {
        var supino = _exercicios.Semear("Supino", "Peito", Ana);
        var daAna = await _service.CriarAsync(NovoTreino("Treino A", Serie(supino.Id, 1)), Ana);

        await Assert.ThrowsAsync<NaoEncontradoException>(() => _service.ExcluirAsync(daAna.Id, Bia));

        Assert.False(_treinos.DeleteFoiChamado);
        Assert.Single(await _service.ListarAsync(Ana));
    }
}
