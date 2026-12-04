using ControleTreinoApi.Dtos;
using ControleTreinoApi.Exceptions;
using ControleTreinoApi.Extensions;
using ControleTreinoApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ControleTreinoApi.Controllers;

[ApiController]
[Authorize]
[Route("api/treinos")]
[Produces("application/json")]
public class TreinosController(ITreinoService treinoService) : ControllerBase
{
    /// <summary>Lista os treinos da usuária logada, com suas séries.</summary>
    /// <response code="200">Lista de treinos (pode ser vazia).</response>
    /// <response code="401">Token ausente ou inválido.</response>
    [HttpGet]
    [ProducesResponseType(typeof(List<TreinoResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Listar()
    {
        var treinos = await treinoService.ListarAsync(User.ObterUsuarioId());
        return Ok(treinos);
    }

    /// <summary>Busca um treino da usuária logada pelo Id, com suas séries.</summary>
    /// <param name="id">Id do treino.</param>
    /// <response code="200">Treino encontrado.</response>
    /// <response code="401">Token ausente ou inválido.</response>
    /// <response code="404">Treino não existe ou não pertence à usuária.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(TreinoResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Obter(int id)
    {
        try
        {
            var treino = await treinoService.ObterAsync(id, User.ObterUsuarioId());
            return Ok(treino);
        }
        catch (NaoEncontradoException ex)
        {
            return NotFound(new ProblemDetails { Title = ex.Message, Status = 404 });
        }
    }

    /// <summary>Cria um treino com suas séries para a usuária logada.</summary>
    /// <remarks>
    /// Exemplo ("Treino A": 4 séries de supino e 3 de remada):
    ///
    ///     POST /api/treinos
    ///     {
    ///         "nome": "Treino A",
    ///         "observacoes": "Descanso de 60s entre as séries",
    ///         "series": [
    ///             { "exercicioId": 1, "ordem": 1, "repeticoesAlvo": 10, "cargaSugeridaKg": 40 },
    ///             { "exercicioId": 1, "ordem": 2, "repeticoesAlvo": 10, "cargaSugeridaKg": 40 },
    ///             { "exercicioId": 1, "ordem": 3, "repeticoesAlvo": 10, "cargaSugeridaKg": 40 },
    ///             { "exercicioId": 1, "ordem": 4, "repeticoesAlvo": 10, "cargaSugeridaKg": 40 },
    ///             { "exercicioId": 2, "ordem": 5, "repeticoesAlvo": 12, "cargaSugeridaKg": 30 },
    ///             { "exercicioId": 2, "ordem": 6, "repeticoesAlvo": 12, "cargaSugeridaKg": 30 },
    ///             { "exercicioId": 2, "ordem": 7, "repeticoesAlvo": 12, "cargaSugeridaKg": 30 }
    ///         ]
    ///     }
    ///
    /// Regras: o treino precisa de pelo menos uma série; a ordem das séries não pode se repetir;
    /// as repetições vão de 1 a 100; a carga sugerida não pode ser negativa (zero é válido);
    /// os exercícios precisam ser da usuária logada.
    /// </remarks>
    /// <response code="201">Treino criado.</response>
    /// <response code="400">Dados inválidos (o campo é apontado na resposta).</response>
    /// <response code="401">Token ausente ou inválido.</response>
    /// <response code="404">Algum exercício não existe ou não pertence à usuária.</response>
    [HttpPost]
    [ProducesResponseType(typeof(TreinoResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Criar(TreinoRequest request)
    {
        try
        {
            var treino = await treinoService.CriarAsync(request, User.ObterUsuarioId());
            return CreatedAtAction(nameof(Obter), new { id = treino.Id }, treino);
        }
        catch (ValidacaoException ex)
        {
            return RespostaDeValidacao(ex);
        }
        catch (NaoEncontradoException ex)
        {
            return NotFound(new ProblemDetails { Title = ex.Message, Status = 404 });
        }
    }

    /// <summary>Altera um treino da usuária logada.</summary>
    /// <remarks>
    /// As séries enviadas substituem as séries anteriores do treino.
    /// As sessões já registradas não são alteradas: o plano e a execução são independentes.
    /// </remarks>
    /// <param name="id">Id do treino.</param>
    /// <param name="request">Novos dados do treino, com todas as séries.</param>
    /// <response code="200">Treino alterado.</response>
    /// <response code="400">Dados inválidos (o campo é apontado na resposta).</response>
    /// <response code="401">Token ausente ou inválido.</response>
    /// <response code="404">Treino ou algum exercício não existe ou não pertence à usuária.</response>
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(TreinoResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Atualizar(int id, TreinoRequest request)
    {
        try
        {
            var treino = await treinoService.AtualizarAsync(id, request, User.ObterUsuarioId());
            return Ok(treino);
        }
        catch (ValidacaoException ex)
        {
            return RespostaDeValidacao(ex);
        }
        catch (NaoEncontradoException ex)
        {
            return NotFound(new ProblemDetails { Title = ex.Message, Status = 404 });
        }
    }

    /// <summary>Exclui um treino da usuária logada.</summary>
    /// <remarks>Os registros das sessões já feitas a partir do treino são mantidos.</remarks>
    /// <param name="id">Id do treino.</param>
    /// <response code="204">Treino excluído.</response>
    /// <response code="401">Token ausente ou inválido.</response>
    /// <response code="404">Treino não existe ou não pertence à usuária.</response>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Excluir(int id)
    {
        try
        {
            await treinoService.ExcluirAsync(id, User.ObterUsuarioId());
            return NoContent();
        }
        catch (NaoEncontradoException ex)
        {
            return NotFound(new ProblemDetails { Title = ex.Message, Status = 404 });
        }
    }

    // 400 no mesmo formato da validação automática: { "errors": { "Campo": ["mensagem"] } }.
    private IActionResult RespostaDeValidacao(ValidacaoException ex) =>
        ValidationProblem(new ValidationProblemDetails(
            new Dictionary<string, string[]> { [ex.Campo] = [ex.Message] }));
}
