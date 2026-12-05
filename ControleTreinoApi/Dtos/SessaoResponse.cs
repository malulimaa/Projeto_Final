namespace ControleTreinoApi.Dtos;

public record SessaoResponse(
    int Id,
    int? TreinoId,
    DateTime DataHora,
    List<RegistroSerieResponse> Series
);