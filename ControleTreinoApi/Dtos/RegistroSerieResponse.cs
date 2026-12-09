namespace ControleTreinoApi.Dtos;

public record RegistroSerieResponse(
    int Id,
    int ExercicioId,
    string NomeExercicio,
    int NumeroSerie,
    double CargaKg,
    int RepeticoesRealizadas
);