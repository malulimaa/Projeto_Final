using System.ComponentModel.DataAnnotations;

namespace ControleTreinoApi.Dtos;

public class HistoricoAgrupadoRequest : HistoricoRequest
{
    // Aceita "Semana", "mês" ou " MES ": o Service limpa o texto
    // e valida se é semana ou mês (fora disso, 400 apontando este campo).
    [Required(ErrorMessage = "O agrupamento é obrigatório.")]
    public string? Agrupamento { get; set; }
}
