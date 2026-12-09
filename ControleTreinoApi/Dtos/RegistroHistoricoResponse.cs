namespace ControleTreinoApi.Dtos;

public record RegistroHistoricoResponse(
    DateTime DataHora,
    int ExercicioId,
    string Exercicio,
    int NumeroSerie,
    double CargaKg,
    int RepeticoesRealizadas
);
