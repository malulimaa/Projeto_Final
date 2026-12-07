
using ControleTreinoApi.Models;
using ControleTreinoApi.Repositories;

namespace ControleTreinoApi.Tests.Fakes;

public class FakeSessaoRepository : ISessaoRepository
{
    public List<Sessao> Sessoes { get; } = [];

    public List<RegistroSerieExecutada> Registros { get; } = [];

    public bool AddFoiChamado { get; private set; }

    public bool AddRegistrosFoiChamado { get; private set; }

    public Task<List<Sessao>> GetAllAsync(int usuarioId)
    {
        var sessoes = Sessoes
            .Where(s => s.UsuarioId == usuarioId)
            .ToList();

        return Task.FromResult(sessoes);
    }

    public Task<Sessao?> GetByIdAsync(int id, int usuarioId)
    {
        var sessao = Sessoes.FirstOrDefault(s =>
            s.Id == id &&
            s.UsuarioId == usuarioId);

        return Task.FromResult(sessao);
    }

    public Task<List<RegistroSerieExecutada>> GetRegistrosAsync(
        List<int> sessaoIds, int usuarioId)
    {
        var idsPermitidos = Sessoes
            .Where(s =>
                sessaoIds.Contains(s.Id) &&
                s.UsuarioId == usuarioId)
            .Select(s => s.Id)
            .ToHashSet();

        var registros = Registros
            .Where(r => idsPermitidos.Contains(r.SessaoId))
            .ToList();

        return Task.FromResult(registros);
    }

    public Task AddAsync(
        Sessao sessao,
        List<RegistroSerieExecutada> registros)
    {
        AddFoiChamado = true;

        sessao.Id = Sessoes.Count + 1;

        Sessoes.Add(sessao);

        foreach (var registro in registros)
        {
            registro.SessaoId = sessao.Id;
            registro.Id = Registros.Count + 1;

            Registros.Add(registro);
        }

        return Task.CompletedTask;
    }

    public Task AddRegistrosAsync(
        List<RegistroSerieExecutada> registros)
    {
        AddRegistrosFoiChamado = true;

        foreach (var registro in registros)
        {
            registro.Id = Registros.Count + 1;

            Registros.Add(registro);
        }

        return Task.CompletedTask;
    }
}
