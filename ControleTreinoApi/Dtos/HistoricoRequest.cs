using System.ComponentModel.DataAnnotations;

namespace ControleTreinoApi.Dtos;

public class HistoricoRequest
{
    /// <summary>Data inicial no formato AAAA-MM-DD (ano-mês-dia). Entra no resultado.</summary>
    /// <example>2026-11-01</example>
    [Required(ErrorMessage = "A data inicial é obrigatória.")]
    public DateOnly? Inicio { get; set; }

    /// <summary>Data final no formato AAAA-MM-DD (ano-mês-dia). Entra no resultado.</summary>
    /// <example>2026-11-30</example>
    [Required(ErrorMessage = "A data final é obrigatória.")]
    public DateOnly? Fim { get; set; }
}
