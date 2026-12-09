using System.ComponentModel.DataAnnotations;

namespace ControleTreinoApi.Dtos;

public class RegistroSerieRequest
{
    [Required(ErrorMessage = "A série do treino é obrigatória.")]
    [Range(1, int.MaxValue)]
    public int? TreinoItemId { get; set; }

    [Range(
        0.0,
        LimitesDeCarga.MaximoKg,
        ErrorMessage = "A carga deve estar entre {1} e {2} kg.")]
    public double? CargaKg { get; set; }

    [Range(
        1,
        100,
        ErrorMessage = "As repetições devem estar entre 1 e 100.")]
    public int? RepeticoesRealizadas { get; set; }
}