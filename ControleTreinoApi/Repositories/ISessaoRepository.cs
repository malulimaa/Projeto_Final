using ControleTreinoApi.Models;

namespace ControleTreinoApi.Repositories;

public interface ISessaoRepository
{
    Task<List<Sessao>> GetAllAsync(int usuarioId);

    Task<Sessao?> GetByIdAsync(int id, int usuarioId);

    Task<List<RegistroSerieExecutada>> GetRegistrosAsync(
        List<int> sessaoIds, int usuarioId);

    Task AddAsync(
        Sessao sessao,
        List<RegistroSerieExecutada> registros);

    Task AddRegistrosAsync(
        List<RegistroSerieExecutada> registros);
}