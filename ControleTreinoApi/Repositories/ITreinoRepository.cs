using ControleTreinoApi.Models;

namespace ControleTreinoApi.Repositories;

public interface ITreinoRepository
{
	Task<List<Treino>> GetAllAsync(int usuarioId);
	Task<Treino?> GetByIdAsync(int id, int usuarioId);
	Task<List<TreinoItem>> GetItensAsync(List<int> treinoIds);
	Task AddAsync(Treino treino, List<TreinoItem> itens);
	Task UpdateAsync(Treino treino, List<TreinoItem> novosItens);
	Task DeleteAsync(Treino treino);
}
