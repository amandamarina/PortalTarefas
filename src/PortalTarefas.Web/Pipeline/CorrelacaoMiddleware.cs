namespace PortalTarefas.Web.Pipeline;

/// <summary>
/// Garante um identificador de correlação por requisição: reaproveita o cabeçalho
/// X-Correlation-Id quando ele é seguro, ou gera um novo. O valor entra no escopo dos logs
/// e volta no cabeçalho da resposta, inclusive em respostas de erro.
/// </summary>
public sealed class CorrelacaoMiddleware(RequestDelegate proximo, ILogger<CorrelacaoMiddleware> logger)
{
    public const string Cabecalho = "X-Correlation-Id";
    public const string ChaveItem = "CorrelationId";

    public async Task InvokeAsync(HttpContext contexto)
    {
        var recebido = contexto.Request.Headers[Cabecalho].ToString();
        var id = EhValido(recebido) ? recebido : Guid.NewGuid().ToString("N");
        contexto.Items[ChaveItem] = id;

        // OnStarting é executado no envio da resposta, depois que o tratamento de exceções
        // limpa os cabeçalhos; por isso o identificador também aparece nas respostas 500.
        contexto.Response.OnStarting(() =>
        {
            contexto.Response.Headers[Cabecalho] = id;
            return Task.CompletedTask;
        });

        using (logger.BeginScope("CorrelationId:{CorrelationId}", id))
        {
            await proximo(contexto);
        }
    }

    // Aceita só valores curtos com letras, dígitos, hífen e sublinhado (evita injeção em logs).
    private static bool EhValido(string valor) =>
        valor.Length is > 0 and <= 64 && valor.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_');
}
