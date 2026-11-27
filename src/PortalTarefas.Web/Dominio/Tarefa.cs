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
    /// <summary>R6: equipe atribuída às tarefas criadas antes do controle de acesso.</summary>
    public const string EquipePadrao = "Plataforma";

    public int Id { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string? Descricao { get; set; }
    public SituacaoTarefa Situacao { get; set; } = SituacaoTarefa.Pendente;
    public PrioridadeTarefa Prioridade { get; set; } = PrioridadeTarefa.Media;
    public DateOnly? Prazo { get; set; }
    public DateTimeOffset CriadaEm { get; set; }

    /// <summary>
    /// R6: equipe dona da tarefa. Quem é de outra equipe só edita com a permissão
    /// "tarefas:editar-outras-equipes" (política baseada em claim).
    /// </summary>
    public string Equipe { get; set; } = EquipePadrao;

    /// <summary>
    /// Token de concorrência otimista. No PostgreSQL é a coluna de sistema xmin,
    /// alterada pelo próprio banco a cada UPDATE da linha.
    /// </summary>
    public uint Versao { get; set; }

    /// <summary>Uma tarefa está vencida quando o prazo passou e ela não foi concluída.</summary>
    public bool EstaVencida(DateOnly hoje) =>
        Prazo is { } prazo && prazo < hoje && Situacao != SituacaoTarefa.Concluida;
}
