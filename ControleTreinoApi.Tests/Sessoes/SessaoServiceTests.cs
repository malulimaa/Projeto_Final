
using ControleTreinoApi.Dtos;
using ControleTreinoApi.Exceptions;
using ControleTreinoApi.Services;
using ControleTreinoApi.Tests.Fakes;

namespace ControleTreinoApi.Tests.Sessoes;

[Trait("Category", "Unit")]
public class SessaoServiceTests
{
    private const int Ana = 1;
    private const int Bia = 2;

    private readonly FakeExercicioRepository _exercicios = new();
    private readonly FakeTreinoRepository _treinos = new();
    private readonly FakeSessaoRepository _sessoes = new();

    private readonly TreinoService _treinoService;
    private readonly SessaoService _service;

    public SessaoServiceTests()
    {
        _treinoService = new TreinoService(_treinos, _exercicios);
        _service = new SessaoService(_sessoes, _treinos);
    }

    private async Task<TreinoResponse> CriarTreinoAsync(
        int usuarioId = Ana)
    {
        var supino = _exercicios.Semear(
            "Supino", "Peito", usuarioId);

        return await _treinoService.CriarAsync(
            new TreinoRequest
            {
                Nome = "Treino A",
                Series =
                [
                    new TreinoItemRequest
                    {
                        ExercicioId = supino.Id,
                        Ordem = 1,
                        RepeticoesAlvo = 10,
                        CargaSugeridaKg = 40
                    },
                    new TreinoItemRequest
                    {
                        ExercicioId = supino.Id,
                        Ordem = 2,
                        RepeticoesAlvo = 10,
                        CargaSugeridaKg = 40
                    }
                ]
            },
            usuarioId);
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

    // ---------- Criar sessão ----------

    [Fact]
    public async Task Criar_sessao_sem_registros()
    {
        var treino = await CriarTreinoAsync();

        var sessao = await _service.CriarAsync(
            new SessaoRequest
            {
                TreinoId = treino.Id
            },
            Ana);

        Assert.True(sessao.Id > 0);
        Assert.Equal(treino.Id, sessao.TreinoId);
        Assert.Empty(sessao.Series);
        Assert.True(_sessoes.AddFoiChamado);
        Assert.Empty(_sessoes.Registros);
    }

    [Fact]
    public async Task Criar_sessao_guarda_carga_e_repeticoes_executadas()
    {
        var treino = await CriarTreinoAsync();

        var sessao = await _service.CriarAsync(
            new SessaoRequest
            {
                TreinoId = treino.Id,
                Series =
                [
                    Serie(treino.Series[0].Id, 45, 8),
                    Serie(treino.Series[1].Id, 50, 6)
                ]
            },
            Ana);

        Assert.Equal(2, sessao.Series.Count);

        Assert.Equal(45, sessao.Series[0].CargaKg);
        Assert.Equal(8, sessao.Series[0].RepeticoesRealizadas);

        Assert.Equal(50, sessao.Series[1].CargaKg);
        Assert.Equal(6, sessao.Series[1].RepeticoesRealizadas);

        Assert.Equal(2, _sessoes.Registros.Count);
    }

    [Fact]
    public async Task Criar_ignora_serie_sem_preenchimento()
    {
        var treino = await CriarTreinoAsync();

        var sessao = await _service.CriarAsync(
            new SessaoRequest
            {
                TreinoId = treino.Id,
                Series =
                [
                    Serie(treino.Series[0].Id, 45, 10),
                    Serie(treino.Series[1].Id, null, null)
                ]
            },
            Ana);

        var registro = Assert.Single(sessao.Series);

        Assert.Equal(45, registro.CargaKg);
        Assert.Equal(1, registro.NumeroSerie);

        Assert.Single(_sessoes.Registros);
    }

    [Fact]
    public async Task Criar_aceita_carga_zero_quando_executada()
    {
        var treino = await CriarTreinoAsync();

        var sessao = await _service.CriarAsync(
            new SessaoRequest
            {
                TreinoId = treino.Id,
                Series =
                [
                    Serie(treino.Series[0].Id, 0, 10)
                ]
            },
            Ana);

        var registro = Assert.Single(sessao.Series);

        Assert.Equal(0, registro.CargaKg);
        Assert.Equal(10, registro.RepeticoesRealizadas);

        Assert.Single(_sessoes.Registros);
    }

    // ---------- Validações ----------

    [Theory]
    [InlineData(40.0, null)]
    [InlineData(null, 10)]
    public async Task Criar_com_serie_parcialmente_preenchida_lanca_validacao(
        double? carga,
        int? repeticoes)
    {
        var treino = await CriarTreinoAsync();

        var request = new SessaoRequest
        {
            TreinoId = treino.Id,
            Series =
            [
                Serie(treino.Series[0].Id, carga, repeticoes)
            ]
        };

        await Assert.ThrowsAsync<ValidacaoException>(
            () => _service.CriarAsync(request, Ana));

        Assert.False(_sessoes.AddFoiChamado);
        Assert.Empty(_sessoes.Registros);
    }

    [Theory]
    [InlineData(-1.0)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public async Task Criar_com_carga_invalida_lanca_validacao(
        double carga)
    {
        var treino = await CriarTreinoAsync();

        var request = new SessaoRequest
        {
            TreinoId = treino.Id,
            Series =
            [
                Serie(treino.Series[0].Id, carga, 10)
            ]
        };

        await Assert.ThrowsAsync<ValidacaoException>(
            () => _service.CriarAsync(request, Ana));

        Assert.False(_sessoes.AddFoiChamado);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(101)]
    public async Task Criar_com_repeticoes_invalidas_lanca_validacao(
        int repeticoes)
    {
        var treino = await CriarTreinoAsync();

        var request = new SessaoRequest
        {
            TreinoId = treino.Id,
            Series =
            [
                Serie(treino.Series[0].Id, 40, repeticoes)
            ]
        };

        await Assert.ThrowsAsync<ValidacaoException>(
            () => _service.CriarAsync(request, Ana));

        Assert.False(_sessoes.AddFoiChamado);
    }

    [Fact]
    public async Task Criar_com_serie_de_outro_treino_lanca_validacao()
    {
        var treino = await CriarTreinoAsync();
        var outroTreino = await CriarTreinoAsync();

        var request = new SessaoRequest
        {
            TreinoId = treino.Id,
            Series =
            [
                Serie(outroTreino.Series[0].Id)
            ]
        };

        await Assert.ThrowsAsync<ValidacaoException>(
            () => _service.CriarAsync(request, Ana));

        Assert.False(_sessoes.AddFoiChamado);
    }

    [Fact]
    public async Task Criar_com_serie_duplicada_lanca_validacao()
    {
        var treino = await CriarTreinoAsync();

        var request = new SessaoRequest
        {
            TreinoId = treino.Id,
            Series =
            [
                Serie(treino.Series[0].Id),
                Serie(treino.Series[0].Id)
            ]
        };

        await Assert.ThrowsAsync<ValidacaoException>(
            () => _service.CriarAsync(request, Ana));

        Assert.False(_sessoes.AddFoiChamado);
        Assert.Empty(_sessoes.Registros);
    }

    [Fact]
    public async Task Criar_com_treino_inexistente_lanca_nao_encontrado()
    {
        var request = new SessaoRequest
        {
            TreinoId = 999
        };

        await Assert.ThrowsAsync<NaoEncontradoException>(
            () => _service.CriarAsync(request, Ana));

        Assert.False(_sessoes.AddFoiChamado);
    }

    [Fact]
    public async Task Criar_com_treino_de_outra_usuaria_lanca_nao_encontrado()
    {
        var treino = await CriarTreinoAsync(Bia);

        var request = new SessaoRequest
        {
            TreinoId = treino.Id
        };

        await Assert.ThrowsAsync<NaoEncontradoException>(
            () => _service.CriarAsync(request, Ana));

        Assert.False(_sessoes.AddFoiChamado);
    }

    [Fact]
    public async Task Obter_sessao_inexistente_lanca_nao_encontrado()
    {
        await Assert.ThrowsAsync<NaoEncontradoException>(
            () => _service.ObterAsync(999, Ana));
    }

    // ---------- Registro incremental ----------

    [Fact]
    public async Task Registrar_series_aos_poucos_preserva_registros_anteriores()
    {
        var treino = await CriarTreinoAsync();

        var sessao = await _service.CriarAsync(
            new SessaoRequest
            {
                TreinoId = treino.Id,
                Series =
                [
                    Serie(treino.Series[0].Id, 40, 10)
                ]
            },
            Ana);

        var atualizada = await _service.RegistrarSeriesAsync(
            sessao.Id,
            [
                Serie(treino.Series[1].Id, 45, 8)
            ],
            Ana);

        Assert.Equal(2, atualizada.Series.Count);

        Assert.Equal(40, atualizada.Series[0].CargaKg);
        Assert.Equal(10, atualizada.Series[0].RepeticoesRealizadas);

        Assert.Equal(45, atualizada.Series[1].CargaKg);
        Assert.Equal(8, atualizada.Series[1].RepeticoesRealizadas);

        Assert.True(_sessoes.AddRegistrosFoiChamado);
    }

    [Fact]
    public async Task Registrar_serie_ja_executada_lanca_validacao()
    {
        var treino = await CriarTreinoAsync();

        var sessao = await _service.CriarAsync(
            new SessaoRequest
            {
                TreinoId = treino.Id,
                Series =
                [
                    Serie(treino.Series[0].Id, 40, 10)
                ]
            },
            Ana);

        await Assert.ThrowsAsync<ValidacaoException>(
            () => _service.RegistrarSeriesAsync(
                sessao.Id,
                [
                    Serie(treino.Series[0].Id, 50, 8)
                ],
                Ana));

        Assert.False(_sessoes.AddRegistrosFoiChamado);

        var registro = Assert.Single(_sessoes.Registros);

        Assert.Equal(40, registro.CargaKg);
    }

    // ---------- Validação de séries nulas ----------

    [Fact]
    public async Task Criar_com_lista_de_series_nula_lanca_validacao()
    {
        var treino = await CriarTreinoAsync();

        var request = new SessaoRequest
        {
            TreinoId = treino.Id,
            Series = null!
        };

        await Assert.ThrowsAsync<ValidacaoException>(
            () => _service.CriarAsync(request, Ana));

        Assert.False(_sessoes.AddFoiChamado);
        Assert.Empty(_sessoes.Registros);
    }

    [Fact]
    public async Task Criar_com_elemento_nulo_lanca_validacao()
    {
        var treino = await CriarTreinoAsync();

        var request = new SessaoRequest
        {
            TreinoId = treino.Id,
            Series = [null!]
        };

        await Assert.ThrowsAsync<ValidacaoException>(
            () => _service.CriarAsync(request, Ana));

        Assert.False(_sessoes.AddFoiChamado);
        Assert.Empty(_sessoes.Registros);
    }

    [Fact]
    public async Task Registrar_com_lista_nula_lanca_validacao()
    {
        var treino = await CriarTreinoAsync();

        var sessao = await _service.CriarAsync(
            new SessaoRequest
            {
                TreinoId = treino.Id
            },
            Ana);

        await Assert.ThrowsAsync<ValidacaoException>(
            () => _service.RegistrarSeriesAsync(
                sessao.Id, null!, Ana));

        Assert.False(_sessoes.AddRegistrosFoiChamado);
        Assert.Empty(_sessoes.Registros);
    }

    [Fact]
    public async Task Registrar_com_elemento_nulo_lanca_validacao()
    {
        var treino = await CriarTreinoAsync();

        var sessao = await _service.CriarAsync(
            new SessaoRequest
            {
                TreinoId = treino.Id
            },
            Ana);

        await Assert.ThrowsAsync<ValidacaoException>(
            () => _service.RegistrarSeriesAsync(
                sessao.Id, [null!], Ana));

        Assert.False(_sessoes.AddRegistrosFoiChamado);
        Assert.Empty(_sessoes.Registros);
    }

    // ---------- Validações detalhadas ----------

    [Fact]
    public async Task Criar_valida_lista_nula_antes_de_consultar_treino()
    {
        var request = new SessaoRequest
        {
            TreinoId = 999,
            Series = null!
        };

        var ex = await Assert.ThrowsAsync<ValidacaoException>(
            () => _service.CriarAsync(request, Ana));

        Assert.Equal("Series", ex.Campo);
        Assert.False(_sessoes.AddFoiChamado);
    }

    [Fact]
    public async Task Registrar_valida_lista_nula_antes_de_consultar_sessao()
    {
        var ex = await Assert.ThrowsAsync<ValidacaoException>(
            () => _service.RegistrarSeriesAsync(
                999, null!, Ana));

        Assert.Equal("Series", ex.Campo);
        Assert.False(_sessoes.AddRegistrosFoiChamado);
    }

    [Fact]
    public async Task Criar_identifica_indice_do_elemento_nulo()
    {
        var treino = await CriarTreinoAsync();

        var request = new SessaoRequest
        {
            TreinoId = treino.Id,
            Series =
            [
                Serie(treino.Series[0].Id),
                null!
            ]
        };

        var ex = await Assert.ThrowsAsync<ValidacaoException>(
            () => _service.CriarAsync(request, Ana));

        Assert.Equal("Series[1]", ex.Campo);
        Assert.False(_sessoes.AddFoiChamado);
        Assert.Empty(_sessoes.Registros);
    }

    [Theory]
    [InlineData(null, 10, "Series[0].CargaKg")]
    [InlineData(40.0, null, "Series[0].RepeticoesRealizadas")]
    [InlineData(-1.0, 10, "Series[0].CargaKg")]
    [InlineData(40.0, 101, "Series[0].RepeticoesRealizadas")]
    public async Task Criar_identifica_campo_invalido(
        double? carga,
        int? repeticoes,
        string campoEsperado)
    {
        var treino = await CriarTreinoAsync();

        var request = new SessaoRequest
        {
            TreinoId = treino.Id,
            Series =
            [
                Serie(treino.Series[0].Id, carga, repeticoes)
            ]
        };

        var ex = await Assert.ThrowsAsync<ValidacaoException>(
            () => _service.CriarAsync(request, Ana));

        Assert.Equal(campoEsperado, ex.Campo);
        Assert.False(_sessoes.AddFoiChamado);
    }

    [Fact]
    public async Task Criar_identifica_serie_de_outro_treino()
    {
        var treino = await CriarTreinoAsync();
        var outroTreino = await CriarTreinoAsync();

        var request = new SessaoRequest
        {
            TreinoId = treino.Id,
            Series =
            [
                Serie(treino.Series[0].Id),
                Serie(outroTreino.Series[0].Id)
            ]
        };

        var ex = await Assert.ThrowsAsync<ValidacaoException>(
            () => _service.CriarAsync(request, Ana));

        Assert.Equal("Series[1].TreinoItemId", ex.Campo);
        Assert.False(_sessoes.AddFoiChamado);
        Assert.Empty(_sessoes.Registros);
    }

    [Fact]
    public async Task Criar_identifica_serie_duplicada()
    {
        var treino = await CriarTreinoAsync();

        var request = new SessaoRequest
        {
            TreinoId = treino.Id,
            Series =
            [
                Serie(treino.Series[0].Id),
                Serie(treino.Series[0].Id)
            ]
        };

        var ex = await Assert.ThrowsAsync<ValidacaoException>(
            () => _service.CriarAsync(request, Ana));

        Assert.Equal("Series[1].TreinoItemId", ex.Campo);
        Assert.False(_sessoes.AddFoiChamado);
        Assert.Empty(_sessoes.Registros);
    }

    // ---------- Isolamento entre usuárias ----------

    [Fact]
    public async Task Listar_retorna_apenas_sessoes_da_usuaria()
    {
        var treinoAna = await CriarTreinoAsync(Ana);
        var treinoBia = await CriarTreinoAsync(Bia);

        var sessaoAna = await _service.CriarAsync(
            new SessaoRequest
            {
                TreinoId = treinoAna.Id,
                Series =
                [
                    Serie(treinoAna.Series[0].Id, 40, 10)
                ]
            },
            Ana);

        await _service.CriarAsync(
            new SessaoRequest
            {
                TreinoId = treinoBia.Id,
                Series =
                [
                    Serie(treinoBia.Series[0].Id, 60, 8)
                ]
            },
            Bia);

        var sessoes = await _service.ListarAsync(Ana);

        var sessao = Assert.Single(sessoes);

        Assert.Equal(sessaoAna.Id, sessao.Id);

        var registro = Assert.Single(sessao.Series);

        Assert.Equal(40, registro.CargaKg);
    }

    [Fact]
    public async Task Obter_sessao_de_outra_usuaria_lanca_nao_encontrado()
    {
        var treino = await CriarTreinoAsync(Bia);

        var sessao = await _service.CriarAsync(
            new SessaoRequest
            {
                TreinoId = treino.Id
            },
            Bia);

        await Assert.ThrowsAsync<NaoEncontradoException>(
            () => _service.ObterAsync(sessao.Id, Ana));
    }

    [Fact]
    public async Task Registrar_series_em_sessao_de_outra_usuaria_lanca_nao_encontrado()
    {
        var treino = await CriarTreinoAsync(Bia);

        var sessao = await _service.CriarAsync(
            new SessaoRequest
            {
                TreinoId = treino.Id
            },
            Bia);

        await Assert.ThrowsAsync<NaoEncontradoException>(
            () => _service.RegistrarSeriesAsync(
                sessao.Id,
                [Serie(treino.Series[0].Id)],
                Ana));

        Assert.False(_sessoes.AddRegistrosFoiChamado);
        Assert.Empty(_sessoes.Registros);
    }

    [Fact]
    public async Task Registrar_series_com_treino_excluido_lanca_nao_encontrado()
    {
        var treino = await CriarTreinoAsync();

        var sessao = await _service.CriarAsync(
            new SessaoRequest
            {
                TreinoId = treino.Id
            },
            Ana);

        var sessaoSalva = Assert.Single(_sessoes.Sessoes);

        sessaoSalva.TreinoId = null;

        await Assert.ThrowsAsync<NaoEncontradoException>(
            () => _service.RegistrarSeriesAsync(
                sessao.Id,
                [Serie(treino.Series[0].Id)],
                Ana));

        Assert.False(_sessoes.AddRegistrosFoiChamado);
    }

    // ---------- Limite máximo de carga ----------

    [Theory]
    [InlineData(LimitesDeCarga.MaximoKg - 0.01)]
    [InlineData(LimitesDeCarga.MaximoKg)]
    public async Task Criar_aceita_carga_dentro_do_limite_maximo(
        double carga)
    {
        var treino = await CriarTreinoAsync();

        var sessao = await _service.CriarAsync(
            new SessaoRequest
            {
                TreinoId = treino.Id,
                Series =
                [
                    Serie(treino.Series[0].Id, carga, 10)
                ]
            },
            Ana);

        var registro = Assert.Single(sessao.Series);

        Assert.Equal(carga, registro.CargaKg);
        Assert.True(_sessoes.AddFoiChamado);
        Assert.Single(_sessoes.Registros);
    }

    [Theory]
    [InlineData(LimitesDeCarga.MaximoKg + 0.01)]
    [InlineData(4000000.0)]
    public async Task Criar_rejeita_carga_acima_do_limite_maximo(
        double carga)
    {
        var treino = await CriarTreinoAsync();

        var request = new SessaoRequest
        {
            TreinoId = treino.Id,
            Series =
            [
                Serie(treino.Series[0].Id, carga, 10)
            ]
        };

        var ex = await Assert.ThrowsAsync<ValidacaoException>(
            () => _service.CriarAsync(request, Ana));

        Assert.Equal("Series[0].CargaKg", ex.Campo);
        Assert.False(_sessoes.AddFoiChamado);
        Assert.Empty(_sessoes.Sessoes);
        Assert.Empty(_sessoes.Registros);
    }

    [Fact]
    public async Task Registrar_aceita_carga_no_limite_maximo()
    {
        var treino = await CriarTreinoAsync();

        var sessao = await _service.CriarAsync(
            new SessaoRequest
            {
                TreinoId = treino.Id
            },
            Ana);

        var atualizada = await _service.RegistrarSeriesAsync(
            sessao.Id,
            [
                Serie(
                    treino.Series[0].Id,
                    LimitesDeCarga.MaximoKg,
                    10)
            ],
            Ana);

        var registro = Assert.Single(atualizada.Series);

        Assert.Equal(
            LimitesDeCarga.MaximoKg,
            registro.CargaKg);

        Assert.True(_sessoes.AddRegistrosFoiChamado);
    }

    [Theory]
    [InlineData(LimitesDeCarga.MaximoKg + 0.01)]
    [InlineData(4000000.0)]
    public async Task Registrar_rejeita_carga_acima_do_limite_e_preserva_historico(
        double carga)
    {
        var treino = await CriarTreinoAsync();

        var sessao = await _service.CriarAsync(
            new SessaoRequest
            {
                TreinoId = treino.Id,
                Series =
                [
                    Serie(treino.Series[0].Id, 40, 10)
                ]
            },
            Ana);

        var ex = await Assert.ThrowsAsync<ValidacaoException>(
            () => _service.RegistrarSeriesAsync(
                sessao.Id,
                [
                    Serie(treino.Series[1].Id, carga, 8)
                ],
                Ana));

        Assert.Equal("Series[0].CargaKg", ex.Campo);
        Assert.False(_sessoes.AddRegistrosFoiChamado);

        var registro = Assert.Single(_sessoes.Registros);

        Assert.Equal(40, registro.CargaKg);
        Assert.Equal(10, registro.RepeticoesRealizadas);
    }
    // ---------- Alteração do planejamento ----------

    private async Task<List<int>> AlterarPlanejamentoAsync(
        TreinoResponse treino)
    {
        var itens = await _treinos.GetItensAsync([treino.Id]);

        var novosItens = itens
            .Select(item => new ControleTreinoApi.Models.TreinoItem
            {
                TreinoId = treino.Id,
                ExercicioId = item.ExercicioId,
                Exercicio = item.Exercicio,
                Ordem = item.Ordem,
                RepeticoesAlvo = 12,
                CargaSugeridaKg = 60
            })
            .ToList();

        var treinoSalvo = await _treinos.GetByIdAsync(
            treino.Id, Ana);

        Assert.NotNull(treinoSalvo);

        await _treinos.UpdateAsync(treinoSalvo, novosItens);

        return novosItens
            .OrderBy(item => item.Ordem)
            .Select(item => item.Id)
            .ToList();
    }

    [Fact]
    public async Task Criar_sessao_armazena_identificacao_do_plano()
    {
        var treino = await CriarTreinoAsync();

        await _service.CriarAsync(
            new SessaoRequest
            {
                TreinoId = treino.Id
            },
            Ana);

        var sessao = Assert.Single(_sessoes.Sessoes);

        var identificacaoEsperada = string.Join(",",
            treino.Series
                .Select(s => s.Id)
                .OrderBy(id => id));

        Assert.Equal(
            identificacaoEsperada,
            sessao.IdentificacaoPlanoOriginal);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Registrar_apos_alterar_treino_lanca_validacao(
        bool utilizarItemOriginal)
    {
        var treino = await CriarTreinoAsync();

        var sessao = await _service.CriarAsync(
            new SessaoRequest
            {
                TreinoId = treino.Id,
                Series =
                [
                    Serie(treino.Series[0].Id, 40, 10)
                ]
            },
            Ana);

        var novosItens = await AlterarPlanejamentoAsync(treino);

        var itemId = utilizarItemOriginal
            ? treino.Series[1].Id
            : novosItens[1];

        var ex = await Assert.ThrowsAsync<ValidacaoException>(
            () => _service.RegistrarSeriesAsync(
                sessao.Id,
                [Serie(itemId, 60, 12)],
                Ana));

        Assert.Equal("Series", ex.Campo);

        Assert.Equal(
            "O treino foi alterado após o início desta sessão. Inicie uma nova sessão para registrar novas séries.",
            ex.Message);

        Assert.False(_sessoes.AddRegistrosFoiChamado);

        var historico = await _service.ObterAsync(
            sessao.Id, Ana);

        var registro = Assert.Single(historico.Series);

        Assert.Equal(sessao.Series[0], registro);
        Assert.Equal(40, registro.CargaKg);
        Assert.Equal(10, registro.RepeticoesRealizadas);

        Assert.Single(_sessoes.Registros);
    }

    [Fact]
    public async Task Registrar_apos_alterar_treino_em_sessao_vazia_lanca_validacao()
    {
        var treino = await CriarTreinoAsync();

        var sessao = await _service.CriarAsync(
            new SessaoRequest
            {
                TreinoId = treino.Id
            },
            Ana);

        var novosItens = await AlterarPlanejamentoAsync(treino);

        var ex = await Assert.ThrowsAsync<ValidacaoException>(
            () => _service.RegistrarSeriesAsync(
                sessao.Id,
                [Serie(novosItens[0], 60, 12)],
                Ana));

        Assert.Equal("Series", ex.Campo);

        Assert.Equal(
            "O treino foi alterado após o início desta sessão. Inicie uma nova sessão para registrar novas séries.",
            ex.Message);

        Assert.False(_sessoes.AddRegistrosFoiChamado);
        Assert.Empty(_sessoes.Registros);

        var historico = await _service.ObterAsync(
            sessao.Id, Ana);

        Assert.Empty(historico.Series);
    }

    [Fact]
    public async Task Criar_nova_sessao_apos_alterar_treino_permite_registros()
    {
        var treino = await CriarTreinoAsync();

        var sessaoAnterior = await _service.CriarAsync(
            new SessaoRequest
            {
                TreinoId = treino.Id,
                Series =
                [
                    Serie(treino.Series[0].Id, 40, 10)
                ]
            },
            Ana);

        var novosItens = await AlterarPlanejamentoAsync(treino);

        var novaSessao = await _service.CriarAsync(
            new SessaoRequest
            {
                TreinoId = treino.Id,
                Series =
                [
                    Serie(novosItens[0], 60, 12)
                ]
            },
            Ana);

        var atualizada = await _service.RegistrarSeriesAsync(
            novaSessao.Id,
            [Serie(novosItens[1], 65, 8)],
            Ana);

        Assert.NotEqual(sessaoAnterior.Id, novaSessao.Id);

        Assert.Equal(2, atualizada.Series.Count);

        Assert.Equal(60, atualizada.Series[0].CargaKg);
        Assert.Equal(12, atualizada.Series[0].RepeticoesRealizadas);

        Assert.Equal(65, atualizada.Series[1].CargaKg);
        Assert.Equal(8, atualizada.Series[1].RepeticoesRealizadas);

        var historicoAnterior = await _service.ObterAsync(
            sessaoAnterior.Id, Ana);

        var registroAnterior = Assert.Single(
            historicoAnterior.Series);

        Assert.Equal(sessaoAnterior.Series[0], registroAnterior);

        Assert.Equal(40, registroAnterior.CargaKg);
        Assert.Equal(10, registroAnterior.RepeticoesRealizadas);

        Assert.Equal(2, _sessoes.Sessoes.Count);
        Assert.Equal(3, _sessoes.Registros.Count);
    }

    [Fact]
    public async Task Registrar_em_sessao_sem_identificacao_do_plano_lanca_validacao()
    {
        var treino = await CriarTreinoAsync();

        var sessao = await _service.CriarAsync(
            new SessaoRequest
            {
                TreinoId = treino.Id,
                Series =
                [
                    Serie(treino.Series[0].Id, 40, 10)
                ]
            },
            Ana);

        var sessaoSalva = Assert.Single(_sessoes.Sessoes);

        sessaoSalva.IdentificacaoPlanoOriginal = null;

        var ex = await Assert.ThrowsAsync<ValidacaoException>(
            () => _service.RegistrarSeriesAsync(
                sessao.Id,
                [Serie(treino.Series[1].Id, 45, 8)],
                Ana));

        Assert.Equal("Series", ex.Campo);

        Assert.Equal(
            "Não foi possível identificar o planejamento original desta sessão. Inicie uma nova sessão para registrar novas séries.",
            ex.Message);

        Assert.False(_sessoes.AddRegistrosFoiChamado);

        var historico = await _service.ObterAsync(
            sessao.Id, Ana);

        var registro = Assert.Single(historico.Series);

        Assert.Equal(sessao.Series[0], registro);
        Assert.Equal(40, registro.CargaKg);
        Assert.Equal(10, registro.RepeticoesRealizadas);
    }
}