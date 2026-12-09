using System.ComponentModel.DataAnnotations;

namespace ControleTreinoApi.Dtos;

public class SessaoRequest
{
    [Required(ErrorMessage = "O treino é obrigatório.")]
    [Range(1, int.MaxValue)]
    public int? TreinoId { get; set; }

    public List<RegistroSerieRequest> Series { get; set; } = [];
}