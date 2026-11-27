using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PortalTarefas.Web.Dominio;

namespace PortalTarefas.Web.Infraestrutura.Configuracoes;

/// <summary>R6: tabela de eventos de autenticação (sem dados sensíveis).</summary>
public sealed class EventoSegurancaConfiguracao : IEntityTypeConfiguration<EventoSeguranca>
{
    public void Configure(EntityTypeBuilder<EventoSeguranca> entidade)
    {
        entidade.ToTable("EventosSeguranca");
        entidade.HasKey(e => e.Id);
        entidade.Property(e => e.Tipo).HasMaxLength(30).IsRequired();
        entidade.Property(e => e.UsuarioId).HasMaxLength(450);
        entidade.Property(e => e.OcorridoEm).IsRequired();
        entidade.HasIndex(e => e.OcorridoEm).HasDatabaseName("IX_EventosSeguranca_OcorridoEm");
    }
}
