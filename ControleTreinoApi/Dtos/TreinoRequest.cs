using System.ComponentModel.DataAnnotations;

namespace ControleTreinoApi.Dtos;

public class TreinoRequest
{
    [Required(ErrorMessage = "O nome do treino é obrigatório.")]
    public string Nome { get; set; } = string.Empty;

    public string? Observacoes { get; set; }

    [Required(ErrorMessage = "O treino precisa ter pelo menos uma série.")]
    [MinLength(1, ErrorMessage = "O treino precisa ter pelo menos uma série.")]
    public List<TreinoItemRequest> Series { get; set; } = [];
}
