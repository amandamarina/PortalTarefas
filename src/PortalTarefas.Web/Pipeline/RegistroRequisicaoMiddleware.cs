using System.Diagnostics;

namespace PortalTarefas.Web.Pipeline;

/// <summary>
/// Registra método, caminho, status e duração de cada requisição.
/// Não registra query string, cabeçalhos nem corpo, para não gravar credenciais ou dados sensíveis.
/// </summary>
public sealed class RegistroRequisicaoMiddleware(RequestDelegate proximo, ILogger<RegistroRequisicaoMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext contexto)
    {
        var inicio = Stopwatch.GetTimestamp();
        var metodo = contexto.Request.Method;
        var caminho = contexto.Request.Path.Value ?? "/";
        logger.LogInformation("Requisição iniciada: {Metodo} {Caminho}", metodo, caminho);
        try
        {
            await proximo(contexto);
        }
        finally
        {
            var duracaoMs = Stopwatch.GetElapsedTime(inicio).TotalMilliseconds;
            logger.LogInformation("Requisição concluída: {Metodo} {Caminho} -> {Status} em {DuracaoMs:F1} ms",
                metodo, caminho, contexto.Response.StatusCode, duracaoMs);
        }
    }
}
