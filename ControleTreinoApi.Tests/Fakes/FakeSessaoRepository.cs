using ControleTreinoApi.Models;
using ControleTreinoApi.Repositories;

namespace ControleTreinoApi.Tests.Fakes;

public class FakeSessaoRepository : ISessaoRepository
{
    public Sessao? SessaoSalva { get; set; }

    public List<RegistroSerieExecutada> Registros { get; } = [];

    public bool AddFoiChamado { get; private set; }

    public bool AddRegistrosFoiChamado { get; private set; }

    public Task<List<Sessao>> GetAllAsync(int usuarioId)
    {
        List<Sessao> sessoes = SessaoSalva is null
            ? []
            : [SessaoSalva];

        return Task.FromResult(sessoes);
    }

    public Task<Sessao?> GetByIdAsync(int id, int usuarioId)
    {
        return Task.FromResult(SessaoSalva);
    }

    public Task<List<RegistroSerieExecutada>> GetRegistrosAsync(
        List<int> sessaoIds, int usuarioId)
    {
        return Task.FromResult(Registros.ToList());
    }

    public Task AddAsync(
        Sessao sessao,
        List<RegistroSerieExecutada> registros)
    {
        AddFoiChamado = true;

        sessao.Id = 1;
        SessaoSalva = sessao;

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
