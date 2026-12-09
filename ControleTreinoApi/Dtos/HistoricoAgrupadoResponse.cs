namespace ControleTreinoApi.Dtos;

public record HistoricoAgrupadoResponse(
    string Agrupamento,
    DateOnly Inicio,
    DateOnly Fim,
    List<PeriodoHistoricoResponse> Periodos
);
