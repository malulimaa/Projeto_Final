namespace ControleTreinoApi.Dtos;

public record MaiorCargaResponse(
    int ExercicioId,
    string NomeExercicio,
    bool PossuiRegistro,
    double? CargaKg,
    DateTime? DataHora,
    string? Mensagem
);
