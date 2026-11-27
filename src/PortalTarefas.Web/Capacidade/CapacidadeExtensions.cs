using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using PortalTarefas.Web.Observabilidade;

namespace PortalTarefas.Web.Capacidade;

/// <summary>R7: rate limiting do painel e output caching da leitura pública de uma tarefa.</summary>
public static class CapacidadeExtensions
{
    public const string PoliticaPainel = "painel";
    public const string PoliticaCacheTarefa = "tarefa-publica";
    public const string TagCacheTarefas = "tarefas";

    public static IServiceCollection AddCapacidade(this IServiceCollection servicos)
    {
        servicos.AddSingleton<AlertaRejeicoes>();

        servicos.AddRateLimiter(o =>
        {
            o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            // Janela fixa por endereço IP: 10 requisições a cada 10 s, sem fila.
            // O painel faz agregações no banco (EF e Dapper), por isso é o grupo limitado.
            o.AddPolicy(PoliticaPainel, contexto => RateLimitPartition.GetFixedWindowLimiter(
                contexto.Connection.RemoteIpAddress?.ToString() ?? "desconhecido",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 10,
                    Window = TimeSpan.FromSeconds(10),
                    QueueLimit = 0
                }));

            o.OnRejected = async (contexto, ct) =>
            {
                var http = contexto.HttpContext;
                Telemetria.RequisicoesRejeitadas.Add(1, Telemetria.Tag("politica", PoliticaPainel));
                http.RequestServices.GetRequiredService<AlertaRejeicoes>().Registrar();

                if (contexto.Lease.TryGetMetadata(MetadataName.RetryAfter, out var espera))
                    http.Response.Headers.RetryAfter = ((int)Math.Ceiling(espera.TotalSeconds)).ToString();

                var problemas = http.RequestServices.GetRequiredService<IProblemDetailsService>();
                await problemas.WriteAsync(new ProblemDetailsContext
                {
                    HttpContext = http,
                    ProblemDetails =
                    {
                        Status = StatusCodes.Status429TooManyRequests,
                        Title = "Limite de requisições excedido.",
                        Detail = "O painel aceita 10 requisições a cada 10 segundos; aguarde o tempo indicado em Retry-After."
                    }
                });
            };
        });

        // Cache de saída: só GET/HEAD com 200, só para requisições anônimas (a política padrão não
        // guarda respostas de usuário autenticado nem respostas que gravam cookie). Expira em 30 s e é
        // invalidado pela tag "tarefas" sempre que a API cria, altera ou exclui uma tarefa.
        servicos.AddOutputCache(o =>
            o.AddPolicy(PoliticaCacheTarefa, p => p.Expire(TimeSpan.FromSeconds(30)).Tag(TagCacheTarefas)));

        return servicos;
    }
}

/// <summary>
/// R7 (extensão): alerta conceitual. Limiar: 10 rejeições por rate limiting no mesmo minuto
/// (configurável em Alertas:RejeicoesPorMinuto). Ação esperada: verificar a origem do tráfego e,
/// se for uso legítimo, revisar o limite ou a capacidade. O alerta é um log Warning, emitido uma vez por minuto.
/// </summary>
public sealed class AlertaRejeicoes(IConfiguration configuracao, ILogger<AlertaRejeicoes> logger, TimeProvider relogio)
{
    private readonly int _limiar = configuracao.GetValue("Alertas:RejeicoesPorMinuto", 10);
    private readonly Lock _trava = new();
    private long _minuto;
    private int _contagem;
    private bool _emitido;

    public void Registrar()
    {
        lock (_trava)
        {
            var minuto = relogio.GetUtcNow().ToUnixTimeSeconds() / 60;
            if (minuto != _minuto)
            {
                _minuto = minuto;
                _contagem = 0;
                _emitido = false;
            }

            _contagem++;
            if (_contagem >= _limiar && !_emitido)
            {
                _emitido = true;
                logger.LogWarning(
                    "ALERTA de capacidade: {Contagem} requisições recusadas pelo rate limiting neste minuto (limiar {Limiar}). " +
                    "Ação esperada: verificar a origem do tráfego e revisar o limite ou a capacidade.",
                    _contagem, _limiar);
            }
        }
    }
}
