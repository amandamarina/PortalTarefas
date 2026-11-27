using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using PortalTarefas.Web.Infraestrutura;
using PortalTarefas.Web.Resiliencia;

namespace PortalTarefas.Web.Observabilidade;

/// <summary>R7: OpenTelemetry (traces e métricas exportados para o console) e Health Checks.</summary>
public static class ObservabilidadeExtensions
{
    public static IServiceCollection AddObservabilidade(this IServiceCollection servicos)
    {
        servicos.AddOpenTelemetry()
            .ConfigureResource(r => r.AddService(serviceName: "PortalTarefas.Web"))
            .WithTracing(t => t
                .AddSource(Telemetria.Nome)                       // spans customizados
                .AddAspNetCoreInstrumentation(o =>                // span de servidor por requisição
                    o.Filter = contexto => contexto.Request.Path.StartsWithSegments("/api"))
                .AddHttpClientInstrumentation()                   // span de cliente nas chamadas à dependência
                .AddNpgsql()                                      // span de cada comando no PostgreSQL
                .AddConsoleExporter())
            .WithMetrics(m => m
                .AddMeter(Telemetria.Nome)                        // só as métricas da aplicação
                .AddConsoleExporter((_, leitor) =>
                    leitor.PeriodicExportingMetricReaderOptions.ExportIntervalMilliseconds = 15_000));

        // Liveness: o processo responde (não consulta nada externo).
        // Readiness: banco e dependência essencial disponíveis para atender.
        servicos.AddHealthChecks()
            .AddCheck("processo", () => HealthCheckResult.Healthy(), tags: ["live"])
            .AddCheck<BancoHealthCheck>("banco", tags: ["ready"])
            .AddCheck<CalendarioHealthCheck>("calendario", tags: ["ready"]);

        return servicos;
    }

    public static IEndpointRouteBuilder MapSaude(this IEndpointRouteBuilder app)
    {
        app.MapHealthChecks("/health/live", new HealthCheckOptions
        {
            Predicate = registro => registro.Tags.Contains("live"),
            ResponseWriter = EscreverRespostaAsync
        });
        app.MapHealthChecks("/health/ready", new HealthCheckOptions
        {
            Predicate = registro => registro.Tags.Contains("ready"),
            ResponseWriter = EscreverRespostaAsync
        });
        return app;
    }

    // Resposta pública mínima: só o estado geral e o estado de cada verificação.
    // Mensagens de exceção, host, porta e tempos ficam apenas no log do servidor.
    private static Task EscreverRespostaAsync(HttpContext contexto, HealthReport relatorio)
    {
        contexto.Response.ContentType = "application/json; charset=utf-8";
        var corpo = new
        {
            status = relatorio.Status.ToString(),
            verificacoes = relatorio.Entries.ToDictionary(e => e.Key, e => e.Value.Status.ToString())
        };
        return contexto.Response.WriteAsync(JsonSerializer.Serialize(corpo));
    }
}

/// <summary>Readiness do banco: tenta abrir conexão, com limite de 2 segundos.</summary>
public sealed class BancoHealthCheck(PortalTarefasDbContext db) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken ct = default)
    {
        using var limite = CancellationTokenSource.CreateLinkedTokenSource(ct);
        limite.CancelAfter(TimeSpan.FromSeconds(2));
        try
        {
            return await db.Database.CanConnectAsync(limite.Token)
                ? HealthCheckResult.Healthy()
                : HealthCheckResult.Unhealthy("Banco inacessível.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Banco inacessível.", ex);
        }
    }
}

/// <summary>Readiness da dependência essencial (serviço de calendário), pelo mesmo cliente resiliente.</summary>
public sealed class CalendarioHealthCheck(ClienteCalendario cliente) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken ct = default)
    {
        try
        {
            return await cliente.VerificarAsync(ct)
                ? HealthCheckResult.Healthy()
                : HealthCheckResult.Unhealthy("Calendário respondeu com erro.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Calendário indisponível.", ex);
        }
    }
}
