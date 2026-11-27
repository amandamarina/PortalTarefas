using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using PortalTarefas.Web.Dominio;

namespace PortalTarefas.Web.Infraestrutura;

/// <summary>
/// Contexto do EF Core. É registrado com AddDbContextPool: por isso não guarda estado próprio
/// (nenhum campo, serviço injetado ou dado do usuário), já que a instância é reaproveitada entre
/// requisições e o EF só reinicia o estado que ele mesmo controla (rastreamento e opções).
/// R6: herda de IdentityDbContext, que acrescenta as tabelas do ASP.NET Core Identity
/// (AspNetUsers, AspNetRoles, AspNetUserRoles, AspNetUserClaims etc.) ao mesmo banco.
/// </summary>
public sealed class PortalTarefasDbContext(DbContextOptions<PortalTarefasDbContext> opcoes)
    : IdentityDbContext<IdentityUser>(opcoes)
{
    public DbSet<Tarefa> Tarefas => Set<Tarefa>();
    public DbSet<EventoAuditoria> EventosAuditoria => Set<EventoAuditoria>();
    public DbSet<EventoSeguranca> EventosSeguranca => Set<EventoSeguranca>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Primeiro o mapeamento do Identity; depois as configurações próprias (Fluent API).
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PortalTarefasDbContext).Assembly);
    }
}
