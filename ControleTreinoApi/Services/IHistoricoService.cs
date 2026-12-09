using ControleTreinoApi.Dtos;

namespace ControleTreinoApi.Services;

public interface IHistoricoService
{
	// Registros do período
	Task<List<RegistroHistoricoResponse>> ListarRegistrosAsync(HistoricoRequest request, int usuarioId);

	// Historico (semana ou mês) com número de sessões e maior carga de cada um.
	Task<HistoricoAgrupadoResponse> ListarHistoricoAsync(HistoricoAgrupadoRequest request, int usuarioId);
}
