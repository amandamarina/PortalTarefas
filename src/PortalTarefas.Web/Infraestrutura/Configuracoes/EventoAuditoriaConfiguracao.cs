using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PortalTarefas.Web.Dominio;

namespace PortalTarefas.Web.Infraestrutura.Configuracoes;

/// <summary>Mapeamento do evento de auditoria, ligado à tarefa por chave estrangeira.</summary>
public sealed class EventoAuditoriaConfiguracao : IEntityTypeConfiguration<EventoAuditoria>
{
    public void Configure(EntityTypeBuilder<EventoAuditoria> entidade)
    {
        entidade.ToTable("EventosAuditoria");
        entidade.HasKey(e => e.Id);
        entidade.Property(e => e.Acao).HasMaxLength(60).IsRequired();
        entidade.Property(e => e.Detalhe).HasMaxLength(300);
        entidade.Property(e => e.OcorridoEm).IsRequired();

        // A auditoria não pode ser apagada junto com a tarefa sem decisão explícita.
        entidade.HasOne<Tarefa>().WithMany().HasForeignKey(e => e.TarefaId).OnDelete(DeleteBehavior.Restrict);
        entidade.HasIndex(e => e.TarefaId).HasDatabaseName("IX_EventosAuditoria_TarefaId");
    }
}
