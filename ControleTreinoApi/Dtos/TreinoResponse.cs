namespace ControleTreinoApi.Dtos;

public record TreinoResponse(int Id, string Nome, string? Observacoes, List<TreinoItemResponse> Series);
