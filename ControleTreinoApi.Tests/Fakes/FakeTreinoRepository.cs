using ControleTreinoApi.Models;
using ControleTreinoApi.Repositories;

namespace ControleTreinoApi.Tests.Fakes;

// Repositório em memória: buscas filtram pela usuária, como no real.
public class FakeTreinoRepository : ITreinoRepository
{
    private readonly List<Treino> _treinos = [];
    private readonly List<TreinoItem> _itens = [];
    private int _proximoTreinoId = 1;
    private int _proximoItemId = 1;

    public bool DeleteFoiChamado { get; private set; }
    public int TotalDeTreinos => _treinos.Count;
    public int TotalDeItens => _itens.Count;

    public Task<List<Treino>> GetAllAsync(int usuarioId) =>
        Task.FromResult(_treinos.Where(t => t.UsuarioId == usuarioId).ToList());

    public Task<Treino?> GetByIdAsync(int id, int usuarioId) =>
        Task.FromResult(_treinos.FirstOrDefault(t => t.Id == id && t.UsuarioId == usuarioId));

    public Task<List<TreinoItem>> GetItensAsync(List<int> treinoIds) =>
        Task.FromResult(_itens.Where(i => treinoIds.Contains(i.TreinoId)).ToList());

    public Task AddAsync(Treino treino, List<TreinoItem> itens)
    {
        treino.Id = _proximoTreinoId++;
        _treinos.Add(treino);
        GuardarItens(treino, itens);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(Treino treino, List<TreinoItem> novosItens)
    {
        _itens.RemoveAll(i => i.TreinoId == treino.Id);
        GuardarItens(treino, novosItens);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Treino treino)
    {
        DeleteFoiChamado = true;
        _treinos.Remove(treino);
        _itens.RemoveAll(i => i.TreinoId == treino.Id);
        return Task.CompletedTask;
    }

    private void GuardarItens(Treino treino, List<TreinoItem> itens)
    {
        foreach (var item in itens)
        {
            item.Id = _proximoItemId++;
            item.TreinoId = treino.Id;
            _itens.Add(item);
        }
    }
}
