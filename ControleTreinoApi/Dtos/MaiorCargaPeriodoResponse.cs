namespace ControleTreinoApi.Dtos;

public record MaiorCargaPeriodoResponse(
    double CargaKg,
    string Exercicio,
    DateTime DataHora
);
