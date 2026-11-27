using Microsoft.Extensions.Http.Resilience;
using Polly;

namespace PortalTarefas.Web.Resiliencia;

/// <summary>Resposta do serviço de calendário.</summary>
public sealed record RespostaCalendario(DateOnly Data);

/// <summary>
/// R7: cliente tipado da dependência externa (serviço de calendário). Só faz GET, que é seguro e
/// idempotente: por isso as tentativas repetidas não causam efeito duplicado.
/// </summary>
public sealed class ClienteCalendario(HttpClient http)
{
    public async Task<DateOnly> ObterProximoDiaUtilAsync(DateOnly aPartirDe, CancellationToken ct)
    {
        // GetFromJsonAsync lança HttpRequestException se a resposta final não for 2xx.
        var resposta = await http.GetFromJsonAsync<RespostaCalendario>($"proximo-dia-util?data={aPartirDe:yyyy-MM-dd}", ct)
            ?? throw new HttpRequestException("Resposta vazia do calendário.");
        return resposta.Data;
    }

    public async Task<bool> VerificarAsync(CancellationToken ct)
    {
        using var resposta = await http.GetAsync("saude", ct);
        return resposta.IsSuccessStatusCode;
    }
}

public static class ResilienciaExtensions
{
    public const string EnderecoPadrao = "http://localhost:5000/simulacao/calendario/";

    /// <summary>
    /// Pipeline de resiliência (de fora para dentro):
    ///   1. tempo total de 5 s para a operação inteira;
    ///   2. até 2 novas tentativas (3 no total), com espera exponencial a partir de 200 ms e jitter,
    ///      só para falhas transitórias (5xx, 408, 429, HttpRequestException e timeout da tentativa);
    ///   3. circuit breaker: abre se ao menos 50% de no mínimo 4 chamadas falharem numa janela de 10 s
    ///      e fica aberto por 10 s (as chamadas falham na hora, sem tocar a dependência);
    ///   4. tempo de 1 s para cada tentativa.
    /// Os eventos (retry, abertura e fechamento do circuito, timeout) são registrados no log pela própria biblioteca.
    /// </summary>
    public static IServiceCollection AddResilienciaCalendario(this IServiceCollection servicos, IConfiguration configuracao)
    {
        var endereco = configuracao["Dependencias:Calendario:Endereco"] ?? EnderecoPadrao;

        servicos.AddHttpClient<ClienteCalendario>(c => c.BaseAddress = new Uri(endereco))
            .AddResilienceHandler("calendario", pipeline =>
            {
                pipeline.AddTimeout(TimeSpan.FromSeconds(5));
                pipeline.AddRetry(new HttpRetryStrategyOptions
                {
                    MaxRetryAttempts = 2,
                    Delay = TimeSpan.FromMilliseconds(200),
                    BackoffType = DelayBackoffType.Exponential,
                    UseJitter = true
                });
                pipeline.AddCircuitBreaker(new HttpCircuitBreakerStrategyOptions
                {
                    FailureRatio = 0.5,
                    MinimumThroughput = 4,
                    SamplingDuration = TimeSpan.FromSeconds(10),
                    BreakDuration = TimeSpan.FromSeconds(10)
                });
                pipeline.AddTimeout(TimeSpan.FromSeconds(1));
            });

        return servicos;
    }
}
