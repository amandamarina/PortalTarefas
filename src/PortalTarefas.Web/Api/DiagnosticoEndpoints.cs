using PortalTarefas.Web.Aplicacao.Contratos;

namespace PortalTarefas.Web.Api;

/// <summary>Endpoint de diagnóstico em Minimal API (comparado ao DiagnosticoController).</summary>
public static class DiagnosticoEndpoints
{
    public static IEndpointRouteBuilder MapDiagnosticoEndpoints(this IEndpointRouteBuilder app, IHostEnvironment ambiente)
    {
        var grupo = app.MapGroup("/api/diagnostico");

        grupo.MapGet("/", (IHostEnvironment env, TimeProvider relogio) =>
            TypedResults.Ok(DiagnosticoInfo.Criar("Minimal API", env, relogio)));

        // Falha simulada, disponível só em Development, para testar o tratamento centralizado de exceções.
        if (ambiente.IsDevelopment())
            grupo.MapGet("/falha", IResult () =>
                throw new InvalidOperationException("Falha simulada: detalhe interno que não deve chegar ao cliente."));

        return app;
    }
}
