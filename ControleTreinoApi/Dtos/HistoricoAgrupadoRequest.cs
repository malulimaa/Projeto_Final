using System.ComponentModel.DataAnnotations;

namespace ControleTreinoApi.Dtos;

public class HistoricoAgrupadoRequest : HistoricoRequest
{
    // O Service limpa o texto e valida se é semana ou mês (fora disso, 400 apontando este campo).

    /// <summary>Como agrupar: semana (segunda a domingo) ou mes (dia 1 ao último dia). Aceita maiúsculas e acento.</summary>
    /// <example>semana</example>
    [Required(ErrorMessage = "O agrupamento é obrigatório.")]
    public string? Agrupamento { get; set; }
}
