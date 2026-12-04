using ControleTreinoApi.Data;
using ControleTreinoApi.Models;
using Microsoft.EntityFrameworkCore;

namespace ControleTreinoApi.Repositories;

public class TreinoRepository : ITreinoRepository
{
	private readonly AppDbContext _context;

	public TreinoRepository(AppDbContext context)
	{
		_context = context;
	}

	public async Task<List<Treino>> GetAllAsync(int usuarioId)
	{
		return await _context.Treinos
			.AsNoTracking()
			.Where(t => t.UsuarioId == usuarioId)
			.OrderBy(t => t.Nome)
			.ToListAsync();
	}

	// Filtra também pela usuária: treino de outra pessoa volta null ("como se não existisse").
	public async Task<Treino?> GetByIdAsync(int id, int usuarioId)
	{
		return await _context.Treinos
			.FirstOrDefaultAsync(t => t.Id == id && t.UsuarioId == usuarioId);
	}

	// Séries dos treinos informados, já com o exercício carregado, na ordem do treino.
	public async Task<List<TreinoItem>> GetItensAsync(List<int> treinoIds)
	{
		return await _context.TreinoItems
			.AsNoTracking()
			.Include(i => i.Exercicio)
			.Where(i => treinoIds.Contains(i.TreinoId))
			.OrderBy(i => i.TreinoId)
			.ThenBy(i => i.Ordem)
			.ToListAsync();
	}

	// Treino e séries são salvos juntos (um único SaveChanges = uma transação).
	public async Task AddAsync(Treino treino, List<TreinoItem> itens)
	{
		_context.Treinos.Add(treino);
		foreach (var item in itens)
			item.Treino = treino; // o EF preenche o TreinoId ao salvar

		_context.TreinoItems.AddRange(itens);
		await _context.SaveChangesAsync();
	}

	// Troca as séries antigas pelas novas e salva o treino, tudo na mesma transação.
	public async Task UpdateAsync(Treino treino, List<TreinoItem> novosItens)
	{
		await using var transacao = await _context.Database.BeginTransactionAsync();

		var antigos = await _context.TreinoItems
			.Where(i => i.TreinoId == treino.Id)
			.ToListAsync();
		_context.TreinoItems.RemoveRange(antigos);
		await _context.SaveChangesAsync();

		foreach (var item in novosItens)
			item.TreinoId = treino.Id;

		_context.TreinoItems.AddRange(novosItens);
		_context.Treinos.Update(treino);
		await _context.SaveChangesAsync();

		await transacao.CommitAsync();
	}

	// As séries do plano caem em cascata; as sessões já feitas ficam (TreinoId vira null).
	public async Task DeleteAsync(Treino treino)
	{
		_context.Treinos.Remove(treino);
		await _context.SaveChangesAsync();
	}
}
