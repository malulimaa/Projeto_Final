using ControleTreinoApi.Dtos;
using ControleTreinoApi.Exceptions;
using ControleTreinoApi.Extensions;
using ControleTreinoApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ControleTreinoApi.Controllers;

[ApiController]
[Authorize]
[Route("api/historico")]
[Produces("application/json")]
public class HistoricoController(IHistoricoService historicoService) : ControllerBase
{
	/// <summary>Lista os registros da usuária logada em um período.</summary>
	/// <remarks>
	/// Exemplo:
	///
	///     GET /api/historico?inicio=2026-11-01&amp;fim=2026-11-30
	///
	/// As duas datas entram no resultado. O dia considerado é o de Brasília.
	/// Os registros vêm do mais recente para o mais antigo, com a data e hora em UTC.
	/// </remarks>
	/// <param name="request">Data inicial e data final (formato AAAA-MM-DD).</param>
	/// <response code="200">Lista de registros (pode ser vazia).</response>
	/// <response code="400">Data ausente ou inválida, ou data final antes da inicial.</response>
	/// <response code="401">Token ausente ou inválido.</response>
	[HttpGet]
	[ProducesResponseType(typeof(List<RegistroHistoricoResponse>), StatusCodes.Status200OK)]
	[ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
	[ProducesResponseType(StatusCodes.Status401Unauthorized)]
	public async Task<IActionResult> ListarRegistros([FromQuery] HistoricoRequest request)
	{
		try
		{
			var registros = await historicoService.ListarRegistrosAsync(request, User.ObterUsuarioId());
			return Ok(registros);
		}
		catch (ValidacaoException ex)
		{
			return RespostaDeValidacao(ex);
		}
	}

	/// <summary>Lista o histórico da usuária logada, agrupado por semana ou mês.</summary>
	/// <remarks>
	/// Exemplo:
	///
	///     GET /api/historico/agrupado?inicio=2026-08-01&amp;fim=2026-10-31&amp;agrupamento=mes
	///
	/// As duas datas entram no resultado. O dia considerado é o de Brasília.
	/// A semana vai de segunda a domingo e o mês do dia 1 ao último dia; o primeiro e o último
	/// período são cortados nas datas pedidas (ex.: de quinta 01/10 a 21/10, a primeira semana é 01/10–04/10).
	/// Os períodos vêm do mais recente para o mais antigo. Período sem registro vem com 0 sessões e maior carga nula.
	/// </remarks>
	/// <param name="request">Data inicial, data final e tipo de agrupamento (semana ou mês).</param>
	/// <response code="200">Lista de períodos.</response>
	/// <response code="400">Data ausente ou inválida, data final antes da inicial ou tipo de agrupamento inválido.</response>
	/// <response code="401">Token ausente ou inválido.</response>
	[HttpGet("agrupado")]
	[ProducesResponseType(typeof(HistoricoAgrupadoResponse), StatusCodes.Status200OK)]
	[ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
	[ProducesResponseType(StatusCodes.Status401Unauthorized)]
	public async Task<IActionResult> ListarHistorico([FromQuery] HistoricoAgrupadoRequest request)
	{
		try
		{
			var historico = await historicoService.ListarHistoricoAsync(request, User.ObterUsuarioId());
			return Ok(historico);
		}
		catch (ValidacaoException ex)
		{
			return RespostaDeValidacao(ex);
		}
	}

	// 400 no mesmo formato da validação automática: { "errors": { "Campo": ["mensagem"] } }.
	private IActionResult RespostaDeValidacao(ValidacaoException ex) =>
		ValidationProblem(new ValidationProblemDetails(
			new Dictionary<string, string[]> { [ex.Campo] = [ex.Message] }));
}
