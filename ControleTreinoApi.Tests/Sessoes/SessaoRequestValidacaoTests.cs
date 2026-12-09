using System.ComponentModel.DataAnnotations;
using ControleTreinoApi.Dtos;

namespace ControleTreinoApi.Tests.Sessoes;

[Trait("Category", "Unit")]
public class SessaoRequestValidacaoTests
{
    private static List<ValidationResult> Validar(object objeto)
    {
        var erros = new List<ValidationResult>();

        Validator.TryValidateObject(
            objeto,
            new ValidationContext(objeto),
            erros,
            validateAllProperties: true);

        return erros;
    }

    private static bool TemErroNoCampo(
        List<ValidationResult> erros, string campo) =>
        erros.Any(e => e.MemberNames.Contains(campo));

    private static RegistroSerieRequest SerieValida() =>
        new()
        {
            TreinoItemId = 1,
            CargaKg = 40,
            RepeticoesRealizadas = 10
        };

    // ---------- Sessão ----------

    [Fact]
    public void Sessao_valida_passa()
    {
        var request = new SessaoRequest
        {
            TreinoId = 1,
            Series = [SerieValida()]
        };

        Assert.Empty(Validar(request));
    }

    [Fact]
    public void Sessao_sem_series_passa()
    {
        var request = new SessaoRequest
        {
            TreinoId = 1,
            Series = []
        };

        Assert.Empty(Validar(request));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(-1)]
    public void Treino_invalido_falha(int? treinoId)
    {
        var request = new SessaoRequest
        {
            TreinoId = treinoId
        };

        Assert.True(TemErroNoCampo(
            Validar(request),
            nameof(SessaoRequest.TreinoId)));
    }

    // ---------- Identificação da série ----------

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(-1)]
    public void Serie_sem_identificacao_valida_falha(int? itemId)
    {
        var serie = SerieValida();
        serie.TreinoItemId = itemId;

        Assert.True(TemErroNoCampo(
            Validar(serie),
            nameof(RegistroSerieRequest.TreinoItemId)));
    }

    // ---------- Repetições ----------

    [Theory]
    [InlineData(1)]
    [InlineData(10)]
    [InlineData(100)]
    public void Repeticoes_dentro_do_limite_passam(int repeticoes)
    {
        var serie = SerieValida();
        serie.RepeticoesRealizadas = repeticoes;

        Assert.False(TemErroNoCampo(
            Validar(serie),
            nameof(RegistroSerieRequest.RepeticoesRealizadas)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(101)]
    public void Repeticoes_fora_do_limite_falham(int repeticoes)
    {
        var serie = SerieValida();
        serie.RepeticoesRealizadas = repeticoes;

        Assert.True(TemErroNoCampo(
            Validar(serie),
            nameof(RegistroSerieRequest.RepeticoesRealizadas)));
    }

    // ---------- Carga ----------

    [Theory]
    [InlineData(0.0)]
    [InlineData(0.5)]
    [InlineData(40.0)]
    [InlineData(LimitesDeCarga.MaximoKg - 0.01)]
    [InlineData(LimitesDeCarga.MaximoKg)]
    public void Carga_dentro_do_limite_passa(double carga)
    {
        var serie = SerieValida();
        serie.CargaKg = carga;

        Assert.False(TemErroNoCampo(
            Validar(serie),
            nameof(RegistroSerieRequest.CargaKg)));
    }

    [Theory]
    [InlineData(-5.0)]
    [InlineData(-0.1)]
    public void Carga_negativa_falha(double carga)
    {
        var serie = SerieValida();
        serie.CargaKg = carga;

        Assert.True(TemErroNoCampo(
            Validar(serie),
            nameof(RegistroSerieRequest.CargaKg)));
    }

    [Theory]
    [InlineData(LimitesDeCarga.MaximoKg + 0.01)]
    [InlineData(4000000.0)]
    public void Carga_acima_do_limite_falha(double carga)
    {
        var serie = SerieValida();
        serie.CargaKg = carga;

        Assert.True(TemErroNoCampo(
            Validar(serie),
            nameof(RegistroSerieRequest.CargaKg)));
    }

    // ---------- Série não executada ----------

    [Fact]
    public void Serie_sem_preenchimento_passa()
    {
        var serie = new RegistroSerieRequest
        {
            TreinoItemId = 1,
            CargaKg = null,
            RepeticoesRealizadas = null
        };

        Assert.Empty(Validar(serie));
    }
}