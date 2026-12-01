using System.ComponentModel.DataAnnotations;
using ControleTreinoApi.Dtos;

namespace ControleTreinoApi.Tests.Treinos;

[Trait("Category", "Unit")]
public class TreinoRequestValidacaoTests
{
    private static List<ValidationResult> Validar(object objeto)
    {
        var erros = new List<ValidationResult>();
        Validator.TryValidateObject(objeto, new ValidationContext(objeto), erros, validateAllProperties: true);
        return erros;
    }

    private static bool TemErroNoCampo(List<ValidationResult> erros, string campo) =>
        erros.Any(e => e.MemberNames.Contains(campo));

    private static TreinoItemRequest SerieValida() =>
        new() { ExercicioId = 1, Ordem = 1, RepeticoesAlvo = 10, CargaSugeridaKg = 40 };

    // ---------- Treino: nome e pelo menos uma série ----------

    [Fact]
    public void Treino_valido_passa()
    {
        var erros = Validar(new TreinoRequest { Nome = "Treino A", Series = [SerieValida()] });
        Assert.Empty(erros);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Nome_vazio_falha(string nome)
    {
        var erros = Validar(new TreinoRequest { Nome = nome, Series = [SerieValida()] });
        Assert.True(TemErroNoCampo(erros, nameof(TreinoRequest.Nome)));
    }

    [Fact]
    public void Treino_sem_series_falha()
    {
        var erros = Validar(new TreinoRequest { Nome = "Treino A", Series = [] });
        Assert.True(TemErroNoCampo(erros, nameof(TreinoRequest.Series)));
    }

    // ---------- Série: repetições de 1 a 100 ----------

    [Theory]
    [InlineData(1)]     // limite mínimo
    [InlineData(100)]   // limite máximo
    public void Repeticoes_dentro_do_limite_passam(int repeticoes)
    {
        var serie = SerieValida();
        serie.RepeticoesAlvo = repeticoes;
        Assert.False(TemErroNoCampo(Validar(serie), nameof(TreinoItemRequest.RepeticoesAlvo)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    [InlineData(-1)]
    public void Repeticoes_fora_do_limite_falham(int repeticoes)
    {
        var serie = SerieValida();
        serie.RepeticoesAlvo = repeticoes;
        Assert.True(TemErroNoCampo(Validar(serie), nameof(TreinoItemRequest.RepeticoesAlvo)));
    }

    // ---------- Série: carga >= 0 ----------
    [Theory]
    [InlineData(1000.0)]   // limite máximo
    public void Carga_no_teto_passa(double carga)
    {
        var serie = SerieValida();
        serie.CargaSugeridaKg = carga;
        Assert.False(TemErroNoCampo(Validar(serie), nameof(TreinoItemRequest.CargaSugeridaKg)));
    }

    [Theory]
    [InlineData(1000.1)]
    [InlineData(5000.0)]
    public void Carga_acima_do_teto_falha(double carga)
    {
        var serie = SerieValida();
        serie.CargaSugeridaKg = carga;
        Assert.True(TemErroNoCampo(Validar(serie), nameof(TreinoItemRequest.CargaSugeridaKg)));
    }

    [Theory]
    [InlineData(0.0)]    // zero vale (exercício sem peso)
    [InlineData(0.5)]
    [InlineData(40.0)]
    public void Carga_zero_ou_positiva_passa(double carga)
    {
        var serie = SerieValida();
        serie.CargaSugeridaKg = carga;
        Assert.False(TemErroNoCampo(Validar(serie), nameof(TreinoItemRequest.CargaSugeridaKg)));
    }

    [Theory]
    [InlineData(-5.0)]
    [InlineData(-0.1)]
    public void Carga_negativa_falha(double carga)
    {
        var serie = SerieValida();
        serie.CargaSugeridaKg = carga;
        Assert.True(TemErroNoCampo(Validar(serie), nameof(TreinoItemRequest.CargaSugeridaKg)));
    }

    // ---------- Série: exercício e ordem informados ----------

    [Fact]
    public void Serie_sem_exercicio_falha()
    {
        var serie = SerieValida();
        serie.ExercicioId = 0;
        Assert.True(TemErroNoCampo(Validar(serie), nameof(TreinoItemRequest.ExercicioId)));
    }

    [Fact]
    public void Ordem_menor_que_1_falha()
    {
        var serie = SerieValida();
        serie.Ordem = 0;
        Assert.True(TemErroNoCampo(Validar(serie), nameof(TreinoItemRequest.Ordem)));
    }
}
