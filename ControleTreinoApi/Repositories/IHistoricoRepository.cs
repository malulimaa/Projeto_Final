using ControleTreinoApi.Models;

namespace ControleTreinoApi.Repositories;

public interface IHistoricoRepository
{
    Task<List<RegistroSerieExecutada>> ListarRegistrosAsync(
        int usuarioId, DateTime inicioUtc, DateTime fimExclusivoUtc);
}
