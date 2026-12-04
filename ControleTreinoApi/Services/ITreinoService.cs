using ControleTreinoApi.Dtos;

namespace ControleTreinoApi.Services;

public interface ITreinoService
{
    Task<List<TreinoResponse>> ListarAsync(int usuarioId);
    Task<TreinoResponse> ObterAsync(int id, int usuarioId);
    Task<TreinoResponse> CriarAsync(TreinoRequest request, int usuarioId);
    Task<TreinoResponse> AtualizarAsync(int id, TreinoRequest request, int usuarioId);
    Task ExcluirAsync(int id, int usuarioId);
}
