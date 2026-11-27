using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;

namespace PortalTarefas.Web.Filtros;

/// <summary>
/// Filtro de ação que registra o nome da ação, o estado do ModelState, o resultado e a duração.
/// Apenas observa: não valida nem altera o resultado, para não duplicar regra de negócio.
/// </summary>
public sealed class RegistroAcaoFiltro(ILogger<RegistroAcaoFiltro> logger) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext contexto, ActionExecutionDelegate proxima)
    {
        var rotas = contexto.ActionDescriptor.RouteValues;
        var acao = $"{rotas["controller"]}.{rotas["action"]}";
        var modeloValido = contexto.ModelState.IsValid;
        var inicio = Stopwatch.GetTimestamp();

        var executada = await proxima();

        var duracaoMs = Stopwatch.GetElapsedTime(inicio).TotalMilliseconds;
        var resultado = executada.Exception is not null && !executada.ExceptionHandled
            ? "exceção"
            : Descrever(executada.Result);
        logger.LogInformation(
            "Ação {Acao} | ModelState válido: {ModeloValido} | resultado: {Resultado} | {DuracaoMs:F1} ms",
            acao, modeloValido, resultado, duracaoMs);
    }

    private static string Descrever(IActionResult? resultado) => resultado switch
    {
        null => "nenhum",
        ViewResult v => $"View {v.ViewName ?? "(padrão)"} ({v.StatusCode ?? 200})",
        IStatusCodeActionResult { StatusCode: { } status } => $"{resultado.GetType().Name} ({status})",
        _ => resultado.GetType().Name
    };
}
