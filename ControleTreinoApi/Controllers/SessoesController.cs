using ControleTreinoApi.Dtos;
using ControleTreinoApi.Exceptions;
using ControleTreinoApi.Extensions;
using ControleTreinoApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ControleTreinoApi.Controllers;

[ApiController]
[Authorize]
[Route("api/sessoes")]
[Produces("application/json")]
public class SessoesController(ISessaoService sessaoService) : ControllerBase
{
    /// <summary>Lista as sessões de treino da usuária logada.</summary>
    /// <remarks>
    /// Retorna somente as sessões da usuária autenticada,
    /// incluindo as séries efetivamente executadas.
    ///
    /// Sessões sem registros também são retornadas.
    /// A edição ou exclusão de um treino não altera
    /// os registros já realizados.
    /// </remarks>
    /// <response code="200">Lista de sessões (pode ser vazia).</response>
    /// <response code="401">Token ausente ou inválido.</response>
    [HttpGet]
    [ProducesResponseType(typeof(List<SessaoResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Listar()
    {
        var sessoes = await sessaoService.ListarAsync(
            User.ObterUsuarioId());

        return Ok(sessoes);
    }

    /// <summary>Consulta uma sessão e suas séries executadas.</summary>
    /// <remarks>
    /// Retorna os registros efetivamente realizados na sessão,
    /// independentemente de alterações posteriores no planejamento.
    ///
    /// Caso o treino tenha sido excluído, a sessão continua
    /// disponível para consulta, com treinoId nulo.
    /// </remarks>
    /// <param name="id">Id da sessão.</param>
    /// <response code="200">Sessão encontrada.</response>
    /// <response code="401">Token ausente ou inválido.</response>
    /// <response code="404">Sessão inexistente ou de outra usuária.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(SessaoResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Obter(int id)
    {
        try
        {
            var sessao = await sessaoService.ObterAsync(
                id, User.ObterUsuarioId());

            return Ok(sessao);
        }
        catch (NaoEncontradoException ex)
        {
            return NotFound(new ProblemDetails
            {
                Title = ex.Message,
                Status = 404
            });
        }
    }

    /// <summary>Cria uma sessão a partir de um treino.</summary>
    /// <remarks>
    /// Permite iniciar uma sessão sem registros ou informar
    /// as séries executadas no momento da criação.
    ///
    /// A sessão armazena a identificação do planejamento
    /// existente no momento da sua criação.
    ///
    /// Caso o treino seja alterado posteriormente, será
    /// necessário iniciar uma nova sessão para registrar
    /// novas séries. Os registros anteriores são preservados.
    ///
    /// Exemplo:
    ///
    ///     POST /api/sessoes
    ///     {
    ///         "treinoId": 1,
    ///         "series": [
    ///             {
    ///                 "treinoItemId": 1,
    ///                 "cargaKg": 40,
    ///                 "repeticoesRealizadas": 10
    ///             }
    ///         ]
    ///     }
    ///
    /// Para iniciar uma sessão sem registros:
    ///
    ///     {
    ///         "treinoId": 1,
    ///         "series": []
    ///     }
    ///
    /// Regras de registro:
    ///
    /// - As séries devem pertencer ao treino informado.
    /// - A carga deve estar entre 0 e 1000 kg.
    /// - As repetições devem estar entre 1 e 100.
    /// - Carga de 0 kg é válida quando efetivamente executada.
    /// - Séries sem carga e repetições não são persistidas.
    /// - Séries parcialmente preenchidas são recusadas.
    /// - Séries duplicadas são recusadas.
    /// - Listas e elementos nulos são recusados.
    ///
    /// Caso algum registro seja inválido, a sessão não é criada.
    /// Os erros de validação identificam os campos inválidos,
    /// incluindo o índice da série quando aplicável.
    /// </remarks>
    /// <response code="201">Sessão criada.</response>
    /// <response code="400">Dados inválidos, séries duplicadas ou pertencentes a outro treino.</response>
    /// <response code="401">Token ausente ou inválido.</response>
    /// <response code="404">Treino inexistente ou de outra usuária.</response>
    [HttpPost]
    [ProducesResponseType(typeof(SessaoResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Criar(SessaoRequest request)
    {
        try
        {
            var sessao = await sessaoService.CriarAsync(
                request, User.ObterUsuarioId());

            return CreatedAtAction(
                nameof(Obter),
                new { id = sessao.Id },
                sessao);
        }
        catch (ValidacaoException ex)
        {
            return RespostaDeValidacao(ex);
        }
        catch (NaoEncontradoException ex)
        {
            return NotFound(new ProblemDetails
            {
                Title = ex.Message,
                Status = 404
            });
        }
    }

    /// <summary>Acrescenta séries executadas a uma sessão existente.</summary>
    /// <remarks>
    /// Permite registrar as séries aos poucos, durante o treino,
    /// preservando os registros realizados anteriormente.
    ///
    /// Exemplo:
    ///
    ///     POST /api/sessoes/1/series
    ///     [
    ///         {
    ///             "treinoItemId": 2,
    ///             "cargaKg": 45,
    ///             "repeticoesRealizadas": 10
    ///         }
    ///     ]
    ///
    /// Regras de registro:
    ///
    /// - Séries já registradas não podem ser duplicadas.
    /// - Séries de outro treino são recusadas.
    /// - Séries sem carga e repetições não são persistidas.
    /// - Séries parcialmente preenchidas são recusadas.
    /// - A carga deve estar entre 0 e 1000 kg.
    /// - As repetições devem estar entre 1 e 100.
    /// - Listas e elementos nulos são recusados.
    /// - O planejamento deve permanecer igual ao existente
    ///   no momento da criação da sessão.
    ///
    /// Caso algum registro seja inválido, nenhum novo registro
    /// da solicitação é salvo e o histórico anterior é preservado.
    ///
    /// Se o treino tiver sido alterado após a criação da sessão,
    /// o registro de novas séries será recusado com HTTP 400.
    /// A usuária deverá iniciar uma nova sessão para seguir
    /// o planejamento atualizado.
    ///
    /// Essa regra também se aplica às sessões que ainda
    /// não possuem séries executadas.
    ///
    /// Sessões antigas sem identificação do planejamento
    /// original permanecem disponíveis para consulta,
    /// mas não permitem novos registros.
    ///
    /// Se o treino tiver sido excluído, não será possível
    /// acrescentar novas séries à sessão, mas os registros
    /// anteriores continuam disponíveis para consulta.
    ///
    /// Em todos esses casos, as cargas e repetições
    /// anteriormente registradas são preservadas.
    ///
    /// Os erros de validação identificam os campos inválidos,
    /// incluindo o índice da série quando aplicável.
    /// </remarks>
    /// <param name="id">Id da sessão.</param>
    /// <param name="series">Séries executadas.</param>
    /// <response code="200">Sessão com os registros atualizados.</response>
    /// <response code="400">Dados inválidos, séries duplicadas, séries de outro treino, planejamento alterado ou sem identificação original.</response>
    /// <response code="401">Token ausente ou inválido.</response>
    /// <response code="404">Sessão ou treino inexistente, excluído ou de outra usuária.</response>
    [HttpPost("{id:int}/series")]
    [ProducesResponseType(typeof(SessaoResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RegistrarSeries(
        int id,
        List<RegistroSerieRequest> series)
    {
        try
        {
            var sessao = await sessaoService.RegistrarSeriesAsync(
                id, series, User.ObterUsuarioId());

            return Ok(sessao);
        }
        catch (ValidacaoException ex)
        {
            return RespostaDeValidacao(ex);
        }
        catch (NaoEncontradoException ex)
        {
            return NotFound(new ProblemDetails
            {
                Title = ex.Message,
                Status = 404
            });
        }
    }

    // Mantém o mesmo formato de validação dos outros controllers.
    private IActionResult RespostaDeValidacao(ValidacaoException ex) =>
        ValidationProblem(new ValidationProblemDetails(
            new Dictionary<string, string[]>
            {
                [ex.Campo] = [ex.Message]
            }));
}