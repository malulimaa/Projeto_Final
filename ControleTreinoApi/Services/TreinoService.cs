using ControleTreinoApi.Dtos;
using ControleTreinoApi.Exceptions;
using ControleTreinoApi.Models;
using ControleTreinoApi.Repositories;

namespace ControleTreinoApi.Services;

public class TreinoService(ITreinoRepository treinoRepository, IExercicioRepository exercicioRepository)
    : ITreinoService
{
    public async Task<List<TreinoResponse>> ListarAsync(int usuarioId)
    {
        var treinos = await treinoRepository.GetAllAsync(usuarioId);
        var itens = await treinoRepository.GetItensAsync(treinos.Select(t => t.Id).ToList());

        return treinos
            .Select(t => ParaResponse(t, itens.Where(i => i.TreinoId == t.Id)))
            .ToList();
    }

    public async Task<TreinoResponse> ObterAsync(int id, int usuarioId)
    {
        var treino = await ObterDaUsuariaAsync(id, usuarioId);
        var itens = await treinoRepository.GetItensAsync([treino.Id]);
        return ParaResponse(treino, itens);
    }

    public async Task<TreinoResponse> CriarAsync(TreinoRequest request, int usuarioId)
    {
        ValidarOrdemUnica(request.Series);
        var exercicios = await ObterExerciciosDaUsuariaAsync(request.Series, usuarioId);

        var treino = new Treino
        {
            Nome = request.Nome,
            Observacoes = request.Observacoes,
            UsuarioId = usuarioId
        };
        var itens = CriarItens(request.Series, exercicios);

        await treinoRepository.AddAsync(treino, itens);
        return ParaResponse(treino, itens);
    }

    public async Task<TreinoResponse> AtualizarAsync(int id, TreinoRequest request, int usuarioId)
    {
        var treino = await ObterDaUsuariaAsync(id, usuarioId);

        // Valida tudo antes de mexer no treino, para não alterar nada se a entrada for inválida.
        ValidarOrdemUnica(request.Series);
        var exercicios = await ObterExerciciosDaUsuariaAsync(request.Series, usuarioId);

        treino.Nome = request.Nome;
        treino.Observacoes = request.Observacoes;
        var itens = CriarItens(request.Series, exercicios);

        await treinoRepository.UpdateAsync(treino, itens);
        return ParaResponse(treino, itens);
    }

    public async Task ExcluirAsync(int id, int usuarioId)
    {
        var treino = await ObterDaUsuariaAsync(id, usuarioId);
        await treinoRepository.DeleteAsync(treino);
    }

    // Não existe ou é de outra usuária: mesma resposta, "como se não existisse".
    private async Task<Treino> ObterDaUsuariaAsync(int id, int usuarioId)
    {
        return await treinoRepository.GetByIdAsync(id, usuarioId)
            ?? throw new NaoEncontradoException("Treino não encontrado.");
    }

    // A ordem das séries é única dentro do treino.
    private static void ValidarOrdemUnica(List<TreinoItemRequest> series)
    {
        var repetida = series
            .GroupBy(s => s.Ordem)
            .FirstOrDefault(g => g.Count() > 1);

        if (repetida is not null)
            throw new ValidacaoException(nameof(TreinoRequest.Series),
                $"A ordem {repetida.Key} está repetida. A ordem das séries deve ser única dentro do treino.");
    }

    // Todo exercício da série precisa ser da usuária; senão, "não existe" (404).
    private async Task<Dictionary<int, Exercicio>> ObterExerciciosDaUsuariaAsync(
        List<TreinoItemRequest> series, int usuarioId)
    {
        var exercicios = new Dictionary<int, Exercicio>();

        foreach (var exercicioId in series.Select(s => s.ExercicioId).Distinct())
        {
            exercicios[exercicioId] = await exercicioRepository.GetByIdAsync(exercicioId, usuarioId)
                ?? throw new NaoEncontradoException($"Exercício {exercicioId} não encontrado.");
        }

        return exercicios;
    }

    private static List<TreinoItem> CriarItens(
        List<TreinoItemRequest> series, Dictionary<int, Exercicio> exercicios) =>
        series.Select(s => new TreinoItem
        {
            TreinoId = 0, // o repositório preenche ao salvar
            ExercicioId = s.ExercicioId,
            Exercicio = exercicios[s.ExercicioId],
            Ordem = s.Ordem,
            RepeticoesAlvo = s.RepeticoesAlvo,
            CargaSugeridaKg = s.CargaSugeridaKg
        }).ToList();

    private static TreinoResponse ParaResponse(Treino treino, IEnumerable<TreinoItem> itens) =>
        new(treino.Id,
            treino.Nome,
            treino.Observacoes,
            itens.OrderBy(i => i.Ordem)
                 .Select(i => new TreinoItemResponse(
                     i.Id, i.ExercicioId, i.Exercicio!.Nome, i.Ordem, i.RepeticoesAlvo, i.CargaSugeridaKg))
                 .ToList());
}
