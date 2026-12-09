using ControleTreinoApi.Dtos;
using ControleTreinoApi.Exceptions;
using ControleTreinoApi.Models;
using ControleTreinoApi.Repositories;

namespace ControleTreinoApi.Services;

public class HistoricoService(IHistoricoRepository repository) : IHistoricoService
{
        // O banco guarda a hora em UTC. Brasília fica 3 horas atrás do UTC.
        // Seria interessante pegar o fuso da usuária para calcular corretamente.
        private const int HorasDeDiferenca = 3;
        private const string Semana = "semana";
        private const string Mes = "mes";

        public async Task<List<RegistroHistoricoResponse>> ListarRegistrosAsync(
                HistoricoRequest request, int usuarioId)
        {
                ValidaDatas(request);
                var inicio = request.Inicio!.Value;
                var fim = request.Fim!.Value;

                // Os registros já chegam do banco do mais recente para o mais antigo.
                var registros = await BuscarRegistrosAsync(usuarioId, inicio, fim);

                var resposta = new List<RegistroHistoricoResponse>();
                foreach (var registro in registros)
                {
                        resposta.Add(new RegistroHistoricoResponse(
                                registro.Sessao!.DataHora,
                                registro.ExercicioId,
                                registro.Exercicio!.Nome,
                                registro.NumeroSerie,
                                registro.CargaKg,
                                registro.RepeticoesRealizadas));
                }
                return resposta;
        }

        public async Task<HistoricoAgrupadoResponse> ListarHistoricoAsync(
                HistoricoAgrupadoRequest request, int usuarioId)
        {
                ValidaDatas(request);
                var inicio = request.Inicio!.Value;
                var fim = request.Fim!.Value;

                var agrupamento = LimparTermo(request.Agrupamento);
                if (agrupamento != Semana && agrupamento != Mes)
                        throw new ValidacaoException("Agrupamento", "Deve solicitar listagem por semana ou mês.");

                var registros = await BuscarRegistrosAsync(usuarioId, inicio, fim);

                // Os períodos ficam dentro das datas pedidas: a primeira e a última semana (ou mês)
                // podem ser cortadas. Ex.: de quinta 01/10 a 21/10 -> 01/10–04/10, 05/10–11/10, ..., 19/10–21/10.
                var periodos = new List<PeriodoHistoricoResponse>();
                var inicioDoPeriodo = inicio;
                while (inicioDoPeriodo <= fim)
                {
                        var fimDoPeriodo = FimDoPeriodo(InicioDoPeriodo(inicioDoPeriodo, agrupamento), agrupamento);
                        if (fimDoPeriodo > fim)
                                fimDoPeriodo = fim;

                        periodos.Add(MontarPeriodo(registros, inicioDoPeriodo, fimDoPeriodo));
                        inicioDoPeriodo = fimDoPeriodo.AddDays(1);
                }

                // Sempre o mais recente primeiro.
                periodos.Reverse();

                return new HistoricoAgrupadoResponse(agrupamento, inicio, fim, periodos);
        }

        // Conta as sessões e acha a maior carga entre os registros que caem no período.
        public static PeriodoHistoricoResponse MontarPeriodo(
                List<RegistroSerieExecutada> registros, DateOnly inicio, DateOnly fim)
        {
                var sessoes = new List<int>();
                RegistroSerieExecutada? maior = null;

                foreach (var registro in registros)
                {
                        // Primeiro tira as 3 horas, depois pega o dia. (Com .Date antes, o dia sempre voltava um.)
                        var dia = DateOnly.FromDateTime(registro.Sessao!.DataHora.AddHours(-HorasDeDiferenca));
                        if (dia < inicio || dia > fim)
                                continue;

                        if (!sessoes.Contains(registro.SessaoId))
                                sessoes.Add(registro.SessaoId);

                        if (maior == null || registro.CargaKg > maior.CargaKg)
                                maior = registro;
                }

                MaiorCargaPeriodoResponse? maiorCarga = null;
                if (maior != null)
                        maiorCarga = new MaiorCargaPeriodoResponse(maior.CargaKg, maior.Exercicio!.Nome, maior.Sessao!.DataHora);

                return new PeriodoHistoricoResponse(inicio, fim, sessoes.Count, maiorCarga);
        }

        // Semana: volta dia a dia até chegar na segunda-feira. Mês: dia 1.
        public static DateOnly InicioDoPeriodo(DateOnly dia, string agrupamento)
        {
                if (agrupamento == Mes)
                        return new DateOnly(dia.Year, dia.Month, 1);

                while (dia.DayOfWeek != DayOfWeek.Monday)
                        dia = dia.AddDays(-1);
                return dia;
        }

        // Calcula o último dia do período sem ultrapassar o limite de datas.
        public static DateOnly FimDoPeriodo(DateOnly inicio, string agrupamento)
        {
                if (agrupamento == Mes)
                        return new DateOnly(
                                inicio.Year,
                                inicio.Month,
                                DateTime.DaysInMonth(inicio.Year, inicio.Month));

                if (inicio.DayNumber > DateOnly.MaxValue.DayNumber - 6)
                        return DateOnly.MaxValue;

                return inicio.AddDays(6);
        }

        public static string LimparTermo(string? texto)
        {
                if (texto == null)
                        return "";

                return texto.Trim().ToLower().Replace("ê", "e");
        }

        private static void ValidaDatas(HistoricoRequest request)
        {
                if (request.Inicio == null)
                        throw new ValidacaoException("Inicio", "A data inicial é obrigatória.");
                if (request.Fim == null)
                        throw new ValidacaoException("Fim", "A data final é obrigatória.");
                if (request.Inicio > request.Fim)
                        throw new ValidacaoException("Fim", "A data final deve ser igual ou posterior à data inicial.");

                if (request.Fim == DateOnly.MaxValue)
                        throw new ValidacaoException("Fim", "A data final informada excede o limite permitido.");
        }

        // Meia-noite em Brasília = 03h UTC. O fim é a meia-noite do dia seguinte (não entra),
        // assim o último dia entra inteiro. O PostgreSQL exige DateTimeKind.Utc.
        private Task<List<RegistroSerieExecutada>> BuscarRegistrosAsync(int usuarioId, DateOnly inicio, DateOnly fim)
        {
                var inicioUtc = inicio.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc).AddHours(HorasDeDiferenca);
                var fimUtc = fim.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc).AddHours(HorasDeDiferenca);

                return repository.ListarRegistrosAsync(usuarioId, inicioUtc, fimUtc);
        }
}