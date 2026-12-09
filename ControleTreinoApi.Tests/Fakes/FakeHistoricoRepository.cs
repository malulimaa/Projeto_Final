using ControleTreinoApi.Models;
using ControleTreinoApi.Repositories;

namespace ControleTreinoApi.Tests.Fakes;

public class FakeHistoricoRepository : IHistoricoRepository
{
    public List<RegistroSerieExecutada> Registros { get; } = [];

    public bool ListarFoiChamado { get; private set; }

    public int? UsuarioIdConsultado { get; private set; }

    public DateTime? InicioUtcConsultado { get; private set; }

    public DateTime? FimExclusivoUtcConsultado { get; private set; }

    public Task<List<RegistroSerieExecutada>> ListarRegistrosAsync(
        int usuarioId,
        DateTime inicioUtc,
        DateTime fimExclusivoUtc)
    {
        ListarFoiChamado = true;
        UsuarioIdConsultado = usuarioId;
        InicioUtcConsultado = inicioUtc;
        FimExclusivoUtcConsultado = fimExclusivoUtc;

        var registros = Registros
            .Where(r =>
                r.Sessao != null &&
                r.Exercicio != null &&
                r.Sessao.UsuarioId == usuarioId &&
                r.Exercicio.UsuarioId == usuarioId &&
                r.Sessao.DataHora >= inicioUtc &&
                r.Sessao.DataHora < fimExclusivoUtc)
            .OrderByDescending(r => r.Sessao!.DataHora)
            .ThenBy(r => r.SessaoId)
            .ThenBy(r => r.NumeroSerie)
            .ToList();

        return Task.FromResult(registros);
    }
}