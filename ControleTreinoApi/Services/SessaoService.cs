using ControleTreinoApi.Dtos;
using ControleTreinoApi.Exceptions;
using ControleTreinoApi.Models;
using ControleTreinoApi.Repositories;

namespace ControleTreinoApi.Services;

public class SessaoService(
    ISessaoRepository sessaoRepository,
    ITreinoRepository treinoRepository) : ISessaoService
{
    public async Task<List<SessaoResponse>> ListarAsync(int usuarioId)
    {
        var sessoes = await sessaoRepository.GetAllAsync(usuarioId);

        var registros = await sessaoRepository.GetRegistrosAsync(
            sessoes.Select(s => s.Id).ToList(), usuarioId);

        return sessoes
            .Select(s => ParaResponse(
                s, registros.Where(r => r.SessaoId == s.Id)))
            .ToList();
    }

    public async Task<SessaoResponse> ObterAsync(
        int id, int usuarioId)
    {
        var sessao = await ObterDaUsuariaAsync(id, usuarioId);

        var registros = await sessaoRepository.GetRegistrosAsync(
            [sessao.Id], usuarioId);

        return ParaResponse(sessao, registros);
    }

    public async Task<SessaoResponse> CriarAsync(
        SessaoRequest request, int usuarioId)
    {
        ValidarListaSeries(request.Series);

        if (request.TreinoId is null || request.TreinoId <= 0)
        {
            throw new ValidacaoException(
                nameof(request.TreinoId),
                "Informe um treino válido.");
        }

        var treino = await treinoRepository.GetByIdAsync(
            request.TreinoId.Value, usuarioId)
            ?? throw new NaoEncontradoException(
                "Treino não encontrado.");

        var itens = await treinoRepository.GetItensAsync([treino.Id]);

        var sessao = new Sessao
        {
            UsuarioId = usuarioId,
            TreinoId = treino.Id,
            DataHora = DateTime.UtcNow,
            IdentificacaoPlanoOriginal = IdentificarPlano(itens)
        };

        var registros = CriarRegistros(
            sessao, request.Series, itens, [], usuarioId);

        await sessaoRepository.AddAsync(sessao, registros);

        return await ObterAsync(sessao.Id, usuarioId);
    }

    public async Task<SessaoResponse> RegistrarSeriesAsync(
        int id,
        List<RegistroSerieRequest> series,
        int usuarioId)
    {
        ValidarListaSeries(series);

        var sessao = await ObterDaUsuariaAsync(id, usuarioId);

        if (sessao.TreinoId is null)
        {
            throw new NaoEncontradoException(
                "O treino desta sessão não está mais disponível.");
        }

        var treino = await treinoRepository.GetByIdAsync(
            sessao.TreinoId.Value, usuarioId)
            ?? throw new NaoEncontradoException(
                "Treino não encontrado.");

        var itens = await treinoRepository.GetItensAsync([treino.Id]);

        ValidarPlanoOriginal(sessao, itens);

        var registrosExistentes =
            await sessaoRepository.GetRegistrosAsync(
                [sessao.Id], usuarioId);

        var novosRegistros = CriarRegistros(
            sessao,
            series,
            itens,
            registrosExistentes,
            usuarioId);

        if (novosRegistros.Count > 0)
        {
            await sessaoRepository.AddRegistrosAsync(novosRegistros);
        }

        return await ObterAsync(sessao.Id, usuarioId);
    }

    // Identifica os itens existentes no planejamento.
    private static string IdentificarPlano(
        IEnumerable<TreinoItem> itens)
    {
        return string.Join(",",
            itens.OrderBy(i => i.Id)
                .Select(i => i.Id.ToString(
                    System.Globalization.CultureInfo.InvariantCulture)));
    }

    // Impede novos registros quando o planejamento foi alterado.
    private static void ValidarPlanoOriginal(
        Sessao sessao,
        List<TreinoItem> itens)
    {
        if (sessao.IdentificacaoPlanoOriginal is null)
        {
            throw new ValidacaoException(
                "Series",
                "Não foi possível identificar o planejamento original desta sessão. Inicie uma nova sessão para registrar novas séries.");
        }

        var identificacaoAtual = IdentificarPlano(itens);

        if (!string.Equals(
            sessao.IdentificacaoPlanoOriginal,
            identificacaoAtual,
            StringComparison.Ordinal))
        {
            throw new ValidacaoException(
                "Series",
                "O treino foi alterado após o início desta sessão. Inicie uma nova sessão para registrar novas séries.");
        }
    }

    // Sessão inexistente ou de outra usuária retorna 404.
    private async Task<Sessao> ObterDaUsuariaAsync(
        int id, int usuarioId)
    {
        return await sessaoRepository.GetByIdAsync(id, usuarioId)
            ?? throw new NaoEncontradoException(
                "Sessão não encontrada.");
    }

    // Valida a lista antes de consultar o banco de dados.
    private static void ValidarListaSeries(
        List<RegistroSerieRequest> series)
    {
        if (series is null)
        {
            throw new ValidacaoException(
                "Series",
                "A lista de séries não pode ser nula.");
        }

        for (var indice = 0; indice < series.Count; indice++)
        {
            if (series[indice] is null)
            {
                throw new ValidacaoException(
                    $"Series[{indice}]",
                    "A série informada não pode ser nula.");
            }
        }
    }

    private static List<RegistroSerieExecutada> CriarRegistros(
        Sessao sessao,
        List<RegistroSerieRequest> series,
        List<TreinoItem> itens,
        List<RegistroSerieExecutada> registrosExistentes,
        int usuarioId)
    {
        var registros = new List<RegistroSerieExecutada>();

        var numerosRegistrados = registrosExistentes
            .Select(r => r.NumeroSerie)
            .ToHashSet();

        for (var indice = 0; indice < series.Count; indice++)
        {
            var serie = series[indice];
            var campo = $"Series[{indice}]";

            var item = itens.FirstOrDefault(i =>
                i.Id == serie.TreinoItemId &&
                i.TreinoId == sessao.TreinoId &&
                i.Exercicio != null &&
                i.Exercicio.UsuarioId == usuarioId);

            if (item is null)
            {
                throw new ValidacaoException(
                    $"{campo}.TreinoItemId",
                    "A série informada não pertence ao treino.");
            }

            // Séries não preenchidas não são persistidas.
            if (serie.CargaKg is null &&
                serie.RepeticoesRealizadas is null)
            {
                continue;
            }

            // Não permite registros parcialmente preenchidos.
            if (serie.CargaKg is null)
            {
                throw new ValidacaoException(
                    $"{campo}.CargaKg",
                    "Informe a carga realizada.");
            }

            if (serie.RepeticoesRealizadas is null)
            {
                throw new ValidacaoException(
                    $"{campo}.RepeticoesRealizadas",
                    "Informe as repetições realizadas.");
            }

            // Utiliza o mesmo limite da carga planejada.
            if (!double.IsFinite(serie.CargaKg.Value) ||
                serie.CargaKg.Value < 0 ||
                serie.CargaKg.Value > LimitesDeCarga.MaximoKg)
            {
                throw new ValidacaoException(
                    $"{campo}.CargaKg",
                    $"A carga deve ser um número válido entre 0 e {LimitesDeCarga.MaximoKg} kg.");
            }

            if (serie.RepeticoesRealizadas.Value < 1 ||
                serie.RepeticoesRealizadas.Value > 100)
            {
                throw new ValidacaoException(
                    $"{campo}.RepeticoesRealizadas",
                    "As repetições devem estar entre 1 e 100.");
            }

            if (!numerosRegistrados.Add(item.Ordem))
            {
                throw new ValidacaoException(
                    $"{campo}.TreinoItemId",
                    $"A série {item.Ordem} já foi registrada nesta sessão.");
            }

            registros.Add(new RegistroSerieExecutada
            {
                SessaoId = sessao.Id,
                ExercicioId = item.ExercicioId,
                NumeroSerie = item.Ordem,
                CargaKg = serie.CargaKg.Value,
                RepeticoesRealizadas =
                    serie.RepeticoesRealizadas.Value
            });
        }

        return registros;
    }

    private static SessaoResponse ParaResponse(
        Sessao sessao,
        IEnumerable<RegistroSerieExecutada> registros)
    {
        return new SessaoResponse(
            sessao.Id,
            sessao.TreinoId,
            sessao.DataHora,
            registros
                .OrderBy(r => r.NumeroSerie)
                .Select(r => new RegistroSerieResponse(
                    r.Id,
                    r.ExercicioId,
                    r.Exercicio?.Nome ?? string.Empty,
                    r.NumeroSerie,
                    r.CargaKg,
                    r.RepeticoesRealizadas))
                .ToList());
    }
}