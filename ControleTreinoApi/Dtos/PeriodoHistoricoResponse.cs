namespace ControleTreinoApi.Dtos;

// MaiorCarga é null quando não há registro no período,nao 0 kg.
public record PeriodoHistoricoResponse(
    DateOnly Inicio,
    DateOnly Fim,
    int QuantidadeSessoes,
    MaiorCargaPeriodoResponse? MaiorCarga
);
