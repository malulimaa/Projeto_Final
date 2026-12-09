using ControleTreinoApi.Data;
using ControleTreinoApi.Models;
using Microsoft.EntityFrameworkCore;

namespace ControleTreinoApi.Repositories;

public class HistoricoRepository : IHistoricoRepository
{
	private readonly AppDbContext _context;

	public HistoricoRepository(AppDbContext context)
	{
		_context = context;
	}

	public async Task<List<RegistroSerieExecutada>> ListarRegistrosAsync(
		int usuarioId, DateTime inicioUtc, DateTime fimExclusivoUtc)
	{
		// Filtrar por r.Sessao/r.Exercicio no Where não precisa de Include (o EF vira JOIN).
		// O Include serve para o Service ler Sessao.DataHora e Exercicio.Nome depois.
		return await _context.RegistrosSerieExecutadas
			.AsNoTracking() // só leitura: o EF não precisa acompanhar mudanças
			.Include(r => r.Sessao)
			.Include(r => r.Exercicio)
			.Where(r =>
				r.Sessao != null &&
				r.Sessao.UsuarioId == usuarioId &&
				r.Exercicio != null &&
				r.Exercicio.UsuarioId == usuarioId &&
				r.Sessao.DataHora >= inicioUtc &&
				r.Sessao.DataHora < fimExclusivoUtc)
			.OrderByDescending(r => r.Sessao!.DataHora)
			.ThenBy(r => r.SessaoId)
			.ThenBy(r => r.NumeroSerie)
			.ToListAsync(); 
	}
}
