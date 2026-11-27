namespace PortalTarefas.Web.Dominio;

/// <summary>Registro de auditoria gravado na mesma transação da alteração da tarefa.</summary>
public sealed class EventoAuditoria
{
    public long Id { get; set; }
    public int TarefaId { get; set; }
    public string Acao { get; set; } = string.Empty;
    public string? Detalhe { get; set; }
    public DateTimeOffset OcorridoEm { get; set; }
}
