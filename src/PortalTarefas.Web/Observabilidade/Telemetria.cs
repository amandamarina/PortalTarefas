using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace PortalTarefas.Web.Observabilidade;

/// <summary>
/// R7: fonte de spans e medidor próprios da aplicação. As dimensões (tags) usam só valores de um
/// conjunto pequeno e fixo (prioridade, política, resultado), para não multiplicar séries de métricas;
/// nunca usam identificadores, e-mails ou textos livres.
/// </summary>
public static class Telemetria
{
    public const string Nome = "PortalTarefas";

    /// <summary>Spans customizados (ex.: "Tarefas.Criar").</summary>
    public static readonly ActivitySource Fonte = new(Nome);

    private static readonly Meter Medidor = new(Nome);

    /// <summary>Métrica de negócio: tarefas criadas, por prioridade (Baixa, Media, Alta).</summary>
    public static readonly Counter<long> TarefasCriadas = Medidor.CreateCounter<long>(
        "portaltarefas.tarefas.criadas", unit: "{tarefa}", description: "Tarefas criadas pela API.");

    /// <summary>Métrica técnica: requisições recusadas pelo rate limiting, por política.</summary>
    public static readonly Counter<long> RequisicoesRejeitadas = Medidor.CreateCounter<long>(
        "portaltarefas.requisicoes.rejeitadas", unit: "{requisicao}", description: "Requisições recusadas com 429.");

    /// <summary>Métrica técnica: duração das chamadas à dependência, por resultado.</summary>
    public static readonly Histogram<double> DuracaoDependencia = Medidor.CreateHistogram<double>(
        "portaltarefas.dependencia.duracao", unit: "ms",
        description: "Duração das chamadas ao serviço de calendário (sucesso, falha, timeout, circuito_aberto).");

    public static KeyValuePair<string, object?> Tag(string nome, string valor) => new(nome, valor);
}
