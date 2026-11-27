using System.Diagnostics;
using Polly.CircuitBreaker;
using Polly.Timeout;
using PortalTarefas.Web.Observabilidade;
using PortalTarefas.Web.Resiliencia;

namespace PortalTarefas.Web.Api;

/// <summary>
/// R7: leitura pública que depende do serviço de calendário. Cada tipo de falha vira um 503 com
/// título próprio e um log distinto, para separar falha transitória, timeout e circuito aberto.
/// </summary>
public static class CalendarioEndpoints
{
    public static IEndpointRouteBuilder MapCalendarioEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/calendario/proximo-dia-util", ObterProximoDiaUtilAsync)
            .WithName("ObterProximoDiaUtil")
            .ExcludeFromDescription(); // fora do contrato do Roteiro 4
        return app;
    }

    private static async Task<IResult> ObterProximoDiaUtilAsync(ClienteCalendario cliente, TimeProvider relogio,
        ILoggerFactory logs, CancellationToken ct)
    {
        var logger = logs.CreateLogger("PortalTarefas.Calendario");
        var inicio = Stopwatch.GetTimestamp();
        var resultado = "sucesso";
        try
        {
            var dia = await cliente.ObterProximoDiaUtilAsync(DateOnly.FromDateTime(relogio.GetLocalNow().DateTime), ct);
            return Results.Ok(new { proximoDiaUtil = dia });
        }
        catch (BrokenCircuitException)
        {
            resultado = "circuito_aberto";
            logger.LogWarning("Calendário: circuito aberto; a chamada não foi feita.");
            return Indisponivel("Dependência em pausa (circuito aberto).", "Falhas seguidas abriram o circuito; tente novamente em alguns segundos.");
        }
        catch (TimeoutRejectedException)
        {
            resultado = "timeout";
            logger.LogWarning("Calendário: tempo esgotado após as tentativas.");
            return Indisponivel("Dependência sem resposta (timeout).", "O serviço de calendário não respondeu dentro do limite.");
        }
        catch (HttpRequestException ex)
        {
            resultado = "falha";
            logger.LogWarning("Calendário: falha após as tentativas (status {Status}).", (int?)ex.StatusCode);
            return Indisponivel("Dependência indisponível.", "O serviço de calendário respondeu com erro em todas as tentativas.");
        }
        finally
        {
            Telemetria.DuracaoDependencia.Record(Stopwatch.GetElapsedTime(inicio).TotalMilliseconds,
                Telemetria.Tag("resultado", resultado));
        }
    }

    private static IResult Indisponivel(string titulo, string detalhe) =>
        Results.Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: titulo, detail: detalhe);
}
