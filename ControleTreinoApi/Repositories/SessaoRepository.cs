using ControleTreinoApi.Data;
using ControleTreinoApi.Models;
using Microsoft.EntityFrameworkCore;

namespace ControleTreinoApi.Repositories;

public class SessaoRepository : ISessaoRepository
{
    private readonly AppDbContext _context;

    public SessaoRepository(AppDbContext context)
    {
        _context = context;
    }

    // Lista somente as sessões da usuária.
    public async Task<List<Sessao>> GetAllAsync(int usuarioId)
    {
        return await _context.Sessoes
            .AsNoTracking()
            .Where(s => s.UsuarioId == usuarioId)
            .OrderByDescending(s => s.DataHora)
            .ThenByDescending(s => s.Id)
            .ToListAsync();
    }

    // Sessão de outra usuária é tratada como inexistente.
    public async Task<Sessao?> GetByIdAsync(
        int id, int usuarioId)
    {
        return await _context.Sessoes
            .AsNoTracking()
            .FirstOrDefaultAsync(s =>
                s.Id == id &&
                s.UsuarioId == usuarioId);
    }

    // Consulta somente os registros executados da usuária.
    public async Task<List<RegistroSerieExecutada>> GetRegistrosAsync(
        List<int> sessaoIds, int usuarioId)
    {
        return await _context.RegistrosSerieExecutadas
            .AsNoTracking()
            .Include(r => r.Exercicio)
            .Where(r =>
                sessaoIds.Contains(r.SessaoId) &&
                r.Sessao != null &&
                r.Sessao.UsuarioId == usuarioId &&
                r.Exercicio != null &&
                r.Exercicio.UsuarioId == usuarioId)
            .OrderBy(r => r.SessaoId)
            .ThenBy(r => r.NumeroSerie)
            .ThenBy(r => r.Id)
            .ToListAsync();
    }

    // Salva a sessão e seus registros juntos.
    public async Task AddAsync(
        Sessao sessao,
        List<RegistroSerieExecutada> registros)
    {
        _context.Sessoes.Add(sessao);

        foreach (var registro in registros)
        {
            registro.Sessao = sessao;
        }

        _context.RegistrosSerieExecutadas.AddRange(registros);

        await _context.SaveChangesAsync();
    }

    // Permite registrar novas séries em uma sessão existente.
    public async Task AddRegistrosAsync(
        List<RegistroSerieExecutada> registros)
    {
        _context.RegistrosSerieExecutadas.AddRange(registros);

        await _context.SaveChangesAsync();
    }
}