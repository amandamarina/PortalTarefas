using Microsoft.EntityFrameworkCore;
using PortalTarefas.Web.Dominio;

namespace PortalTarefas.Web.Infraestrutura;

/// <summary>
/// Contexto do EF Core. É registrado com AddDbContextPool: por isso não guarda estado próprio
/// (nenhum campo, serviço injetado ou dado do usuário), já que a instância é reaproveitada entre
/// requisições e o EF só reinicia o estado que ele mesmo controla (rastreamento e opções).
/// </summary>
public sealed class PortalTarefasDbContext(DbContextOptions<PortalTarefasDbContext> opcoes) : DbContext(opcoes)
{
    public DbSet<Tarefa> Tarefas => Set<Tarefa>();
    public DbSet<EventoAuditoria> EventosAuditoria => Set<EventoAuditoria>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PortalTarefasDbContext).Assembly);
}
