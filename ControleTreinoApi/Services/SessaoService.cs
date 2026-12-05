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
            DataHora = DateTime.UtcNow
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
        var sessao = await ObterDaUsuariaAsync(id, usuarioId);

        if (sessao.TreinoId is null)
        {
            throw new ValidacaoException(
                nameof(series),
                "O treino desta sessão não está mais disponível.");
        }

        var treino = await treinoRepository.GetByIdAsync(
            sessao.TreinoId.Value, usuarioId)
            ?? throw new NaoEncontradoException(
                "Treino não encontrado.");

        var itens = await treinoRepository.GetItensAsync([treino.Id]);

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

    // Sessão inexistente ou de outra usuária retorna 404.
    private async Task<Sessao> ObterDaUsuariaAsync(
        int id, int usuarioId)
    {
        return await sessaoRepository.GetByIdAsync(id, usuarioId)
            ?? throw new NaoEncontradoException(
                "Sessão não encontrada.");
    }

    private static List<RegistroSerieExecutada> CriarRegistros(
        Sessao sessao,
        List<RegistroSerieRequest> series,
        List<TreinoItem> itens,
        List<RegistroSerieExecutada> registrosExistentes,
        int usuarioId)
    {
        // Não permite uma lista de séries nula.
        if (series is null)
        {
            throw new ValidacaoException(
                nameof(series),
                "A lista de séries não pode ser nula.");
        }

        var registros = new List<RegistroSerieExecutada>();

        var numerosRegistrados = registrosExistentes
            .Select(r => r.NumeroSerie)
            .ToHashSet();

        foreach (var serie in series)
        {
            // Não permite elementos nulos na lista de séries.
            if (serie is null)
            {
                throw new ValidacaoException(
                    nameof(series),
                    "A série informada não pode ser nula.");
            }

            var item = itens.FirstOrDefault(i =>
                i.Id == serie.TreinoItemId &&
                i.TreinoId == sessao.TreinoId &&
                i.Exercicio != null &&
                i.Exercicio.UsuarioId == usuarioId);

            if (item is null)
            {
                throw new ValidacaoException(
                    nameof(series),
                    "A série informada não pertence ao treino.");
            }

            // Séries não preenchidas não são persistidas.
            if (serie.CargaKg is null &&
                serie.RepeticoesRealizadas is null)
            {
                continue;
            }

            // Não permite registros parcialmente preenchidos.
            if (serie.CargaKg is null ||
                serie.RepeticoesRealizadas is null)
            {
                throw new ValidacaoException(
                    nameof(series),
                    "Informe a carga e as repetições realizadas.");
            }

            if (!double.IsFinite(serie.CargaKg.Value) ||
                serie.CargaKg.Value < 0)
            {
                throw new ValidacaoException(
                    nameof(serie.CargaKg),
                    "A carga deve ser um número válido maior ou igual a zero.");
            }

            if (serie.RepeticoesRealizadas.Value < 1 ||
                serie.RepeticoesRealizadas.Value > 100)
            {
                throw new ValidacaoException(
                    nameof(serie.RepeticoesRealizadas),
                    "As repetições devem estar entre 1 e 100.");
            }

            if (!numerosRegistrados.Add(item.Ordem))
            {
                throw new ValidacaoException(
                    nameof(series),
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