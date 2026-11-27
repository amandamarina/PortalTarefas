namespace PortalTarefas.Web.Dominio;

/// <summary>Situação de uma tarefa no fluxo de trabalho.</summary>
public enum SituacaoTarefa
{
    Pendente,
    EmAndamento,
    Concluida
}

/// <summary>Prioridade atribuída à tarefa.</summary>
public enum PrioridadeTarefa
{
    Baixa,
    Media,
    Alta
}

/// <summary>
/// Modelo de domínio da tarefa. Não é exposto diretamente pela API nem pelas views:
/// cada camada usa o seu próprio DTO ou ViewModel.
/// </summary>
public sealed class Tarefa
{
    public int Id { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string? Descricao { get; set; }
    public SituacaoTarefa Situacao { get; set; } = SituacaoTarefa.Pendente;
    public PrioridadeTarefa Prioridade { get; set; } = PrioridadeTarefa.Media;
    public DateOnly? Prazo { get; set; }
    public DateTimeOffset CriadaEm { get; set; }

    /// <summary>Uma tarefa está vencida quando o prazo passou e ela não foi concluída.</summary>
    public bool EstaVencida(DateOnly hoje) =>
        Prazo is { } prazo && prazo < hoje && Situacao != SituacaoTarefa.Concluida;
}
