using PortalTarefas.Web.Aplicacao;
using PortalTarefas.Web.Capacidade;

namespace PortalTarefas.Web.Api;

/// <summary>
/// Painel de totais: a mesma leitura por EF Core e por Dapper, para comparação.
/// R7: o grupo inteiro usa a política de rate limiting "painel" (10 requisições a cada 10 s por IP; excesso = 429).
/// </summary>
public static class PainelEndpoints
{
    public static IEndpointRouteBuilder MapPainelEndpoints(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/painel").WithTags("Painel").RequireRateLimiting(CapacidadeExtensions.PoliticaPainel);
        grupo.MapGet("/ef", async (IPainelConsultas consultas, TimeProvider relogio, CancellationToken ct) =>
                TypedResults.Ok(await consultas.ObterComEfCoreAsync(Hoje(relogio), ct)))
            .WithName("ObterPainelEfCore")
            .WithSummary("Totais por situação e vencidas, calculados com EF Core.");
        grupo.MapGet("/dapper", async (IPainelConsultas consultas, TimeProvider relogio, CancellationToken ct) =>
                TypedResults.Ok(await consultas.ObterComDapperAsync(Hoje(relogio), ct)))
            .WithName("ObterPainelDapper")
            .WithSummary("Os mesmos totais, calculados com SQL explícito (Dapper).");
        return app;
    }

    private static DateOnly Hoje(TimeProvider relogio) => DateOnly.FromDateTime(relogio.GetLocalNow().DateTime);
}
