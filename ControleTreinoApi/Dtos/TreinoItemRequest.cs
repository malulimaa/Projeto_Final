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

   [Range(0.0, LimitesDeCarga.MaximoKg, ErrorMessage = "A carga sugerida deve estar entre 0 e 1000 kg.")]
    public double CargaSugeridaKg { get; set; }
}
