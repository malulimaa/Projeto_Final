using System.ComponentModel.DataAnnotations;

namespace ControleTreinoApi.Dtos;

public class HistoricoRequest
{
    [Required(ErrorMessage = "A data inicial é obrigatória.")]
    public DateOnly? Inicio { get; set; }

    [Required(ErrorMessage = "A data final é obrigatória.")]
    public DateOnly? Fim { get; set; }
}
