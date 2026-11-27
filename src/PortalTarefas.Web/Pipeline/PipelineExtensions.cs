namespace PortalTarefas.Web.Pipeline;

/// <summary>Extensões de IApplicationBuilder que tornam os middlewares reutilizáveis.</summary>
public static class PipelineExtensions
{
    public static IApplicationBuilder UseCorrelacao(this IApplicationBuilder app) =>
        app.UseMiddleware<CorrelacaoMiddleware>();

    public static IApplicationBuilder UseRegistroRequisicao(this IApplicationBuilder app) =>
        app.UseMiddleware<RegistroRequisicaoMiddleware>();

    /// <summary>
    /// Marcador didático (só em Development): registra quando a requisição entra no próximo
    /// componente e quando a resposta volta por ele, permitindo reconstruir a ordem do pipeline.
    /// </summary>
    public static IApplicationBuilder UseMarcadorPipeline(this IApplicationBuilder app, string componente)
    {
        var logger = app.ApplicationServices.GetRequiredService<ILoggerFactory>()
            .CreateLogger("PortalTarefas.Pipeline");
        return app.Use(async (contexto, proximo) =>
        {
            logger.LogInformation("-> entrada: {Componente}", componente);
            try
            {
                await proximo(contexto);
            }
            finally
            {
                logger.LogInformation("<- saída: {Componente} (status {Status})", componente, contexto.Response.StatusCode);
            }
        });
    }
}
