namespace PortalTarefas.Web.Resiliencia;

/// <summary>Modo atual da dependência simulada (normal, falhando, lento ou intermitente).</summary>
public sealed class EstadoSimulacao
{
    private volatile string _modo = "normal";
    private int _chamadas;

    public string Modo { get => _modo; set => _modo = value; }

    public int ProximaChamada() => Interlocked.Increment(ref _chamadas);
}

/// <summary>
/// R7: "serviço de calendário" simulado dentro da própria aplicação, mapeado SÓ em Development.
/// Representa uma dependência externa cujo comportamento pode ser trocado durante o teste,
/// sem desligar o PostgreSQL (a instância tem bancos de outros projetos). Fica fora do contrato OpenAPI.
/// </summary>
public static class SimulacaoCalendario
{
    private static readonly string[] Modos = ["normal", "falhando", "lento", "intermitente"];

    public static IEndpointRouteBuilder MapSimulacaoCalendario(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/simulacao/calendario").ExcludeFromDescription();

        grupo.MapGet("/proximo-dia-util", async (DateOnly? data, EstadoSimulacao estado, TimeProvider relogio, CancellationToken ct) =>
        {
            switch (estado.Modo)
            {
                case "falhando":
                    return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
                case "lento":
                    await Task.Delay(TimeSpan.FromSeconds(3), ct); // acima do limite de 1 s por tentativa
                    break;
                case "intermitente":
                    if (estado.ProximaChamada() % 2 == 1)         // chamadas ímpares falham
                        return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
                    break;
            }

            var dia = data ?? DateOnly.FromDateTime(relogio.GetLocalNow().DateTime);
            do dia = dia.AddDays(1); while (dia.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday);
            return Results.Ok(new RespostaCalendario(dia));
        });

        grupo.MapGet("/saude", (EstadoSimulacao estado) =>
            estado.Modo == "falhando"
                ? Results.StatusCode(StatusCodes.Status503ServiceUnavailable)
                : Results.Ok(new { status = "ok" }));

        grupo.MapPost("/modo/{modo}", (string modo, EstadoSimulacao estado, ILoggerFactory logs) =>
        {
            if (!Modos.Contains(modo))
                return Results.BadRequest();
            estado.Modo = modo;
            logs.CreateLogger("PortalTarefas.Simulacao").LogWarning("Dependência simulada alterada para o modo {Modo}.", modo);
            return Results.NoContent();
        });

        return app;
    }
}
