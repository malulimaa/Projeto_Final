namespace ControleTreinoApi.Dtos;

public record TreinoItemResponse(
    int Id,
    int ExercicioId,
    string ExercicioNome,
    int Ordem,
    int RepeticoesAlvo,
    double CargaSugeridaKg);
