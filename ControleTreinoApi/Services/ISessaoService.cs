using ControleTreinoApi.Dtos;

namespace ControleTreinoApi.Services;

public interface ISessaoService
{
    Task<List<SessaoResponse>> ListarAsync(int usuarioId);

    Task<SessaoResponse> ObterAsync(int id, int usuarioId);

    Task<SessaoResponse> CriarAsync(
        SessaoRequest request, int usuarioId);

    Task<SessaoResponse> RegistrarSeriesAsync(
        int id,
        List<RegistroSerieRequest> series,
        int usuarioId);
}