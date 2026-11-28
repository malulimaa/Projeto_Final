using System.ComponentModel.DataAnnotations;

namespace ControleTreinoApi.Dtos;

/// <summary>Uma série do treino (plano).</summary>
public class TreinoItemRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Informe o exercício da série.")]
    public int ExercicioId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "A ordem da série deve ser 1 ou maior.")]
    public int Ordem { get; set; }

    [Range(1, 100, ErrorMessage = "As repetições devem estar entre 1 e 100.")]
    public int RepeticoesAlvo { get; set; }

    [Range(0.0, double.MaxValue, ErrorMessage = "A carga sugerida não pode ser negativa.")]
    public double CargaSugeridaKg { get; set; }
}
