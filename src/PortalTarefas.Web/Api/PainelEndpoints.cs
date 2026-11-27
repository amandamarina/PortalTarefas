using PortalTarefas.Web.Aplicacao;

namespace PortalTarefas.Web.Api;

/// <summary>Painel de totais: a mesma leitura por EF Core e por Dapper, para comparação.</summary>
public static class PainelEndpoints
{
    public static IEndpointRouteBuilder MapPainelEndpoints(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/painel");
        grupo.MapGet("/ef", async (IPainelConsultas consultas, TimeProvider relogio, CancellationToken ct) =>
            TypedResults.Ok(await consultas.ObterComEfCoreAsync(Hoje(relogio), ct)));
        grupo.MapGet("/dapper", async (IPainelConsultas consultas, TimeProvider relogio, CancellationToken ct) =>
            TypedResults.Ok(await consultas.ObterComDapperAsync(Hoje(relogio), ct)));
        return app;
    }

    private static DateOnly Hoje(TimeProvider relogio) => DateOnly.FromDateTime(relogio.GetLocalNow().DateTime);
}
