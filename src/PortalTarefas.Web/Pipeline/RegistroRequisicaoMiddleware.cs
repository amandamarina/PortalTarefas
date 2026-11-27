using System.Diagnostics;

namespace PortalTarefas.Web.Pipeline;

/// <summary>
/// Registra método, caminho, status e duração de cada requisição.
/// Não registra query string, cabeçalhos nem corpo, para não gravar credenciais ou dados sensíveis.
/// R7: um único evento por requisição no nível Information (o início passou para Debug), com nível
/// coerente ao resultado: 5xx = Error, 4xx = Warning, demais = Information.
/// </summary>
public sealed class RegistroRequisicaoMiddleware(RequestDelegate proximo, ILogger<RegistroRequisicaoMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext contexto)
    {
        var inicio = Stopwatch.GetTimestamp();
        var metodo = contexto.Request.Method;
        var caminho = contexto.Request.Path.Value ?? "/";
        logger.LogDebug("Requisição iniciada: {Metodo} {Caminho}", metodo, caminho);
        try
        {
            await proximo(contexto);
        }
        finally
        {
            var status = contexto.Response.StatusCode;
            var nivel = status >= 500 ? LogLevel.Error : status >= 400 ? LogLevel.Warning : LogLevel.Information;
            logger.Log(nivel, "Requisição concluída: {Metodo} {Caminho} -> {Status} em {DuracaoMs:F1} ms",
                metodo, caminho, status, Stopwatch.GetElapsedTime(inicio).TotalMilliseconds);
        }
    }
}
